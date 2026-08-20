#!/usr/bin/env python3
"""Build a feature-oriented EC write-site catalog from GcuRuntimeMap output."""

from __future__ import annotations

import argparse
from collections import Counter, defaultdict
import json
from pathlib import Path
import re
from typing import Any

ADDRESS_ASSIGN = re.compile(r"\b(?P<op>mov|movzx|lea) r8d,(?P<source>.+)$", re.IGNORECASE)
IMMEDIATE = re.compile(r"^(?P<hex>[0-9a-f]+)h$", re.IGNORECASE)
VALUE_REGISTER = re.compile(r"\b(?:r9d|r9b)\b", re.IGNORECASE)
HARDWARE_TARGETS = (
    "MyECIO.MyEcCtrl.Write(",
    "MyECIO.AcpiCtrl.Write(",
    ".WMIWriteECRAM(",
    "MyECIO.AcpiCtrl.WriteACPI(",
    "MyECIO.AcpiCtrl.WriteSmartApcTable",
)
WRAPPER_METHODS = {
    "MyECIO.MyEcCtrl.Write",
    "MyECIO.AcpiCtrl.Write",
    "MyECIO.AcpiCtrl.WriteACPI",
}


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Associate protected GCU native methods with EC write callsites.")
    parser.add_argument("runtime_map", type=Path, nargs="?", default=Path("gcu-runtime-prepared-map.json"))
    parser.add_argument("--ec-map", type=Path, default=Path("ec_map.json"))
    parser.add_argument("--output", type=Path, default=Path("gcu_ec_write_sites.json"))
    return parser.parse_args()


def collect_address_names(value: Any, path: tuple[str, ...] = ()) -> dict[int, set[str]]:
    result: dict[int, set[str]] = defaultdict(set)
    if isinstance(value, dict):
        for key, child in value.items():
            match = re.fullmatch(r"0x([0-9a-fA-F]{3,4})", key)
            next_path = path + (key,)
            if match:
                address = int(match.group(1), 16)
                name = None
                if isinstance(child, dict):
                    name = child.get("name")
                result[address].add(str(name or "/".join(path)))
            nested = collect_address_names(child, next_path)
            for address, names in nested.items():
                result[address].update(names)
    elif isinstance(value, list):
        for index, child in enumerate(value):
            nested = collect_address_names(child, path + (str(index),))
            for address, names in nested.items():
                result[address].update(names)
    return result


def parse_address(context: list[str]) -> tuple[int | None, str | None]:
    assignment = None
    for instruction in reversed(context):
        match = ADDRESS_ASSIGN.search(instruction)
        if not match:
            continue
        source = match.group("source").strip()
        if source.lower() in {"r8w", "r8b"}:
            continue
        assignment = (match.group("op").lower(), source)
        break
    if assignment is None:
        return None, None
    operation, source = assignment
    immediate = IMMEDIATE.fullmatch(source)
    if immediate:
        return int(immediate.group("hex"), 16), source
    if operation == "lea" and source.startswith("[") and source.endswith("]"):
        return None, "indexed " + source[1:-1]
    return None, source


def value_flow(context: list[str]) -> list[str]:
    return [instruction for instruction in context if VALUE_REGISTER.search(instruction)]


def feature_name(type_name: str, method_name: str) -> str:
    return f"{type_name}.{method_name}"


