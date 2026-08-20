#!/usr/bin/env python3
"""Mechrevo JIAOLONG X6DR55 control through the safe INOU sysfs API.

The kernel driver owns all EC access.  This program only reads and writes
decoded attributes below /sys/bus/acpi/devices/INOU0000:*/; it never accepts
an EC address and has no acpi_call fallback.  Every write is a structured
kernel operation, not a raw EC poke.

  sudo insmod ./inou_ec.ko
  sudo python3 ./mechrevo_ec.py status
  sudo python3 ./mechrevo_ec.py rgb 255 0 128
  sudo python3 ./mechrevo_ec.py fan-mode fanboost   # 0xA0 CML
  sudo python3 ./mechrevo_ec.py fan-curve show
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

MAP_PATH = Path(__file__).with_name("ec_map.json")

RGB_LEVEL_MAX = 50
RGB_VALUE_TO_LEVEL = 5


def rgb_to_level(value: int) -> int:
    if value <= 0:
        return 0
    return min(RGB_LEVEL_MAX, max(1, (value + RGB_VALUE_TO_LEVEL - 1) // RGB_VALUE_TO_LEVEL))


def find_sysfs() -> Path | None:
    root = Path("/sys/bus/acpi/devices")
    for path in sorted(root.glob("INOU0000:*/rgb")):
        # v0.7 adds quiet_mode/smart_balance/fan_curve/etc but keep minimal
        # gate so old kernels still match.
        if all((path.parent / name).exists() for name in (
            "brightness", "effect", "keyboard_power", "battery_health",
            "shutdown_usb_power", "ac_recovery", "fan_mode", "fan_duty",
            "fan_rpm",
        )):
            return path.parent
    return None


class SysfsBackend:
    def __init__(self, dev: Path):
        self.dev = dev

    def read_attr(self, name: str) -> str:
        return (self.dev / name).read_text().strip()

    def write_attr(self, name: str, value: str) -> None:
        (self.dev / name).write_text(value + "\n")

    def has_attr(self, name: str) -> bool:
        return (self.dev / name).exists()


def open_backend() -> SysfsBackend:
    dev = find_sysfs()
    if dev:
        return SysfsBackend(dev)
    print(
        "no safe INOU backend: load the model-specific inou_ec module\n"
        "  sudo insmod ./inou_ec.ko\n"
        "  sudo python3 ./mechrevo_ec.py status",
        file=sys.stderr,
    )
    raise SystemExit(2)


def cmd_map(filter_s: str | None) -> None:
    records = json.loads(MAP_PATH.read_text())["ec_ram"]
    for name, record in records.items():
        if filter_s and filter_s.lower() not in name.lower():
            continue
        print(f"{record['hex']}  {name}")


def cmd_sysfs() -> None:
    for key, path in (
        ("product", Path("/sys/class/dmi/id/product_name")),
        ("board", Path("/sys/class/dmi/id/board_name")),
        ("bios", Path("/sys/class/dmi/id/bios_version")),
    ):
        print(f"{key:<8}: {path.read_text().strip() if path.exists() else 'unknown'}")
    dev = find_sysfs()
    print("module  :", dev if dev else "not loaded")
    if dev:
        known = {
            "project_id", "keyboard_id", "rgb",
            "brightness", "effect", "keyboard_power",
            "battery_health", "shutdown_usb_power",
            "ac_recovery", "quiet_mode", "smart_balance",
            "default_mode",
            "fan_mode", "fan_duty", "fan_curve", "fan_table_slot",
            "fan_rpm", "cpu_power_limits", "gpu_power",
            "operating_mode",
        }
        print("files   :", " ".join(sorted(p.name for p in dev.iterdir()
                                          if p.name in known)))


def cmd_status(be: SysfsBackend) -> None:
    rgb = be.read_attr("rgb").split()
    fan_duty = be.read_attr("fan_duty").split()
    fan_rpm = be.read_attr("fan_rpm").split()
    print(f"project : {be.read_attr('project_id')}  keyboard={be.read_attr('keyboard_id')}")
    print(f"kbd RGB : {' '.join(rgb)}  (EC level 0-50)")
    print(f"brightness: {be.read_attr('brightness')}  effect={be.read_attr('effect')}")
    print(f"keyboard power: {be.read_attr('keyboard_power')}")
    print(f"battery health: {be.read_attr('battery_health')}")
    print(f"shutdown USB power: {be.read_attr('shutdown_usb_power')}")
    print(f"AC recovery: {be.read_attr('ac_recovery')}")
    if be.has_attr("quiet_mode"):
        print(f"quiet mode: {be.read_attr('quiet_mode')}  (0x07A5 bit2)")
    if be.has_attr("smart_balance"):
        print(f"smart balance: {be.read_attr('smart_balance')}  (0x07AC bit1)")
    if be.has_attr("default_mode"):
        print(f"default mode: {be.read_attr('default_mode')}  (0x0782 RO)")
    print(f"fan duty: L={fan_duty[0]}% R={fan_duty[1]}%")
    print(f"fan rpm : L={fan_rpm[0]} R={fan_rpm[1]}")
    print(f"fan mode: {be.read_attr('fan_mode')}  (0x0751: 0x00 normal / 0x10 turbo / 0xA0 fanboost / 0x80 custom)")
    if be.has_attr("fan_curve"):
        # show first line of fan_curve for compact status
        curve = be.read_attr("fan_curve").splitlines()
        for line in curve:
            print(f"  {line}")
    cpu = be.read_attr("cpu_power_limits").split()
    gpu = be.read_attr("gpu_power").split()
    print(f"operating mode: {be.read_attr('operating_mode')}  (0x07E8 probe)")
    print(f"CPU limits: SPL={cpu[0]}W sPPT={cpu[1]}W fPPT={cpu[2]}W")
    print(f"GPU power : control={gpu[0]} TGP={gpu[1]}W")


def cmd_fan_curve_show(be: SysfsBackend) -> None:
    print(be.read_attr("fan_curve"), end="" if be.read_attr("fan_curve").endswith("\n") else "\n")


def cmd_fan_curve_set(be: SysfsBackend, src: Path) -> None:
    text = src.read_text()
    be.write_attr("fan_curve", text.strip())
    print(f"fan_curve written from {src}")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__,
                                     formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="cmd", required=True)
    map_parser = sub.add_parser("map")
    map_parser.add_argument("filter", nargs="?")
    sub.add_parser("sysfs")
    sub.add_parser("status")
    rgb = sub.add_parser("rgb", help="set RGB; input values are 0-255")
    rgb.add_argument("r", type=int)
    rgb.add_argument("g", type=int)
    rgb.add_argument("b", type=int)
    brightness = sub.add_parser("brightness", help="set brightness level 0-4; 0 is minimum, not off")
    brightness.add_argument("level", type=int)
    effect = sub.add_parser("effect", help="set the confirmed rainbow effect")
    effect.add_argument("name", choices=("rainbow",))
    keyboard_power = sub.add_parser("keyboard-power", help="set keyboard backlight power")
    keyboard_power.add_argument("state", choices=("on", "off"))
    battery_health = sub.add_parser("battery-health", help="set battery health preset")
    battery_health.add_argument("mode", choices=("long-life", "balanced", "workstation"))
    shutdown_usb = sub.add_parser("shutdown-usb-power", help="set USB power while shut down")
    shutdown_usb.add_argument("state", choices=("on", "off"))
    ac_recovery = sub.add_parser("ac-recovery", help="set automatic boot when AC is connected")
    ac_recovery.add_argument("state", choices=("on", "off"))
    quiet = sub.add_parser("quiet-mode", help="set quiet mode 0x07A5 bit2 (1=enabled)")
    quiet.add_argument("state", choices=("on", "off", "0", "1"))
    smart = sub.add_parser("smart-balance", help="set SmartBalance 0x07AC bit1")
    smart.add_argument("state", choices=("on", "off", "0", "1"))
    duty = sub.add_parser("fan-duty", help="set manual fan duty 0-100 (implies custom 0x80)")
    duty.add_argument("left", type=int)
    duty.add_argument("right", type=int)
    mode = sub.add_parser("fan-mode", help="set fan mode: normal/turbo/fanboost/custom or user-level1..5")
    mode.add_argument("name", help="normal, turbo, fanboost, custom, user-level1..5 (fanboost now 0xA0 CML)")
    fan_curve = sub.add_parser("fan-curve", help="fan curve 96B (0x0F00-0x0F5F) decoded")
    fan_curve.add_argument("action", choices=("show", "set"))
    fan_curve.add_argument("file", nargs="?", help="for set: path to text file with 96 ints")
    slot = sub.add_parser("fan-table-slot", help="load factory fan table slot 1/2/3 via 0x0741+0x0F5F protocol")
    slot.add_argument("slot", type=int, choices=(1, 2, 3))
    sub.add_parser("default-mode", help="show default fan mode 0x0782 (read-only)")
    args = parser.parse_args()

    if args.cmd == "map":
        cmd_map(args.filter)
        return 0
    if args.cmd == "sysfs":
        cmd_sysfs()
        return 0

    be = open_backend()
    if args.cmd == "status":
        cmd_status(be)
        return 0
    if args.cmd == "rgb":
        values = (args.r, args.g, args.b)
        if not all(0 <= value <= 255 for value in values):
            print("rgb values must be 0-255", file=sys.stderr)
            return 1
        levels = tuple(rgb_to_level(value) for value in values)
        be.write_attr("rgb", " ".join(map(str, levels)))
        be.write_attr("brightness", "4")
        print(f"rgb level={'/'.join(map(str, levels))} brightness=4")
        return 0
    if args.cmd == "brightness":
        if not 0 <= args.level <= 4:
            print("brightness must be 0-4", file=sys.stderr)
            return 1
        be.write_attr("brightness", str(args.level))
        return 0
    if args.cmd == "effect":
        be.write_attr("effect", args.name)
        return 0
    if args.cmd == "keyboard-power":
        be.write_attr("keyboard_power", "1" if args.state == "on" else "0")
        return 0
    if args.cmd == "battery-health":
        be.write_attr("battery_health", args.mode)
        return 0
    if args.cmd == "shutdown-usb-power":
        be.write_attr("shutdown_usb_power", "1" if args.state == "on" else "0")
        return 0
    if args.cmd == "ac-recovery":
        be.write_attr("ac_recovery", "1" if args.state == "on" else "0")
        return 0
    if args.cmd == "quiet-mode":
        val = "1" if args.state in ("on", "1") else "0"
        be.write_attr("quiet_mode", val)
        return 0
    if args.cmd == "smart-balance":
        val = "1" if args.state in ("on", "1") else "0"
        be.write_attr("smart_balance", val)
        return 0
    if args.cmd == "fan-duty":
        if not all(0 <= value <= 100 for value in (args.left, args.right)):
            print("fan duty must be 0-100", file=sys.stderr)
            return 1
        be.write_attr("fan_duty", f"{args.left} {args.right}")
        print(f"fan mode=custom(0x80) duty L={args.left}% R={args.right}%")
        return 0
    if args.cmd == "fan-mode":
        be.write_attr("fan_mode", args.name)
        return 0
    if args.cmd == "fan-curve":
        if args.action == "show":
            cmd_fan_curve_show(be)
            return 0
        else:
            if not args.file:
                print("fan-curve set requires <file>", file=sys.stderr)
                return 1
            cmd_fan_curve_set(be, Path(args.file))
            return 0
    if args.cmd == "fan-table-slot":
        be.write_attr("fan_table_slot", str(args.slot))
        print(f"fan_table_slot {args.slot} triggered (APExist 0→1 around 0x0F5F)")
        return 0
    if args.cmd == "default-mode":
        print(be.read_attr("default_mode"))
        return 0
    return 1


if __name__ == "__main__":
    sys.exit(main())
