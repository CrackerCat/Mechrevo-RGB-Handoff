#Requires -RunAsAdministrator
<#
.SYNOPSIS
  蛟龙潮玩版：控制中心全量抓取（灯控 + 风扇 + 性能）

.用法
  管理员 PowerShell:
    cd X:\Mechrevo-RGB-Handoff
    powershell -ExecutionPolicy Bypass -File .\Capture.ps1

  建议抓 3 次（每次都会新文件，互不覆盖）:
    1) 控制中心切「办公/静音」+ 键盘灯关掉或最低  -> 跑脚本
    2) 切「性能/狂暴」+ 自定义风扇拉高            -> 再跑
    3) 键盘设纯红、亮度最高                        -> 再跑
#>

$ErrorActionPreference = 'Continue'
$OutDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $OutDir) { $OutDir = (Get-Location).Path }
$Stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$CapDir = Join-Path $OutDir "capture-$Stamp"
New-Item -ItemType Directory -Force -Path $CapDir | Out-Null
$Out = Join-Path $CapDir 'report.txt'

function W([string]$s) {
  $s | Tee-Object -FilePath $Out -Append
}

function Section([string]$title) {
  W ""
  W ("======== {0} ========" -f $title)
}

function Dump-RegTree([string]$Path) {
  W ("-- {0}" -f $Path)
  if (-not (Test-Path $Path)) { W "  (missing)"; return }
  try {
    Get-ItemProperty $Path -ErrorAction Stop | Format-List | Out-String | ForEach-Object { W $_ }
  } catch { W ("  err {0}" -f $_.Exception.Message) }
  Get-ChildItem $Path -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
    W ("  [{0}]" -f $_.Name)
    try {
      Get-ItemProperty $_.PSPath | Format-List | Out-String | ForEach-Object { W $_ }
    } catch {}
  }
}

W ("=== {0}  {1} ===" -f $Stamp, $env:COMPUTERNAME)
W ("User={0}" -f $env:USERNAME)
try { W ("OS={0}" -f (Get-CimInstance Win32_OperatingSystem).Caption) } catch {}
W ("OutDir={0}" -f $CapDir)

Section "请在本文件开头手写当前控制中心状态（脚本抓不到 UI 选项名）"
W "风扇模式(办公/游戏/狂暴/自定义): "
W "风扇是否手动/独立: "
W "性能模式: "
W "键盘灯效/颜色/亮度: "
W "是否插电: "

Section "DMI"
Get-CimInstance Win32_ComputerSystem | Select-Object Manufacturer, Model, SystemFamily, SystemSKUNumber | Format-List | Out-String | ForEach-Object { W $_ }
Get-CimInstance Win32_BaseBoard | Select-Object Manufacturer, Product, Version, SerialNumber | Format-List | Out-String | ForEach-Object { W $_ }
Get-CimInstance Win32_BIOS | Select-Object Manufacturer, SMBIOSBIOSVersion, ReleaseDate, SerialNumber | Format-List | Out-String | ForEach-Object { W $_ }
Get-CimInstance Win32_Processor | Select-Object Name, MaxClockSpeed, CurrentClockSpeed, NumberOfCores | Format-List | Out-String | ForEach-Object { W $_ }
Get-CimInstance Win32_VideoController | Select-Object Name, AdapterRAM, DriverVersion | Format-List | Out-String | ForEach-Object { W $_ }

Section "PnP HID / Keyboard / USB（灯控重点 VID_048D ITE）"
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object {
    $_.InstanceId -match 'HID\\VID_|USB\\VID_|048D|ITE|RGB|Light|Keyboard|INOU|ACPI' -or
    $_.FriendlyName -match 'HID|Keyboard|ITE|RGB|Light|LED|048D|ACPIDriver|Uniwill'
  } |
  Select-Object Status, Class, FriendlyName, InstanceId |
  Format-List | Out-String | ForEach-Object { W $_ }

