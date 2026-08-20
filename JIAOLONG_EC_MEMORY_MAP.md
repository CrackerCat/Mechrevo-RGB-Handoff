# 蛟龙系列 EC 内存结构（静态逆向全图）

日期 2026-08-20   目标 X6DR55 / ProjectID 0x1A / BIOS N.1.40MRO56
目录 D:\Mechrevo-RGB-Handoff
方法：**纯静态**（CLRMD 运行时快照 + 离线 Iced 反汇编 + 元数据字符串），不需要提权、不需要抓包。

本图回答：GCUService 背后每个 EC 地址"是谁在写、写什么值、什么掩码、走哪条代码路径"。
证据链：workbench/gcu-runtime-prepared-map.json（10385 个方法含原生字节码）、workbench/gcu_ec_write_sites.json（573 个硬件写调用点）、
workbench/gcu-static-write-map.json、workbench/GCUService.unmapped.exe（元数据完整）。反汇编工具 re-tools/GcuMethodDump/ 可离线复跑任意方法。

本机路径判定（workbench/jiaolong-machine-facts.json）：AMD + NVIDIA + RamFan1p5Support=1 → MyFanManager_RamFan1p5_CML + FanTable_Manager1p5_CML。
文档中"Intel 系 / QC 系 / NV 系"列为其它项目路径，仅用于解释同名地址的重载，不要在本机套用。

---

## 0. 速查：本机可写 / 只读 / 勿碰

| 区域 | 行为 | 读写 | 依据 |
|---|---|---|---|
| 0x0751 | 风扇模式字节（0x00/0x10/0xA0/0x80 档位，见 §1） | 写 | CML.SetFanMode 6 分支直写 |
| 0x07A5 | 状态字节 RMW（bit0-1 LED、bit2 静音、bit4 超频、bit7 电源状态） | RMW | CML 四个 setter 反汇编 |
| 0x07A6 | 杂项状态（bit4-5 电池保护、bit3 触控板 LED、bit2 麦克风 LED；Intel/QC 系 SetApExist 直写同址） | RMW | 写调用点 + 抓包 |
| 0x0741 | 主机在位 AP-Exist（0/1 直写；表刷新前后环绕） | 写 | MyEcCtrl.Set_APExistToEC（0x0600064d） |
| 0x07AC | SmartBalance 开关（RMW bit1：开 or 0x02 / 关 and 0xFD） | RMW | EnableOrDisableSmartBalance（0x0600198b） |
| 0x07C5 | 状态字节（bit6 电池 logo、GPU whisper、风扇独立控制、安全跳过） | RMW | SetEcFanControlRespective 等 19 调用点 |
| 0x0743-0x0746 | GPU 字节：DB 使能 / ConfigurableTGP / DB 总目标 / DB 上限 | 写 | CML/GPUFeatures setter |
| 0x0782 | 默认(上电)模式字节，只读 | 读 | CML.GetDefaultMode |
| 0x0730-0x0738 | Gaming/Office PL1/PL2/PL4/(D) + Tau 默认值，只读 | 读 | 全部 Get*.DefaultValue |
| 0x07A7-0x07AA | AMD SPL/sPPT/fPPT/TccTarget 默认值，只读 | 读 | CML.GetTurboPLDefaultValue |
| 0x07D8-0x07DA | Gaming/Office/Turbo TccOffset 默认值，只读 | 读 | GetTccDefaultValue |
| 0x0783-0x0787 | Intel 系 PL1/PL2/PL4/Tcc/FanSwitch 设定；本机 AMD 路径不写 | 勿碰 | SetPL1Value 属 Intel 应用逻辑 |
| 0x07E8 | 基类 Disable/SetDefaultMode/SetFanMode 一律清 0 | 勿碰 | 3 个调用点全 xor r9d,r9d |
| 0x0F00-0x0F5F | 风扇曲线 96 字节 = CPU 48 + GPU 48（表存取），见 §6 | 写 | SetEcFanTable_Cpu/Gpu 反汇编 |
| 0x0F5F / 0x0F5D / 0x0F5E | 表槽加载命令 / 状态握手 / 状态握手（写标记后直接读回，无轮询循环） | 写+读回 | RefreshDefaultFanTable(槽1/2/3) |
| — | 深度睡眠 | **无 EC 接口** | 注册表 + RunCmd，见 §8 |
| — | SMAPCTABLE 9 字节 | 非直接 RAM：驱动 IOCTL 0x9C40A500 | 见 §7 |

