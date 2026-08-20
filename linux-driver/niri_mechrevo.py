#!/usr/bin/env python3
"""
niri_mechrevo — niri-friendly helper for inou_ec

Provides niri-bindable actions for Mechrevo X6DR55 structured EC controls.
All writes are via decoded sysfs (no raw EC). Designed for niri + noctalia.

Usage (add to niri binds.kdl):
  Mod+M         { spawn "python3" "/path/to/niri_mechrevo.py" "gui"; }
  Mod+Shift+F   { spawn "python3" "/path/to/niri_mechrevo.py" "fanboost-toggle"; }
  Mod+Ctrl+Q    { spawn "python3" "/path/to/niri_mechrevo.py" "quiet-toggle"; }
  XF86Tools     { spawn "python3" "/path/to/niri_mechrevo.py" "cycle-mode"; }

Or directly:
  python3 niri_mechrevo.py gui
  python3 niri_mechrevo.py fanboost-toggle
  python3 niri_mechrevo.py status --json

Requires inou_ec.ko loaded. Uses notify-send for OSD if available.
"""
import sys, json, subprocess
from pathlib import Path

SYSFS = None
for p in sorted(Path("/sys/bus/acpi/devices").glob("INOU0000:*/fan_mode")):
    SYSFS = p.parent
    break

def r(name):
    try: return (SYSFS / name).read_text().strip()
    except Exception as e: return f"ERR:{e}"

def w(name, val):
    try:
        (SYSFS / name).write_text(str(val)+"\n")
        return None
    except PermissionError:
        # Try sudo -n first (passwordless via /etc/sudoers.d/mechrevo), then pkexec
        for cmd in (["sudo","-n","tee",str(SYSFS / name)], ["pkexec","tee",str(SYSFS / name)]):
            try:
                proc = subprocess.run(cmd, input=str(val)+"\n", text=True,
                                      capture_output=True, timeout=10)
                if proc.returncode == 0:
                    return None
            except Exception:
                continue
        return "need root — install: sudo cp mechrevo.sudoers.example /etc/sudoers.d/mechrevo && sudo sed -i s/pp/$USER/g /etc/sudoers.d/mechrevo && sudo chmod 440 /etc/sudoers.d/mechrevo; or run pkexec"
    except Exception as e:
        return str(e)

def notify(title, body=""):
    try:
        subprocess.run(["notify-send", title, body], check=False, timeout=2)
    except: pass
    # also try noctalia OSD if present
    try:
        subprocess.run(["noctalia","msg","osd","show", f"{title}: {body}"], timeout=1, check=False)
    except: pass
    print(f"{title}: {body}")

def cmd_status(args):
    if not SYSFS:
        print("inou_ec not loaded", file=sys.stderr); return 1
    data = {n: r(n) for n in ("project_id","keyboard_id","fan_mode","fan_duty","fan_rpm","quiet_mode","smart_balance","default_mode","battery_health")}
    if "--json" in args:
        print(json.dumps(data, ensure_ascii=False, indent=2))
    else:
        for k,v in data.items():
            print(f"{k}: {v}")
    return 0

def cmd_gui(args):
    # spawn the PyQt5 GUI (floating window rule in niri)
    gui = Path(__file__).with_name("mechrevo_gui.py")
    # niri will float it via window rule; just spawn
    # Use sudo -E if not root
    if SYSFS and not os.access(SYSFS / "fan_mode", os.W_OK):
        # try pkexec
        subprocess.Popen(["pkexec","python3",str(gui)])
    else:
        subprocess.Popen(["python3",str(gui)])
    return 0

def cmd_fanboost_toggle(args):
    if not SYSFS: return 1
    cur = r("fan_mode")
    target = "normal" if "fanboost" in cur else "fanboost"
    err = w("fan_mode", target)
    if err: notify("fan_mode", err)
    else: notify("Fan", target)
    return 0

def cmd_cycle_mode(args):
    if not SYSFS: return 1
    order = ["normal","turbo","fanboost","custom"]
    cur = r("fan_mode").strip()
    try: idx = order.index(cur)
    except: idx = -1
    nxt = order[(idx+1)%len(order)]
    err = w("fan_mode", nxt)
    if err: notify("fan_mode", err)
    else: notify("Fan mode", nxt)
    return 0

def cmd_quiet_toggle(args):
    if not SYSFS: return 1
    cur = r("quiet_mode")
    nxt = "0" if cur=="1" else "1"
    err = w("quiet_mode", nxt)
    notify("Quiet", "on" if nxt=="1" else "off")
    return 0

def cmd_smart_toggle(args):
    if not SYSFS: return 1
    cur = r("smart_balance")
    nxt = "0" if cur=="1" else "1"
    w("smart_balance", nxt)
    notify("SmartBalance", nxt)
    return 0

import os
CMDS = {
    "status": cmd_status,
    "gui": cmd_gui,
    "fanboost-toggle": cmd_fanboost_toggle,
    "cycle-mode": cmd_cycle_mode,
    "quiet-toggle": cmd_quiet_toggle,
    "smart-toggle": cmd_smart_toggle,
}

def main():
    if len(sys.argv)<2 or sys.argv[1] not in CMDS:
        print(f"usage: {sys.argv[0]} {{{'|'.join(CMDS)}}}", file=sys.stderr)
        return 1
    return CMDS[sys.argv[1]](sys.argv[2:])

if __name__ == "__main__":
    sys.exit(main())
