"""Attach the passive Frida agent to Control Center processes and write marked JSONL."""

from __future__ import annotations

import argparse
import base64
from dataclasses import dataclass
from datetime import datetime, timezone
import json
from pathlib import Path
import sys
import threading
import time
from typing import Any

import frida


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="milliseconds")


class JsonlLog:
    def __init__(self, path: Path) -> None:
        self.path = path
        self._file = path.open("w", encoding="utf-8", newline="\n")
        self._lock = threading.Lock()
        self._closed = False

    def write(self, record: dict[str, Any]) -> None:
        with self._lock:
            if self._closed:
                return
            self._file.write(json.dumps(record, ensure_ascii=False, separators=(",", ":")) + "\n")
            self._file.flush()

    def close(self) -> None:
        with self._lock:
            if self._closed:
                return
            self._closed = True
            self._file.close()


@dataclass
class Target:
    name: str
    pid: int
    session: Any
    script: Any


def normalize_name(name: str) -> str:
    lowered = name.lower()
    return lowered[:-4] if lowered.endswith(".exe") else lowered


def find_targets(device: Any, names: list[str], pids: list[int]) -> list[Any]:
    processes = device.enumerate_processes()
    by_pid = {process.pid: process for process in processes}
    selected: dict[int, Any] = {}

    for pid in pids:
        process = by_pid.get(pid)
        if process is None:
            raise RuntimeError(f"PID not found: {pid}")
        selected[pid] = process

    wanted = {normalize_name(name) for name in names}
    found_names: set[str] = set()
    for process in processes:
        process_name = normalize_name(process.name)
        if process_name in wanted:
            selected[process.pid] = process
            found_names.add(process_name)

    for missing in sorted(wanted - found_names):
        print(f"Warning: process not running: {missing}", file=sys.stderr)
    return sorted(selected.values(), key=lambda process: (process.name.lower(), process.pid))


def make_message_handler(log: JsonlLog, process_name: str, pid: int):
    def on_message(message: dict[str, Any], data: bytes | None) -> None:
        record: dict[str, Any] = {
            "hostTs": utc_now(),
            "target": process_name,
            "pid": pid,
        }
        if message.get("type") == "log":
            payload = message.get("payload", "")
            try:
                decoded = json.loads(payload)
                if isinstance(decoded, dict):
                    record.update(decoded)
                else:
                    record["kind"] = "frida-log"
                    record["payload"] = decoded
            except (TypeError, json.JSONDecodeError):
                record["kind"] = "frida-log"
                record["payload"] = payload
        else:
            record["kind"] = "frida-message"
            record["message"] = message
        if data is not None:
            record["binary"] = base64.b64encode(data).decode("ascii")
        log.write(record)

        kind = record.get("kind")
        if kind in {
            "ready",
            "marker",
            "ec-write",
            "managed-ec-caller",
            "ioctl-enter",
            "export-call",
            "uefi-write",
            "firmware-variable-write",
            "frida-message",
        }:
            detail = record.get("label") or record.get("name") or record.get("api") or ""
            address = record.get("address") or ""
            value = record.get("value") or ""
            print(f"[{process_name}:{pid}] {kind} {detail} {address} {value}".rstrip())

    return on_message
def make_log_handler(message_handler):
    def on_log(level: str, text: str) -> None:
        message_handler({"type": "log", "level": level, "payload": text}, None)

    return on_log




def emit_marker(log: JsonlLog, targets: list[Target], label: str, marker_id: int) -> None:
    capture_id = f"M{marker_id:04d}"
    log.write({
        "hostTs": utc_now(),
        "kind": "host-marker",
        "label": label,
        "captureId": capture_id,
    })
    print(f"MARK {capture_id}: {label}")
    for target in targets:
        try:
            target.script.exports_sync.marker(label, capture_id)
        except Exception as error:
            log.write({
                "hostTs": utc_now(),
                "kind": "marker-error",
                "target": target.name,
                "pid": target.pid,
                "label": label,
                "captureId": capture_id,
                "error": str(error),
            })


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Passively trace EC/IOCTL/UEFI activity with same-stream action markers."
    )
    parser.add_argument(
        "--process",
        action="append",
        default=[],
        help="process name to attach; repeatable (default: GCUService and GCUBridge)",
    )
    parser.add_argument("--pid", action="append", type=int, default=[], help="exact PID; repeatable")
    parser.add_argument("--agent", type=Path, default=Path(__file__).with_name("frida-power-hook.js"))
    parser.add_argument("--output", type=Path, help="JSONL destination")
    parser.add_argument(
        "--duration",
        type=float,
        default=0,
        help="non-interactive capture duration in seconds; zero opens the marker prompt",
    )
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    names = args.process or (["GCUService", "GCUBridge"] if not args.pid else [])
    if not args.agent.is_file():
        raise RuntimeError(f"Frida agent not found: {args.agent}")

    stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
    output = args.output or Path.cwd() / f"control-capture-{stamp}.jsonl"
    output.parent.mkdir(parents=True, exist_ok=True)
    agent_source = args.agent.read_text(encoding="utf-8")

    device = frida.get_local_device()
    processes = find_targets(device, names, args.pid)
    if not processes:
        raise RuntimeError("No requested Control Center process is running")

    log = JsonlLog(output)
    targets: list[Target] = []
    try:
        log.write({
            "hostTs": utc_now(),
            "kind": "capture-start",
            "agent": str(args.agent.resolve()),
            "requestedProcesses": names,
            "requestedPids": args.pid,
        })
        for process in processes:
            try:
                session = device.attach(process.pid)
                script = session.create_script(agent_source)
                message_handler = make_message_handler(log, process.name, process.pid)
                script.on("message", message_handler)
                script.set_log_handler(make_log_handler(message_handler))
                script.load()
                targets.append(Target(process.name, process.pid, session, script))
                print(f"Attached: {process.name} PID {process.pid}")
            except Exception as error:
                log.write({
                    "hostTs": utc_now(),
                    "kind": "attach-error",
                    "target": process.name,
                    "pid": process.pid,
                    "error": str(error),
                })
                print(f"Attach failed: {process.name} PID {process.pid}: {error}", file=sys.stderr)

        if not targets:
            raise RuntimeError("Frida could not attach to any requested process")

        print(f"Log: {output.resolve()}")
        emit_marker(log, targets, "capture-ready", 0)
        if args.duration > 0:
            time.sleep(args.duration)
        else:
            print("输入动作标签后回车，立刻在控制中心执行该动作；等待约 3 秒再输入下一标签。")
            print("标签示例：battery-long、deep-sleep-on、ac-recovery-off。输入 q 结束。")
            marker_id = 1
            while True:
                try:
                    label = input("marker> ").strip()
                except EOFError:
                    break
                if not label:
                    continue
                if label.lower() in {"q", "quit", "exit"}:
                    break
                emit_marker(log, targets, label, marker_id)
                marker_id += 1
    except KeyboardInterrupt:
        print("Capture interrupted.")
    finally:
        log.write({"hostTs": utc_now(), "kind": "capture-stop"})
        for target in reversed(targets):
            try:
                target.session.detach()
            except Exception:
                pass
        time.sleep(0.1)
        log.close()
        print(f"Capture retained: {output.resolve()}")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except Exception as error:
        print(f"Error: {error}", file=sys.stderr)
        raise SystemExit(1)