---

## 1. 模式字节 0x0751（风扇模式 / 性能档主控）

CML.SetFanMode(UInt32)（token 0x060018de，native 0x7fff40f32e60）6 个写分支全部直写 0x0751：

| 分支 | 值 | 含义（对照 gcu_ecspec 0x0751 枚举） |
|---|---|---|
| 选择器返回值 | `movzx r9d, al` | 自定义/默认模式字节（0x80=CUSTOM） |
| xor r9d,r9d | 0x00 | Normal / 平衡 |
| mov r9d,0A0h | 0xA0 | FanBoost / 狂暴 |
| mov r9d,10h | 0x10 | Turbo / 性能 |
| mov r9d,10h（第二处） | 0x10 | Turbo 分支重复 |

任何"性能档切换"操作的主写点就是这一个方法；Linux 驱动照旧写 0x0751 即可，与之前动态结论一致。

## 2. 0x0782 —— 默认模式（只读）

CML.GetDefaultMode()（0x060018eb）调用 MyEcCtrl.Read("", 0x0782, &out) 后返回。
含义：EC/BIOS 侧"上电默认档位"。对 Linux：只读，用于判断是否要主动应用一次档位。

## 3. 0x07A5 —— 功率状态字节（RMW，全族共享）

四个 CML setter 反汇编（token 0x060018ec/0x060018ed/0x060018ee/0x060018ef）模式完全一致：
**Read(0x07A5) → 本地位运算 → Write(0x07A5, 新值)**。

| 方法 | 位掩码（清位） | 置位值 | 位 |
|---|---|---|---|
| SetPowerLedStatus | and 0xFC | edi ∈ {1,2} | bit0-1 电源 LED 状态（1=常亮，2=闪烁） |
| SetFanQuietModeEnable | and 0xFB | 0x04 | bit2 静音 |
| SetOverBoostMode | and 0xEF | 0x10 | bit4 超频提升 |
| SetPowerStatus | and 0x7F | 0x80 | bit7 电源状态（插电标识） |

还有 SetUserHiModeToFantable（0x07A5）同族（本次未展开位值，按 RMW 对待）。
Linux 写此字节**必须 RMW**，掩码如表中所示。

## 4. 0x07A6 —— 杂项状态字节（RMW）

写调用点 21 个，三类语义共用一字节：
- **电池保护档**：SetProtectionHigh/Middle/Low（0x060001.. 族）按参数直写；抓包证实 RMW 掩码 0x30：
  长效 0x00 / 均衡 0x10 / 工作站 0x20（HANDOFF.txt §1 已确认）。
- **触控板 LED**：UserSetTouchPadLedStatus RMW `or 0x08 / and 0xF7`（bit3）。
- **麦克风静音 LED**：MicMuteControl.SetLED RMW `or 0x04 / and 0xFB`（bit2）。
- 其它：SetApExist（Intel/QC 系 MyFanManager 直写参数，不在本机路径）、SetOverBoostByDynamicTemp。

> **AP-Exist 不在 0x07A6！** 表刷新用的"主机在位"字节是 **0x0741**（见下）。

## 4.1 0x0741 —— 主机在位 AP-Exist 字节

MyEcCtrl.Set_APExistToEC(Boolean)（token 0x0600064d，native 0x7fff40a10d30）：`Read("", 0x0741)` 后
`Write(0x0741, 参数 0/1)` **直写整字节**（无位掩码）。RefreshDefaultFanTableAll（0x06001a11）在
表刷新前后以 0→1 环绕它，声明/交还"主机接管表区"。workbench/ec_map.json 中 ADDR_AP_OEM_BYTE 即此字节
（"AP" = Application Processor 主机端）。0x0741 同址在其它族有 Support/FanAlert 语义，均为只读/主机侧。

