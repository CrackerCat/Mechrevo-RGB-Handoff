# Non-admin partial capture for Mechrevo RGB handoff
$ErrorActionPreference = 'Continue'
$OutDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $OutDir) { $OutDir = (Get-Location).Path }
$Stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$CapDir = Join-Path $OutDir "capture-$Stamp-partial"
New-Item -ItemType Directory -Force -Path $CapDir | Out-Null
$Out = Join-Path $CapDir 'report.txt'

function W([string]$s) {
  $s | Tee-Object -FilePath $Out -Append
}
function Section([string]$title) {
  W ""
  W ("======== {0} ========" -f $title)
}

W ("=== {0}  {1} ===" -f $Stamp, $env:COMPUTERNAME)
W ("User={0}" -f $env:USERNAME)
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
W ("Admin={0} note=partial-nonadmin" -f $isAdmin)
try { W ("OS={0}" -f (Get-CimInstance Win32_OperatingSystem).Caption) } catch {}
W ("OutDir={0}" -f $CapDir)

Section "请在本文件开头手写当前控制中心状态（脚本抓不到 UI 选项名）"
W "风扇模式(办公/游戏/狂暴/自定义): (unknown-partial)"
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

Section "全部 Present PnP（筛 LED/Keyboard/HID/System）"
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object {
    $_.Class -match 'HID|Keyboard|USB|System|Firmware|SoftwareComponent' -or
    $_.FriendlyName -match 'LED|Light|RGB|Keyboard|HID|ACPI|INOU|ITE|048D|Gaming|Control'
  } |
  Select-Object Status, Class, FriendlyName, InstanceId |
  Sort-Object Class, FriendlyName |
  Format-Table -AutoSize | Out-String -Width 300 | ForEach-Object { W $_ }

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
  Where-Object { $_.Name -match 'GCU|ControlCenter|CCU|Systray|AiStone|GamingCenter|OSDTp|Mechrevo' } |
  Select-Object Name, Id, Path |
  Format-Table -AutoSize | Out-String | ForEach-Object { W $_ }

Section "服务"
Get-Service -ErrorAction SilentlyContinue |
  Where-Object { $_.Name -match 'GCU|AiStone|ControlCenter|UWACPI|ACPIDriver' -or $_.DisplayName -match 'Control Center|GCU|AiStone|Mechrevo' } |
  Select-Object Status, Name, DisplayName |
  Format-Table -AutoSize | Out-String | ForEach-Object { W $_ }

Section "root\wmi 类"
try {
  Get-CimClass -Namespace root\wmi -ErrorAction Stop |
    Select-Object -ExpandProperty CimClassName |
    Sort-Object |
    ForEach-Object { W $_ }
} catch { W ("err {0}" -f $_.Exception.Message) }

Section "AcpiTest_MULong"
try {
  Get-CimInstance -Namespace root\wmi -ClassName AcpiTest_MULong -ErrorAction Stop |
    Format-List * | Out-String | ForEach-Object { W $_ }
} catch { W ("err {0}" -f $_.Exception.Message) }

Section "AcpiODM_Demo / AcpiTest_EventULong / AcpiTest_Event"
foreach ($cls in @('AcpiODM_Demo','AcpiTest_EventULong','AcpiTest_Event','AcpiTest_MULong')) {
  W ("-- class {0}" -f $cls)
  try {
    Get-CimInstance -Namespace root\wmi -ClassName $cls -ErrorAction Stop |
      Format-List * | Out-String | ForEach-Object { W $_ }
  } catch { W ("  err {0}" -f $_.Exception.Message) }
}

Section "WMI 方法（GetUlong / SetUlong）"
foreach ($cls in @('AcpiTest_MULong','AcpiODM_Demo')) {
  try {
    $c = Get-CimClass -Namespace root\wmi -ClassName $cls -ErrorAction Stop
    if ($c) {
      W ("-- {0} methods" -f $cls)
      $c.CimClassMethods | ForEach-Object {
        W ("  {0}({1})" -f $_.Name, (($_.Parameters | ForEach-Object { $_.Name }) -join ','))
      }
    }
  } catch { W ("-- {0} err {1}" -f $cls, $_.Exception.Message) }
}

Section "尝试 WMI GetUlongEx / 读几个 EC 地址（失败也记录）"
$addrs = @(0x73C, 0x740, 0x751, 0x75B, 0x75C, 0x764, 0x765, 0x766, 0x767, 0x768, 0x769, 0x76A, 0x76B, 0x78C, 0x78E, 0x7E8, 0x783, 0x784, 0x785)
try {
  $inst = Get-CimInstance -Namespace root\wmi -ClassName AcpiTest_MULong -ErrorAction Stop | Select-Object -First 1
} catch { $inst = $null }
if ($inst) {
  foreach ($m in @('GetUlong','GetUlongEx','GetUlongEx6','GetUlongEx7','GetSetULong','GetSetUlong','WMIReadECRAM')) {
    $methodSeen = $false
    foreach ($a in $addrs) {
      try {
        $r = Invoke-CimMethod -InputObject $inst -MethodName $m -Arguments @{ Data = [uint32]$a } -ErrorAction Stop
        W ("{0}(0x{1:X}) -> {2}" -f $m, $a, ($r | ConvertTo-Json -Compress))
        $methodSeen = $true
      } catch {
        try {
          $r = Invoke-CimMethod -InputObject $inst -MethodName $m -Arguments @{ Ulong = [uint32]$a } -ErrorAction Stop
          W ("{0}(Ulong 0x{1:X}) -> {2}" -f $m, $a, ($r | ConvertTo-Json -Compress))
          $methodSeen = $true
        } catch {
          try {
            $r = Invoke-CimMethod -InputObject $inst -MethodName $m -Arguments @{ Address = [uint32]$a } -ErrorAction Stop
            W ("{0}(Address 0x{1:X}) -> {2}" -f $m, $a, ($r | ConvertTo-Json -Compress))
            $methodSeen = $true
          } catch {
            if (-not $methodSeen) {
              # only first fail notes method absence once after loop
            }
          }
        }
      }
    }
    if (-not $methodSeen) { W ("{0}: no successful invoke" -f $m) }
  }
} else { W "无 AcpiTest_MULong 实例" }

