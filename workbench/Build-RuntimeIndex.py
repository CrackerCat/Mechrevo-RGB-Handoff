"""Build a compact, searchable index over the prepared runtime map.

Reads gcu-runtime-prepared-map.json (81 MB) once and writes
gcu-runtime-index.json with:

  methods[]:
    Type, Name, Signature, Token, MethodDesc, NativeCode, HotSize,
    HotCodeBase64 (only for methods that touched EC/IOCTL candidates or
    matched interesting name patterns), IlKind, DirectCalls (short form),
    NativeEcCandidateConstants, NativeIoctlCandidateConstants

  name_hits: methods whose Type/Name match interesting patterns
    (deep sleep, fan, power, RGB, keyboard, battery, USB, thermal...)

Use it before any further analysis to avoid re-parsing the 81 MB file.
"""

from __future__ import annotations

import base64
import json
import re
from pathlib import Path

RUNTIME = Path("gcu-runtime-prepared-map.json")
OUT = Path("gcu-runtime-index.json")

INTERESTING = re.compile(
    r"(?i)(deepsleep|sleep|ramfan|fan|power|custommode|smapc|apctable|profile|"
    r"eco|office|turbo|boost|whisper|battery|charg|usb|acrecov|keyboard|rgb|"
    r"backlight|brightness|light|thermal|temp|cpu|gpu|tgp|dynamicboost|spl|sppt|"
    r"fppt|pl1|pl2|pl4|pwm|duty|led|project|kb_|ecram|myec|oem)"
)


def interesting(method: dict) -> bool:
    blob = f"{method.get('Type','')} {method.get('Name','')}"
    return bool(INTERESTING.search(blob))


def main() -> int:
    if not RUNTIME.is_file():
        print(f"missing {RUNTIME}")
        return 2
    data = json.loads(RUNTIME.read_text(encoding="utf-8"))
    kept = 0
    out_methods = []
    for m in data["methods"]:
        ec_cands = m.get("NativeEcCandidateConstants") or []
        io_cands = m.get("NativeIoctlCandidateConstants") or []
        is_interesting = interesting(m)
        has_hw = bool(ec_cands) or bool(io_cands)
        if not (is_interesting or has_hw):
            continue
        rec = {
            "Type": m.get("Type"),
            "Name": m.get("Name"),
            "Signature": m.get("Signature"),
            "Token": m.get("Token"),
            "MethodDesc": m.get("MethodDesc"),
            "NativeCode": m.get("NativeCode"),
            "HotSize": m.get("HotSize"),
            "IlKind": m.get("IlKind"),
            "NativeEcCandidateConstants": ec_cands,
            "NativeIoctlCandidateConstants": io_cands,
            "DirectCalls": m.get("DirectCalls") or [],
        }
        if is_interesting and m.get("HotCodeBase64") and m.get("HotSize", 0) <= 0x4000:
            rec["HotCodeBase64"] = m["HotCodeBase64"]
            kept += 1
        out_methods.append(rec)

    summary = {
        "source": str(RUNTIME),
        "sourcePid": data.get("sourcePid"),
        "capturedAt": data.get("capturedAt"),
        "totalMethods": data.get("summary", {}).get("methods"),
        "indexedMethods": len(out_methods),
        "withHotCode": kept,
    }
    OUT.write_text(json.dumps({
        "summary": summary,
        "methods": out_methods,
    }, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(json.dumps(summary, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())