## 5. GPU 成品字节 0x0743-0x0746（CML/GPUFeatures 语义）

写调用点与值流全部是**把参数直写整字节**（地址 r8d，值 r9d=参数）：

| 地址 | CML/GPUFeatures 方法 | 值 | Intel/QC 系同名重载 |
|---|---|---|---|
| 0x0743 | SetGpuDynamicBoostEnable(Int32) / SetGpuConfigurableTgpFunCtrlEnable / SetGpuDynamicBoostFunCtrlEnable | 参数 0/1 | SetFan_L1_PWM（风扇 PWM！） |
| 0x0744 | SetGpuConfigurableTGPTarget | TGP 目标（如 50） | SetFan_L2_PWM |
| 0x0745 | SetGpuDynamicBoostTotalProcessingPowerTarget | 目标值（如 15） | SetFan_L3_PWM |
| 0x0746 | SetGpuDynamicBoostMaxinumTGP | 上限值 | SetFan_L4_PWM |
| 0x0747 | （无 CML 使用） | — | SetFan_L5_PWM |

注意 0x0744 本机当前 50 与 SMAPCTABLE ConfigurableTGP=50 一致：**成品档位值先经 SMAPC 表（驱动层）与 NVRAM，再落这些 EC 字节**。
SetGpuDynamicBoostEnable 反汇编为 Read(0x743) 后 Write(0x743, edi)——读取无实际用途，属防御性读。

## 6. 风扇曲线表 0x0F00-0x0F5F（RamFan1p5_CML）

### 6.1 96 字节线协议（CPU 48 + GPU 48；SetEcFanTable_Cpu/Gpu，token 0x06001a0a/0x06001a0b；SetEcFanTable 合并版 0x06001a09）

| 偏移 | 内容 | 编码 |
|---|---|---|
| 0x0F00 + i  (i=0..15) | CPU 上行温度 UpT[i] | °C 原值 |
| 0x0F10 + i | CPU 下行温度 DownT[i] | °C 原值（写前预填 0xFF 再覆盖） |
| 0x0F20 + i | CPU 占空比 Duty[i] | **百分比 ×2**（写侧 shl 1） |
| 0x0F30 + i | GPU 上行温度 | °C |
| 0x0F40 + i | GPU 下行温度 | °C |
| 0x0F50 + i | GPU 占空比 | 百分比 ×2 |

合计 96 字节（0x0F00-0x0F5F）。

读取侧（GetEcFanTable 0x06001a08）对称证实：0x0F00+i→UpT、0x0F10+i→DownT、0x0F20+i→Duty/2（sar 1）。
循环 i=0..15 共 16 点；应用内部数组下标从 1 起、EC 从 0 起（写侧 j+1 ↔ 读侧 i-1），对驱动无影响。
**108 个动态地址调用点里的大头就是这些 `lea base+rbx` 循环写**——之前"动态地址"的谜底。

### 6.2 表槽加载协议（Developer 侧复用）

RefreshDefaultFanTableAll（0x06001a11）→ RefreshDefaultFanTable(table, slot)（0x06001a13）：

```
MyEcCtrl.Set_APExistToEC(false)          ; 0x0741 ← 0（直写整字节，主机接管表区）
对每槽:
  Write(0x0F5F, slot)                    ; slot ∈ {1,2,3}（实测调用参数 2,3,1）
  Write(0x0F5D, 0xFD)                    ; 会话标记
  Write(0x0F5E, 0xC9)                    ; 会话标记
  IsReadyToRead()                        ; 读回 0x0F5D/0x0F5E 一次（FD/C9 即绪）
  GetEcFanTable()                        ; 读 0x0F00-0x0F5F 全部
MyEcCtrl.Set_APExistToEC(true)           ; 0x0741 ← 1，交还 EC
```

