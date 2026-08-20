"""Summarize a control-center capture JSONL.

Usage:
  py Analyze-Capture.py capture.jsonl [--range M0009 M0010] [--verbose]

Shows record counts, address read/write totals, and the EC/IOCTL/UEFI
transaction timeline between two markers (inclusive of the start marker).
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path


def load(path: Path) -> list[dict]:
    rows = []
    with path.open(encoding="utf-8") as f:
        for line in f:
            if not line.strip():
                continue
            rows.append(json.loads(line))
    return rows


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", type=Path, help="JSONL capture file")
    parser.add_argument("--range", nargs=2, metavar=("MARKER_A", "MARKER_B"),
                        help="marker ids defining the slice (exclusive of B)")
    parser.add_argument("--verbose", action="store_true",
                        help="print every non-read record in the slice")
    parser.add_argument("--pid", type=int, default=None,
                        help="only show records for this PID")
    args = parser.parse_args()

    rows = load(args.capture)
    kinds: dict[str, int] = {}
    addrs: dict[str, dict[str, int]] = {}
    markers: list[str] = []

    for r in rows:
        k = r.get("kind", "?")
        kinds[k] = kinds.get(k, 0) + 1
        if k == "marker":
            markers.append(f"{r.get('captureId')} {r.get('label')} pid={r.get('pid')}")
        a = r.get("address")
        if k in ("ec-read", "ec-write") and a:
            addrs.setdefault(a, {"read": 0, "write": 0})
            addrs[a][k.split("-")[1]] += 1

    print("=== record kinds ===")
    for k, v in sorted(kinds.items(), key=lambda x: -x[1]):
        print(f"  {k}: {v}")
    print("\n=== markers (GCUService/any PID) ===")
    for m in markers:
        print(f"  {m}")
    print("\n=== EC addresses ===")
    for a in sorted(addrs, key=lambda x: int(x, 16)):
        s = addrs[a]
        print(f"  {a} read={s['read']:4d} write={s['write']:4d}")

    if args.range:
        a_id, b_id = args.range
        ai = bi = -1
        captured = False
        for i, r in enumerate(rows):
            if r.get("kind") == "marker" and r.get("captureId") == a_id:
                if not captured:
                    ai = i
                    captured = True
            if r.get("kind") == "marker" and r.get("captureId") == b_id:
                bi = i
                break
        if ai < 0 or bi < 0:
            print(f"\nmarker range not found ({a_id}, {b_id})")
            return 2
        print(f"\n=== slice {a_id}..{b_id} (rows {ai}..{bi-1}) ===")
        for r in rows[ai:bi]:
            if args.pid is not None and r.get("pid") not in (None, args.pid):
                continue
            kind = r.get("kind")
            if kind in ("ec-read", "ec-write", "ioctl-enter", "export-call",
                        "uefi-write", "firmware-variable-write", "marker",
                        "host-marker", "managed-ec-caller"):
                detail = []
                for f in ("captureId", "label", "name", "api", "address",
                          "value", "rawValue", "addressName"):
                    v = r.get(f)
                    if v is not None:
                        detail.append(f"{f}={v}")
                print(f"  [{r.get('pid')}] {kind} " + " ".join(detail))
                if args.verbose and kind in ("ec-write", "ioctl-enter",
                                             "firmware-variable-write", "uefi-write"):
                    st = r.get("stack") or []
                    for frame in st:
                        print(f"      {frame}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())