Section "注册表 GamingCenter2 / OEM（可读部分）"
$regRoots = @(
  'HKLM:\SOFTWARE\OEM',
  'HKLM:\SOFTWARE\WOW6432Node\OEM',
  'HKCU:\SOFTWARE\OEM'
)
foreach ($root in $regRoots) {
  W ("-- {0}" -f $root)
  if (-not (Test-Path $root)) { W "  (missing)"; continue }
  try {
    Get-ItemProperty $root -ErrorAction Stop | Format-List | Out-String | ForEach-Object { W $_ }
  } catch { W ("  err {0}" -f $_.Exception.Message) }
  Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
    W ("  [{0}]" -f $_.Name)
    try {
      Get-ItemProperty $_.PSPath | Format-List | Out-String | ForEach-Object { W $_ }
    } catch {}
  }
  $regOut = Join-Path $CapDir (($root -replace '[:\\]', '_') + '.reg.txt')
  try {
    $exportPath = $root -replace '^HKLM:\\','HKLM\' -replace '^HKCU:\\','HKCU\'
    & reg.exe export $exportPath $regOut /y 2>&1 | Out-Null
  } catch {}
}

Section "安装目录 JSON / 风扇表 / 配置"
$search = @(
  'C:\Program Files\OEM',
  'C:\Program Files (x86)\OEM',
  'C:\ProgramData\ControlCenter',
  'C:\ProgramData\OEM',
  'C:\Program Files\Control Center',
  'C:\Program Files (x86)\Control Center',
  'C:\Program Files\AISTONE',
  'C:\Program Files (x86)\AISTONE',
  'C:\Program Files\Mechrevo',
  'C:\Program Files (x86)\Mechrevo'
)
$copied = 0
foreach ($root in $search) {
  if (-not (Test-Path $root)) { W ("missing {0}" -f $root); continue }
  W ("root {0}" -f $root)
  Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue -Include *.json,*.xml,*.ini,*.log,*.dll,*.exe |
    Where-Object { $_.Length -lt 5MB } |
    ForEach-Object {
      W ("  {0}  {1} bytes" -f $_.FullName, $_.Length)
      if ($_.Extension -match '\.(json|xml|ini|log)$' -and $_.Length -lt 2MB) {
        $rel = $_.FullName.Substring($root.Length).TrimStart('\')
        $dest = Join-Path (Join-Path $CapDir 'files') $rel
        New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
        Copy-Item $_.FullName $dest -Force -ErrorAction SilentlyContinue
        $copied++
      }
    }
}
# Also search common install locations for GCU*
Section "定位 GCU / ControlCenter 可执行文件"
Get-ChildItem 'C:\Program Files','C:\Program Files (x86)','C:\ProgramData' -Recurse -ErrorAction SilentlyContinue -Include GCU*.exe,CCU*.exe,*ControlCenter*.exe,*GamingCenter*.exe,ACPIDriverDll.dll,UWACPIDriver.sys |
  Select-Object -First 80 FullName, Length, LastWriteTime |
  Format-Table -AutoSize | Out-String -Width 300 | ForEach-Object { W $_ }

W ("copied json/xml/ini/log files: {0}" -f $copied)

Section "电源方案 / 性能"
try { W (powercfg /getactivescheme | Out-String) } catch {}
try { W ((powercfg /q | Select-Object -First 80) -join "`n") } catch {}

Section "AMD CPU 频率（采样）"
Get-CimInstance Win32_Processor | Select-Object Name, CurrentClockSpeed, MaxClockSpeed, LoadPercentage | Format-List | Out-String | ForEach-Object { W $_ }

Section "NVIDIA"
$nvsmi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
if ($nvsmi) {
  W (nvidia-smi --query-gpu=name,power.draw,power.limit,clocks.gr,clocks.mem,temperature.gpu --format=csv | Out-String)
  W ((nvidia-smi -q | Select-String -Pattern 'Power|Clock|Performance|TGP|Temperature|Persistence') | Out-String)
} else { W "nvidia-smi 不在 PATH" }

Section "device manager style USB tree (Get-PnpDevice USB)"
Get-PnpDevice -PresentOnly -Class USB -ErrorAction SilentlyContinue |
  Select-Object Status, FriendlyName, InstanceId |
  Format-List | Out-String | ForEach-Object { W $_ }

Section "完成"
W ("目录: {0}" -f $CapDir)
W ("报告: {0}" -f $Out)
Write-Host ""
Write-Host "PARTIAL capture done: $CapDir" -ForegroundColor Green