即 0x0F5F=加载命令（槽号），0x0F5D/0x0F5E=EC 忙/绪握手字节。**没有轮询循环**：RefreshDefaultFanTable
（144 指令、3 个传输调用）写完标记后直接 IsReadyToRead+GetEcFanTable 一去不回；EC 刷新很快，
忙时序仅动态可见（§10）。表槽 1/2/3 = 三套出厂曲线（应用侧字段 0x3E8/0x468/0x4E8 → 档位 2/3/1）。

### 6.3 应用曲线提交

用户编辑曲线 → SetFanTableSetting（0x06001a0c，字符串重载 0x06001a0d 分 CPU/GPU）：
1. SetEcFanTable_Cpu + SetEcFanTable_Gpu（96 字节直写，无需 0x0F5F 触发——EC 随 0x0751 档位字节直接生效）
2. SetFanTableActivated(name, bool)（0x06001a15）：**纯内存**——只把对象字段 [rdi+5E0h/660h/6E0h/760h/7E0h/860h]
   （6 个模式槽 × 0x80 步长）置 bool，无任何硬件写。

## 7. SMAPCTABLE —— 成品功率表（非 EC RAM，驱动 IOCTL 通道）

### 7.1 传输
- 驱动接口：AcpiCtrl.ReadSmartApcTableByKey / WriteSmartApcTableByKey → IOCTL **0x9C40A500**（9 字节表）。
- 唯一写封装：SmartApcTableCtrl.WriteSMAPCTable(String key, Byte value)（0x0600066f）：
  **先 GetSMAPCTable() 读整表 → 改单字节 → WriteSmartApcTableByDll 回写**（RMW，9 字节数组）。

### 7.2 表字节布局（WriteSMAPCTable 分支偏移 + WriteSMAPCTableRegistryAll 结构字节双证实）

| 表偏移 | 结构体字节 | 语义（本机注册表/值） | 字符串证据 |
|---|---|---|---|
| 0 | struct[0] | PL1 = 145 | SMAPCTABLE_STRUCT 成员 |
| 1 | struct[1] | PL2 = 145 | |
| 2 | struct[2] | PL4 = 174 | |
| 3 | —（键路径不写） | 未知（疑似 CPU 开关） | |
| 4 | struct[3] | TccOffset = 95 | 'TccOffset' |
| 5 | struct[4] | ConfigurableTGP = 50 | 'GPU_ConfigurableTGPSwitch/Target' |
| 6 | —（键路径不写） | 未知（疑似 GPU 开关） | |
| 7 | struct[5] | DynamicBoost = 15 | 'GPU_DynamicBoost...' |
| 8 | —（键路径不写） | 未知（DefaultTGP 候选） | 'DefaultTGP' |

注册表落盘：WriteSMAPCTableRegistryAll（0x06001994）把 struct[0..5],[7] 写 7 个注册表键
（键名静态字段 0x179CC3F1B68..0x179CC3F1B90 + 0x179CC41D5F0，运行时才能读到明文串）。

### 7.3 档位应用主流程（MyFanManager_RamFan1p5.LoadProfileAll 0x06001993）
1. GetGaming/Office/TurboPLDefaultValue（读 0x0730-0x0738）+ GetTccDefaultValue（0x07D8-0x07DA）
2. CheckIvalidSmartAPCTable → 无效则用 SMAPC 默认值重建
3. **NvramVariable.SetFwVars(name, byte)** —— UEFI NVRAM 固件变量持久化（Linux 侧 efivarfs 对应物）
4. WriteSMAPCTableRegistryAll ×N（注册表 + 驱动表 RMW）
5. ResetTruboOC(...)、LoadMainOptionFromJson / LoadProfileFromJson ×12、RefreshDefaultProfiles、LoadDefault
6. MainOption.set_OperatingMode → 触发 SetFanMode（0x0751）

## 8. 深度睡眠 —— 确认无 EC 接口

