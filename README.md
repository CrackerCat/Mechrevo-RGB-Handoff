# 蛟龙 X6DR55 — Mechrevo Control Center 逆向工程 / Linux 驱动交接

日期 2026-08-20    BIOS N.1.40MRO56   本目录可整目录带回 Linux

**入口文档（根目录，按顺序读）：**
- `HANDOFF.txt` — 切回 Linux 后的执行清单 + 静态逆向交付（§8，含驱动已知问题）
- `FINDINGS.txt` — 协议细节、历史陷阱、落地顺序
- `JIAOLONG_EC_MEMORY_MAP.md` — **EC 内存结构全图**（纯静态逆向，方法级证据）
- `GCU_REVERSE_ENGINEERING.txt` — 运行时逆向方法、覆盖与限制

---

## 目录布局

```
Mechrevo-RGB-Handoff/
├── README.md                    本索引（四个入口文档见上）
├── linux-driver/                驱动单元（整目录可拷到 Linux 编译）
│   ├── inou_ec.c                内核驱动 0.6（未改动；已知问题见 HANDOFF §8）
│   ├── Makefile / mechrevo_ec.py（sysfs 解码 CLI）
│   └── inou_ec.ko /.o /.mod* / Module.symvers / modules.order / .*.cmd   已构建产物
├── re-tools/                    .NET 逆向工具项目（各自 dotnet run）
│   ├── GcuMethodDump/           离线反汇编器（--token/--window/--verbose）
│   ├── GcuRuntimeMap/           CLRMD + Iced 原生方法解析器（--pid 动态 / --capture 解析）
│   └── GcuStaticMap/            磁盘 CIL 保护范围扫描器
├── workbench/                   逆向工作台：脚本 + 结构数据 + 运行时二进制（同目录互引）
│   ├── ec_map.json              169 条符号目录 + static_re_evidence + dynamic_validated
│   ├── gcu_ecspec.json          结构化 EC 规格
│   ├── gcu_control_schema.json  控制模式/平面
│   ├── gcu-runtime-*.json / gcu-static-*.json   运行时/静态证据链
│   ├── jiaolong-machine-facts.json / jiaolong_ec_candidates.json
│   ├── GCUService.live.bin / GCUService.unmapped.exe   运行时快照 / 磁盘程序
│   ├── *.py                    构建与检索脚本（Build-GCU-ECWriteMap / Build-JiaolongECMap / Build-RuntimeIndex / Extract-GCUStrings / Search-RuntimeCallers / Analyze-Capture）
│   ├── *.ps1                    抓包与宿主脚本（Capture、Start-*、Dump-*、Host-*）
│   └── frida-power-hook.js      被动 EC/IOCTL/UEFI hook
└── archive/                     归档
    ├── captures/   旧抓包目录 capture-20260819-*、dnSpy 反编译中间件 _dnspy_*、MSIX 载荷 _ccu_msix
    ├── dumps/      证据文本 dump-*.txt、ecdump-*、权威抓包 control-capture-20260820-100548.jsonl
    └── scripts-rgb/ RGB 键盘一次性调试脚本 _*.ps1、Identify/Restore-KBColor、_*.txt
```

## 常用命令

```bash
# Linux 侧（整目录带回后）
cd linux-driver && make && sudo insmod ./inou_ec.ko
sudo python3 ./mechrevo_ec.py status

# Windows 侧（逆向工作台）
py workbench\Build-RuntimeIndex.py            # 运行时索引（gcu-runtime-prepared-map.json → gcu-runtime-index.json）
py workbench\Build-GCU-ECWriteMap.py          # EC 写调用点目录 → gcu_ec_write_sites.json
dotnet run --project re-tools\GcuRuntimeMap --configuration Release -- --pid <PID> --output workbench\gcu-runtime-prepared-map.json
dotnet run --project re-tools\GcuMethodDump -c Release -- --token 0x06001a13 --window
```

## 本机判定与地址红线

- 机型：AMD + NVIDIA + RamFan1p5Support=1 → 路径 `MyFanManager_RamFan1p5_CML` / `FanTable_Manager1p5_CML`
- 共享字节必须 RMW，禁止整字节覆盖：`0x0726`(bit3) `0x0767`(bit2) `0x078C`(bit2) `0x07A6`(0x30)
- 不提供任意地址写接口；0x0741(AP-Exist)、0x0F5F/0x0F5D/0x0F5E(表槽协议) 仅在 JIAOLONG_EC_MEMORY_MAP.md §4.1/§6.2 给出，未写入驱动

## 一句话速查（详见 JIAOLONG_EC_MEMORY_MAP.md）

| 地址 | 用途 | 读写 |
|---|---|---|
| 0x0751 | 档位字节 0x00/0x10/0xA0/0x80 | 写 |
| 0x07A5 | 状态字节（bit0-1 LED/bit2 静音/bit4 超频/bit7 电源） | RMW |
| 0x07AC | SmartBalance bit1 | RMW |
| 0x0743-0x0746 | GPU 成品（DB 使能/TGP/总目标/上限） | 写 |
| 0x0782 / 0x0730-0x0738 / 0x07A7-0x07AA | 默认值 | 只读 |
| 0x0F00-0x0F5F | 风扇曲线 96 字节（Duty=×2） | 写 |
| 0x0F5F/0x0F5D/0x0F5E | 表槽加载协议 | 写+读回 |
| SMAPCTABLE | 成品功率表（IOCTL 0x9C40A500，9 字节） | 驱动通道 |
| 深度睡眠 | 注册表 + powercfg | 无 EC |