Section "全部 USB VID:PID"
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object { $_.InstanceId -match 'USB\\VID_' } |
  ForEach-Object {
    if ($_.InstanceId -match 'VID_([0-9A-F]{4})&PID_([0-9A-F]{4})') {
      W ("{0}:{1}  {2}  {3}" -f $Matches[1], $Matches[2], $_.Class, $_.FriendlyName)
    }
  }

Section "HIDClass 全表"
Get-PnpDevice -PresentOnly -Class HIDClass -ErrorAction SilentlyContinue |
  Select-Object FriendlyName, InstanceId |
  Format-Table -AutoSize | Out-String -Width 240 | ForEach-Object { W $_ }

Section "ACPI / INOU / PNP0C14"
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object { $_.InstanceId -match 'ACPI\\INOU|PNP0C14|PNP0C09|ACPIDriver' } |
  Select-Object Status, Class, FriendlyName, InstanceId |
  Format-List | Out-String | ForEach-Object { W $_ }

Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object { $_.FriendlyName -match 'ACPIDriver|Uniwill|UWACPI' } |
  Format-List | Out-String | ForEach-Object { W $_ }

Section "进程 Control Center / GCU / ACPI"
Get-Process -ErrorAction SilentlyContinue |
  Where-Object { $_.Name -match 'GCU|ControlCenter|CCU|Systray|AiStone|GamingCenter|OSDTp' } |
  Select-Object Name, Id, Path |
  Format-Table -AutoSize | Out-String | ForEach-Object { W $_ }

Section "服务"
Get-Service -ErrorAction SilentlyContinue |
  Where-Object { $_.Name -match 'GCU|AiStone|ControlCenter|UWACPI|ACPIDriver' -or $_.DisplayName -match 'Control Center|GCU|AiStone' } |
  Select-Object Status, Name, DisplayName |
  Format-Table -AutoSize | Out-String | ForEach-Object { W $_ }

Section "root\wmi 类"
Get-CimClass -Namespace root\wmi -ErrorAction SilentlyContinue |
  Select-Object -ExpandProperty CimClassName |
  Sort-Object |
  ForEach-Object { W $_ }

Section "AcpiTest_MULong"
Get-CimInstance -Namespace root\wmi -ClassName AcpiTest_MULong -ErrorAction SilentlyContinue |
  Format-List * | Out-String | ForEach-Object { W $_ }

Section "AcpiODM_Demo / AcpiTest_EventULong / AcpiTest_Event"
foreach ($cls in @('AcpiODM_Demo','AcpiTest_EventULong','AcpiTest_Event','AcpiTest_MULong')) {
  W ("-- class {0}" -f $cls)
  Get-CimInstance -Namespace root\wmi -ClassName $cls -ErrorAction SilentlyContinue |
    Format-List * | Out-String | ForEach-Object { W $_ }
}

Section "WMI 方法（GetUlong / SetUlong）"
foreach ($cls in @('AcpiTest_MULong','AcpiODM_Demo')) {
  $c = Get-CimClass -Namespace root\wmi -ClassName $cls -ErrorAction SilentlyContinue
  if ($c) {
    W ("-- {0} methods" -f $cls)
    $c.CimClassMethods | ForEach-Object {
      W ("  {0}({1})" -f $_.Name, (($_.Parameters | ForEach-Object { $_.Name }) -join ','))
    }
  }
}

Section "WMI GetULong only (never GetSetULong/SetULong)"
$addrs = @(0x73C, 0x740, 0x751, 0x75B, 0x75C, 0x764, 0x765, 0x766, 0x767, 0x768, 0x769, 0x76A, 0x76B, 0x78C, 0x78E, 0x7E8, 0x783, 0x784, 0x785)
$inst = Get-CimInstance -Namespace root\wmi -ClassName AcpiTest_MULong -ErrorAction SilentlyContinue | Select-Object -First 1
if ($inst) {
  foreach ($a in $addrs) {
    $hx = ('{0:X}' -f $a)
    try {
      $r = Invoke-CimMethod -InputObject $inst -MethodName GetULong -Arguments @{ Data = [uint32]$a } -ErrorAction Stop
      W ('GetULong(addr={0}) -> {1}' -f $hx, ($r | ConvertTo-Json -Compress))
    } catch {
      W ('GetULong(addr={0}) FAIL {1}' -f $hx, $_.Exception.Message)
    }
  }
} else { W "no AcpiTest_MULong instance" }