SetDeepSleepAsync（CustomizeCtrl+<SetDeepSleepAsync>d__40，0x06000ca5）与 SetDeepSleepTime
（MySettingManager+<SetDeepSleepTime>d__97，0x06001234，lambda 0x06001223）反汇编：
全程只有 `RegistrySoftwareKeyWrite`（写 DeepSleepStatus/DeepSleepTime 注册表）与
`MySettingManager.RunCmd(String)`（功率命令行，如 powercfg）。
**深度睡眠与 EC RAM 无关**——之前抓包看不到硬件写的疑问正式关闭。Linux 驱动不需要也不应该碰任何
"深度睡眠 EC 地址"。

## 9. 其余地址快照（方法名证据，未展开反汇编）

| 地址 | 方法证据 | 语义 |
|---|---|---|
| 0x0706 | MyEcCtrl.SetCustomModetoEC 值 0x41/0x40 | 自定义模式进入/退出 AP 控制字节 |
| 0x07AB | SetModeProfileIndex（Intel 系）+ Lightbar 亮度 + HIDKeyboard 效果 | 模式档位索引字节（本机无灯条，勿用灯条路径） |
| 0x07AC | EnableOrDisableSmartBalance（0x0600198b，基类含 CML）/ ClearSmartBalanceEnable | 智能均衡开关：**bit1**；开 = Read→or 0x02→Write，关 = Read→and 0xFD→Write；另写注册表持久化 |
| 0x07C5 | SetGpuWhisperModeSwitch / SkipFanSafetyAbnormalProtection / SetEcFanControlRespective / SetBatteryLogo(bit6 RMW) | 状态/控制字节：whisper、风扇独立控制、安全跳过、电池 logo |
| 0x07E8 | 基类 Disable/SetDefaultMode/SetFanMode 全部直写 0 | 模式清空字节（基类语义），CML 实际用 0x0751 |
| 0x0748-0x074B | LightBar RGB 控制（SetColorful/SetRedLevel/...） | 灯条区——本机 RGBLightbarSupport=0 勿碰 |
| 0x0741 | MyEcCtrl.Set_APExistToEC 直写 0/1 | **AP-Exist 主机在位字节**（表刷新握手，见 §4.1）；同址其它族作 Support/FanAlert |
| 0x075B/0x075C | EC 主风扇 L/R 占空比 | 只读温度/转速类 |
| 0x07D1/0x07D6/0x07E1/0x07E6/0x07EB | SetModeSwitchChange（异步 MoveNext 写序列） | 档位切换广播序列（值待展开） |
| 0x0831/0x086F/0x08xx | SetOperatingModeProfileIndex（CML）读 0x0831 | 档位索引读取（待展开） |

## 10. 已知空隙（留给提权后动态验证）

- 0x0F5F 槽号触发后 EC 具体行为（忙标志时序）只有动态可见；
- SMAPCTABLE 表偏移 3/6/8 的确切开关语义；
- 档位切换完整序列（SetModeSwitchChange 0x07D1..0x07EB 的值流）；
- 0x07A5 剩余位（bit3/5/6，SetUserHiModeToFantable 的具体位）；
- SetFanMode 选择器 0x404404E0 对各 OperatingMode 的返回字节（当前已知 0x00/0x10/0xA0/自定义 0x80）。

## 11. 工具

- `re-tools/GcuMethodDump/`：离线反汇编器（Iced 1.21），`dotnet run --project re-tools/GcuMethodDump -c Release -- --token 0x06001a13 --window`
- `workbench/Extract-GCUStrings.py`：元数据 #Strings/#US 提取器
- `workbench/Search-RuntimeCallers.py 'WriteSMAPCTable'`：全量图调用者搜索
- `workbench/Build-RuntimeIndex.py`：81MB 运行时图 → 精简索引
- 证据 dump：archive/dumps/dump-getec.txt、dump-cpu-table.txt、dump-commit.txt、dump-writesmapc.txt、dump-deepsleep-verbose.txt（全部证据文本归档在 archive/dumps/，本文件与 workbench/ec_map.json 中的 evidence 引用同目录）