#!/usr/bin/env python3
"""Filter the shared GCU EC write catalog for the JIAOLONG X6DR55 path.

This is a static candidate report. It never calls GCUService and never writes EC.
Only dynamic capture and Linux hardware tests promote a candidate to validated.
"""

from __future__ import annotations

import argparse
from collections import defaultdict
import json
from pathlib import Path
import re
from typing import Any


SELECTED_FEATURES = (
    "GCUService.MySystem.BatteryProtection2.",
    "MyControlCenter.MySettingManager.",
    "MyControlCenter.MyRgbKeyboard.SingleZone.",
    "GCUService.MyFan.Overclocking.GpuFeatures.",
    "MyControlCenter.MyFan.MyFanManager_RamFan1p5.",
    "MyControlCenter.MyFan.MyFanManager_RamFan1p5_CML.",
)

COMPARISON_FEATURES = (
    "MyControlCenter.MyFan.MyFanManager_RamFan1p5_CML_NV.",
    "MyControlCenter.MyFan.MyFanManager_RamFan1p5_NV.",
    "MyControlCenter.MyFan.MyFanManager_RamFan1p5_Normal.",
)

EXCLUDED_FEATURES = (
    "MyControlCenter.MyFanManager_Intel.",
    "MyControlCenter.MyFanManager_QC.",
    "MyControlCenter.MyRgbLightBar",
    "MyRGBKeyboard.HIDLightbar",
    "MyECIO.MyEcCtrl.SetCustomModetoEC",
)

KNOWN_MACHINE_ADDRESSES = {
    "0x0706": "custom-mode selector candidate",
    "0x0726": "AC recovery bit 0x08",
    "0x0743": "GPU configurable-TGP/Dynamic-Boost control candidate",
    "0x0744": "GPU configurable-TGP target/offset candidate",
    "0x0745": "GPU Dynamic Boost total-processing-power target candidate",
    "0x0746": "GPU Dynamic Boost maximum TGP candidate",
    "0x0751": "fan mode/FanBoost; Linux verified",
    "0x0767": "RGB commit and shutdown USB power bit 0x10",
    "0x0769": "keyboard RGB red level",
    "0x076A": "keyboard RGB green level",
    "0x076B": "keyboard RGB blue level",
    "0x0783": "shared Intel/other PL1 candidate; do not use for this AMD path",
    "0x0784": "shared Intel/other PL2 candidate; do not use for this AMD path",
    "0x0785": "shared Intel/other PL4 candidate; do not use for this AMD path",
    "0x078C": "keyboard brightness/power; Linux path dynamically verified in Windows",
    "0x07A5": "power LED/overboost status candidate",
    "0x07A6": "battery health mode bits 0x30; Windows verified",
    "0x07A7": "AMD SPL observation",
    "0x07A8": "AMD sPPT observation",
    "0x07A9": "AMD fPPT observation",
    "0x07C5": "Whisper/safety/keyboard preparation shared candidate",
    "0x07D0": "internal battery threshold candidate; not user free limit",
    "0x07E8": "platform mode raw observation",
}


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Build the JIAOLONG X6DR55 GCU EC candidate map.")
    parser.add_argument("--catalog", type=Path, default=Path("gcu_ec_write_sites.json"))
    parser.add_argument("--facts", type=Path, default=Path("jiaolong-machine-facts.json"))
    parser.add_argument("--output", type=Path, default=Path("jiaolong_ec_candidates.json"))
    return parser.parse_args()


def selected(feature: str) -> bool:
    if any(feature.startswith(prefix) for prefix in EXCLUDED_FEATURES + COMPARISON_FEATURES):
        return False
    return any(feature.startswith(prefix) for prefix in SELECTED_FEATURES)


def comparison(feature: str) -> bool:
    return any(feature.startswith(prefix) for prefix in COMPARISON_FEATURES)


