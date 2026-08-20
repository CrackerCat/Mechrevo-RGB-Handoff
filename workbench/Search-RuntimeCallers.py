"""Find methods whose DirectCalls reference selected managed targets.

Reads the full gcu-runtime-prepared-map.json and prints the containing
method for every DirectCall whose ManagedTarget matches the filter.

Usage:
  py Search-RuntimeCallers.py 'SmartApcTableCtrl.WriteSMAPCTable'
  py Search-RuntimeCallers.py 'SetCustomModetoEC|SmartApcTable'

When --callsite is given, also prints the DirectCall Context lines so the
call argument flow can be reviewed.
"""

from __future__ import annotations

import argparse
import json
import re
import sys

sys.stdout.reconfigure(encoding="utf-8", errors="replace")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("filter", help="regex matched against ManagedTarget")
    parser.add_argument("--map", default="gcu-runtime-prepared-map.json")
    parser.add_argument("--caller", help="only show calls from methods matching this regex")
    parser.add_argument("--callsite", action="store_true", help="print the call context frame")
    parser.add_argument("--limit", type=int, default=200)
    args = parser.parse_args()

    pattern = re.compile(args.filter, re.IGNORECASE)
    caller_pattern = re.compile(args.caller, re.IGNORECASE) if args.caller else None

    data = json.load(open(args.map, encoding="utf-8"))
    found = 0
    for m in data["methods"]:
        if caller_pattern and not caller_pattern.search(
                f"{m.get('Type','')} {m.get('Name','')}"):
            continue
        hits: list[dict] = []
        for c in m.get("DirectCalls") or []:
            t = c.get("ManagedTarget") or ""
            if pattern.search(t):
                hits.append(c)
        if not hits:
            continue
        found += 1
        print(f"{m.get('Token')} | {m.get('Type')} . {m.get('Name')}")
        for h in hits:
            ip = h.get("Instruction")
            target = h.get("ManagedTarget")
            print(f"   call {ip} -> {target}")
            if args.callsite:
                for line in (h.get("Context") or [])[-10:]:
                    print(f"      {line}")
        if found >= args.limit:
            print(f"-- stopped at {args.limit} methods --", file=sys.stderr)
            break
    print(f"-- {found} method(s) --", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())