def main() -> int:
    args = parse_args()
    runtime = json.loads(args.runtime_map.read_text(encoding="utf-8"))
    address_names: dict[int, set[str]] = defaultdict(set)
    if args.ec_map.is_file():
        for address, names in collect_address_names(json.loads(args.ec_map.read_text(encoding="utf-8"))).items():
            address_names[address].update(names)

    sites: list[dict[str, Any]] = []
    methods_with_hardware_calls: set[str] = set()
    direct_ec_write_methods: set[str] = set()
    for method in runtime["methods"]:
        feature = feature_name(method["Type"], method["Name"])
        for call in method.get("DirectCalls", []):
            target = call.get("ManagedTarget") or ""
            if not any(fragment in target for fragment in HARDWARE_TARGETS):
                continue
            methods_with_hardware_calls.add(method["Token"])
            context = call.get("Context", [])
            address, address_source = parse_address(context)
            direct_ec = "MyEcCtrl.Write(" in target or "AcpiCtrl.Write(" in target
            if direct_ec and feature not in WRAPPER_METHODS:
                direct_ec_write_methods.add(method["Token"])
            sites.append({
                "token": method["Token"],
                "type": method["Type"],
                "method": method["Name"],
                "signature": method["Signature"],
                "feature": feature,
                "transport": target,
                "call_instruction": call["Instruction"],
                "address": f"0x{address:04X}" if address is not None else None,
                "address_source": address_source,
                "address_names": sorted(address_names.get(address, set())) if address is not None else [],
                "value_flow": value_flow(context),
                "context": context,
            })

    by_address: dict[str, list[dict[str, Any]]] = defaultdict(list)
    dynamic_sites = 0
    for site in sites:
        if site["address"] is None:
            dynamic_sites += 1
            continue
        by_address[site["address"]].append({
            "token": site["token"],
            "feature": site["feature"],
            "value_flow": site["value_flow"],
            "transport": site["transport"],
        })

    by_feature: dict[str, dict[str, Any]] = {}
    for feature, feature_sites in sorted(
        ((feature, list(group)) for feature, group in _group_sites_by_feature(sites)),
        key=lambda pair: pair[0],
    ):
        by_feature[feature] = {
            "token": feature_sites[0]["token"],
            "signature": feature_sites[0]["signature"],
            "callsites": len(feature_sites),
            "constant_addresses": sorted({site["address"] for site in feature_sites if site["address"]}),
            "dynamic_address_sources": sorted({
                site["address_source"] for site in feature_sites
                if site["address"] is None and site["address_source"]
            }),
            "transports": sorted({site["transport"] for site in feature_sites}),
        }

    document = {
        "source": str(args.runtime_map),
        "generated_from": runtime.get("safety"),
        "scope": (
            "Every direct callsite in prepared protected native methods targeting MyEcCtrl/AcpiCtrl EC writes, "
            "WMIWriteECRAM, WriteACPI, or SmartApc writes. Dynamic addresses are retained rather than guessed."
        ),
        "limits": [
            "Shared OEM assembly contains paths for many machines; a callsite is not proof that X6DR55 executes it.",
            "Indirect delegate/reflection/native calls cannot be attributed by direct-call analysis alone.",
            "Address and value sources loaded from fields or registers remain symbolic until runtime tracing supplies values.",
        ],
        "summary": {
            "prepared_runtime_methods": runtime["summary"]["methods"],
            "hardware_write_callsites": len(sites),
            "methods_with_hardware_write_calls": len(methods_with_hardware_calls),
            "direct_ec_write_methods_excluding_wrappers": len(direct_ec_write_methods),
            "constant_address_callsites": len(sites) - dynamic_sites,
            "dynamic_address_callsites": dynamic_sites,
            "unique_constant_addresses": len(by_address),
            "transports": dict(sorted(Counter(site["transport"] for site in sites).items())),
        },
        "by_address": dict(sorted(by_address.items())),
        "by_feature": by_feature,
        "callsites": sites,
    }
    args.output.write_text(json.dumps(document, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(document["summary"], ensure_ascii=False))
    print(f"Wrote {args.output.resolve()}")
    return 0

def _group_sites_by_feature(sites: list[dict[str, Any]]):
    grouped: dict[str, list[dict[str, Any]]] = defaultdict(list)
    for site in sites:
        grouped[site["feature"]].append(site)
    return grouped.items()



if __name__ == "__main__":
    raise SystemExit(main())