Section "注册表 GamingCenter2 / OEM（风扇、性能、灯）"
$regRoots = @(
  'HKLM:\SOFTWARE\OEM',
  'HKLM:\SOFTWARE\WOW6432Node\OEM',
  'HKCU:\SOFTWARE\OEM'
)
foreach ($root in $regRoots) {
  if (Test-Path $root) {
    Dump-RegTree $root
    $regOut = Join-Path $CapDir (($root -replace '[:\\]', '_') + '.reg.txt')
    try { & reg.exe export ($root -replace '^HKLM:\\','HKLM\' -replace '^HKCU:\\','HKCU\') $regOut /y | Out-Null } catch {}
  }
}

Section "安装目录 JSON / 风扇表 / 配置"
$search = @(
  'C:\Program Files\OEM',
  'C:\Program Files (x86)\OEM',
  'C:\ProgramData\ControlCenter',
  'C:\ProgramData\OEM'
)
$copied = 0
foreach ($root in $search) {
  if (-not (Test-Path $root)) { continue }
  W ("root {0}" -f $root)
  Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue -Include *.json,*.xml,*.ini,*.log |
    Where-Object { $_.Length -lt 2MB } |
    ForEach-Object {
      W ("  {0}  {1} bytes" -f $_.FullName, $_.Length)
      $rel = $_.FullName.Substring($root.Length).TrimStart('\')
      $dest = Join-Path (Join-Path $CapDir 'files') $rel
      New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
      Copy-Item $_.FullName $dest -Force -ErrorAction SilentlyContinue
      $copied++
    }
}
W ("copied json/xml/ini/log files: {0}" -f $copied)

Section "电源方案 / 性能"
try { W (powercfg /getactivescheme | Out-String) } catch {}
try { W (powercfg /q | Select-Object -First 80 | Out-String) } catch {}
try {
  Get-CimInstance Win32_PowerPlan -Namespace root\cimv2\power -ErrorAction SilentlyContinue |
    Select-Object ElementName, IsActive | Format-Table | Out-String | ForEach-Object { W $_ }
} catch {}

Section "AMD CPU 频率（采样）"
Get-CimInstance Win32_Processor | Select-Object Name, CurrentClockSpeed, MaxClockSpeed, LoadPercentage | Format-List | Out-String | ForEach-Object { W $_ }

Section "NVIDIA"
$nvsmi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
if ($nvsmi) {
  W (nvidia-smi --query-gpu=name,power.draw,power.limit,clocks.gr,clocks.mem,temperature.gpu --format=csv | Out-String)
  W (nvidia-smi -q | Select-String -Pattern 'Power|Clock|Performance|TGP|Temperature|Persistence' | Out-String)
} else { W "nvidia-smi 不在 PATH" }

Section "LibreHardwareMonitor / 传感器（若服务在）"
Get-CimInstance -Namespace root\LibreHardwareMonitor -ClassName Sensor -ErrorAction SilentlyContinue |
  Where-Object { $_.SensorType -match 'Fan|Temperature|Power' } |
  Select-Object Name, SensorType, Value, Identifier |
  Format-Table -AutoSize | Out-String | ForEach-Object { W $_ }

Section "完成"
W ("目录: {0}" -f $CapDir)
W ("报告: {0}" -f $Out)
Write-Host ""
Write-Host ("CAPTURE DONE: {0}" -f $CapDir) -ForegroundColor Green
Write-Host "Run 3 times: office / performance / keyboard-red. Each run makes a new capture-* folder." -ForegroundColor Yellow