def confidence(feature: str, address: str | None) -> str:
    if feature in {
        "MyControlCenter.MySettingManager.UserSetAcRecoverySwitch",
        "MyControlCenter.MySettingManager.USB_Charger_ON",
        "MyControlCenter.MySettingManager.USB_Charger_OFF",
        "GCUService.MySystem.BatteryProtection2.SetHealthProtectionHigh",
        "GCUService.MySystem.BatteryProtection2.SetHealthProtectionMiddle",
        "GCUService.MySystem.BatteryProtection2.SetHealthProtectionLow",
        "MyControlCenter.MyRgbKeyboard.SingleZone.SetPowerDisable_EC",
        "MyControlCenter.MyRgbKeyboard.SingleZone.SetBrightness_EC",
    }:
        return "static-and-dynamic-confirmed"
    if feature.startswith("MyControlCenter.MyFan.MyFanManager_RamFan1p5_CML."):
        return "selected-manager-static-candidate"
    if feature.startswith("GCUService.MyFan.Overclocking.GpuFeatures."):
        return "AMD-NVIDIA-static-candidate"
    return "shared-static-candidate"


def main() -> int:
    args = parse_args()
    catalog = json.loads(args.catalog.read_text(encoding="utf-8"))
    facts = json.loads(args.facts.read_text(encoding="utf-8"))
    features: dict[str, Any] = catalog["by_feature"]
    selected_features = {name: value for name, value in features.items() if selected(name)}
    comparison_features = {name: value for name, value in features.items() if comparison(name)}

    by_address: dict[str, list[dict[str, Any]]] = defaultdict(list)
    for feature, record in selected_features.items():
        for address in record.get("constant_addresses", []):
            by_address[address].append({
                "feature": feature,
                "confidence": confidence(feature, address),
                "signature": record.get("signature"),
                "callsites": record.get("callsites", 0),
            })
        for expression in record.get("dynamic_address_sources", []):
            by_address["dynamic:" + expression].append({
                "feature": feature,
                "confidence": confidence(feature, None),
                "signature": record.get("signature"),
                "callsites": record.get("callsites", 0),
            })

    for entries in by_address.values():
        entries.sort(key=lambda item: (item["confidence"], item["feature"]))

    selected_manager = "MyControlCenter.MyFan.MyFanManager_RamFan1p5_CML"
    selection_basis = [
        "ProjectID=0x1A / non-commercial path",
        "RamFan1p5Support=1",
        "CustomizeTarget=56, which falls through the recovered MyFanCtrl constructor branch to CML",
        "IsAMDPlatform=1 and IsNvGpu=1",
    ]
    document = {
        "machine": facts["machine"],
        "source_catalog": str(args.catalog),
        "source_facts": str(args.facts),
        "safety": "Static candidate report only; no GCUService method invoked and no EC/ACPI write performed.",
        "selection": {
            "selected_fan_manager": selected_manager,
            "basis": selection_basis,
            "not_proof_of_execution": "Use a same-process Frida capture and GcuRuntimeMap --capture to promote a method to runtime-confirmed.",
        },
        "known_machine_values": facts.get("known_ec_values", {}),
        "registry_support": facts.get("registry_support", {}),
        "address_notes": KNOWN_MACHINE_ADDRESSES,
        "selected_feature_count": len(selected_features),
        "comparison_feature_count": len(comparison_features),
        "selected_features": selected_features,
        "comparison_features": comparison_features,
        "excluded_paths": {
            "Intel": "CPU is AMD; Intel manager paths excluded.",
            "QC": "Not selected by the recovered RamFan1p5 branch; retain only for comparison.",
            "Normal": "CustomizeTarget 56 does not select Normal in the recovered branch.",
            "CML_NV": "NVIDIA-specific sibling retained only as comparison; current branch selects CML.",
            "free_battery_limit": "UI exposes three health presets; 0x07B9/0x07D0 remain internal candidates.",
        },
        "next_runtime_capture": [
            "Start the real GCUService and GCUBridge, then run Start-ControlCapture.ps1.",
            "Mark one action at a time: mode-office, mode-performance, mode-turbo-weak, mode-turbo-medium, mode-turbo-strong, custom-profile.",
            "Keep the full JSONL and the GCUService PID; do not restart the service before snapshot resolution.",
            "Run GcuRuntimeMap with --pid that same GCUService PID and --capture the JSONL, then rebuild the catalog.",
        ],
    }
    args.output.write_text(json.dumps(document, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({
        "selected_feature_count": len(selected_features),
        "comparison_feature_count": len(comparison_features),
        "address_groups": len(by_address),
        "selected_fan_manager": selected_manager,
        "output": str(args.output.resolve()),
    }, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
