#Requires -Version 5.1
$ErrorActionPreference = 'Continue'
$OutDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$Stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$CapDir = Join-Path $OutDir ("capture-{0}-pass2" -f $Stamp)
New-Item -ItemType Directory -Force -Path $CapDir | Out-Null
$Out = Join-Path $CapDir 'report.txt'
$enc = New-Object System.Text.UTF8Encoding $true
[System.IO.File]::WriteAllText($Out, '', $enc)

function W([string]$s) {
  Add-Content -LiteralPath $Out -Value $s -Encoding UTF8
  Write-Host $s
}
function Section([string]$title) {
  W ''
  W ('======== {0} ========' -f $title)
}

W ('=== {0}  {1} ===' -f $Stamp, $env:COMPUTERNAME)
W ('User={0}' -f $env:USERNAME)
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
W ('Admin={0}' -f $isAdmin)
W ('OutDir={0}' -f $CapDir)

Section 'USB VID PID unique'
$seen = @{}
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object { $_.InstanceId -match 'USB\\VID_' } |
  ForEach-Object {
    if ($_.InstanceId -match 'VID_([0-9A-F]{4})&PID_([0-9A-F]{4})') {
      $k = '{0}:{1}' -f $Matches[1], $Matches[2]
      if (-not $seen.ContainsKey($k)) {
        $seen[$k] = $true
        W ('{0}  class={1}  name={2}  id={3}' -f $k, $_.Class, $_.FriendlyName, $_.InstanceId)
      }
    }
  }

Section 'Focus devices 320F 048D 2B7E 3302 373B UNIW INOU'
Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
  Where-Object { $_.InstanceId -match '320F|048D|2B7E|3302|373B|UNIW|INOU0000|ITE' } |
  ForEach-Object {
    W ('--- {0} | {1} | {2}' -f $_.Class, $_.FriendlyName, $_.InstanceId)
    try {
      Get-PnpDeviceProperty -InstanceId $_.InstanceId -ErrorAction Stop |
        Where-Object { $_.KeyName -match 'DeviceDesc|Manufacturer|HardwareIds|CompatibleIds|LocationInfo|BusReported|Children|Parent|Driver|Service|Address|Container|Class' } |
        ForEach-Object {
          $val = $_.Data
          if ($val -is [array]) { $val = ($val -join ' | ') }
          W ('    {0} = {1}' -f $_.KeyName, $val)
        }
    } catch {
      W ('    prop-err {0}' -f $_.Exception.Message)
    }
  }

Section 'HID usage via Win32_PnPEntity + HIDClass details'
Get-CimInstance Win32_PnPEntity -ErrorAction SilentlyContinue |
  Where-Object { $_.PNPDeviceID -match 'HID\\VID_320F|USB\\VID_320F|HID\\VID_048D|UNIW0001|INOU0000' } |
  ForEach-Object {
    W ('PNP {0}' -f $_.PNPDeviceID)
    W ('  Name={0} Mfg={1} Service={2} Status={3}' -f $_.Name, $_.Manufacturer, $_.Service, $_.Status)
    if ($_.HardwareID) { W ('  HardwareID={0}' -f ($_.HardwareID -join ' | ')) }
    if ($_.CompatibleID) { W ('  CompatibleID={0}' -f ($_.CompatibleID -join ' | ')) }
  }

Section 'WMI class list'
try {
  Get-CimClass -Namespace root\wmi -ErrorAction Stop |
    Select-Object -ExpandProperty CimClassName |
    Sort-Object |
    ForEach-Object { W $_ }
} catch { W ('err {0}' -f $_.Exception.Message) }

Section 'WMI instances AcpiTest / AcpiODM'
foreach ($cls in @('AcpiTest_MULong','AcpiODM_Demo','AcpiTest_EventULong','AcpiTest_Event')) {
  W ('-- class {0}' -f $cls)
  try {
    $c = Get-CimClass -Namespace root\wmi -ClassName $cls -ErrorAction Stop
    $c.CimClassMethods | ForEach-Object {
      $ps = ($_.Parameters | ForEach-Object { '{0}:{1}' -f $_.Name, $_.CimType }) -join ', '
      W ('  method {0}({1})' -f $_.Name, $ps)
    }
    Get-CimInstance -Namespace root\wmi -ClassName $cls -ErrorAction Stop |
      Format-List * | Out-String | ForEach-Object { W $_.TrimEnd() }
  } catch { W ('  err {0}' -f $_.Exception.Message) }
}

Section 'WMI GetULong / GetSetULong reads'
$addrs = @(0x73C, 0x740, 0x751, 0x75B, 0x75C, 0x764, 0x765, 0x766, 0x767, 0x768, 0x769, 0x76A, 0x76B, 0x78C, 0x78E, 0x7E8, 0x783, 0x784, 0x785)
try {
  $inst = Get-CimInstance -Namespace root\wmi -ClassName AcpiTest_MULong -ErrorAction Stop | Select-Object -First 1
} catch { $inst = $null }
if ($inst) {
  W ('instance {0}' -f $inst.InstanceName)
  foreach ($m in @('GetULong','GetSetULong')) {
    foreach ($a in $addrs) {
      $hx = ('{0:X}' -f $a)
      try {
        $r = Invoke-CimMethod -InputObject $inst -MethodName $m -Arguments @{ Data = [uint32]$a } -ErrorAction Stop
        W ('{0}(addr={1}) -> {2}' -f $m, $hx, ($r | ConvertTo-Json -Compress))
      } catch {
        W ('{0}(addr={1}) FAIL {2}' -f $m, $hx, $_.Exception.Message)
      }
    }
  }
} else { W 'no AcpiTest_MULong instance' }

Section 'Locate Control Center / GCU / ACPIDriver'
$roots = @(
  'C:\Program Files\OEM',
  'C:\Program Files (x86)\OEM',
  'C:\ProgramData\ControlCenter',
  'C:\ProgramData\OEM',
  'C:\Program Files\WindowsApps'
)
foreach ($root in $roots) {
  if (-not (Test-Path $root)) { W ('missing {0}' -f $root); continue }
  W ('root {0}' -f $root)
}

$hits = Get-ChildItem 'C:\Program Files','C:\Program Files (x86)','C:\ProgramData' -Recurse -ErrorAction SilentlyContinue -Include `
  GCU*.exe,CCU*.exe,*ControlCenter*.exe,*GamingCenter*.exe,ACPIDriverDll.dll,UWACPIDriver.sys,HidSharp.dll,*RGB*.dll,*Keyboard*.dll |
  Select-Object -First 120
foreach ($h in $hits) {
  W ('HIT {0}  {1} bytes  {2}' -f $h.FullName, $h.Length, $h.LastWriteTime)
}

Section 'Copy small configs'
$copyRoots = @(
  'C:\Program Files\OEM',
  'C:\Program Files (x86)\OEM',
  'C:\ProgramData\ControlCenter',
  'C:\ProgramData\OEM'
)
$copied = 0
foreach ($root in $copyRoots) {
  if (-not (Test-Path $root)) { continue }
  Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue -Include *.json,*.xml,*.ini,*.log,*.config |
    Where-Object { $_.Length -lt 2MB } |
    ForEach-Object {
      $rel = $_.FullName.Substring($root.Length).TrimStart('\')
      $dest = Join-Path (Join-Path $CapDir 'files') $rel
      New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
      Copy-Item $_.FullName $dest -Force -ErrorAction SilentlyContinue
      W ('copy {0}' -f $_.FullName)
      $copied++
    }
}
W ('copied={0}' -f $copied)

Section 'WindowsApps CCU listing (names only)'
$ccu = Get-ChildItem 'C:\Program Files\WindowsApps' -Directory -ErrorAction SilentlyContinue | Where-Object { $_.Name -match 'CCU|ControlCenter|AiStone|OEM' }
foreach ($d in $ccu) {
  W ('APPDIR {0}' -f $d.FullName)
  Get-ChildItem $d.FullName -Recurse -ErrorAction SilentlyContinue -Include *.json,*.xml,*.ini,*.dll,*.exe |
    Select-Object -First 200 |
    ForEach-Object { W ('  {0}  {1}' -f $_.FullName, $_.Length) }
}

Section 'Registry OEM readable'
foreach ($root in @('HKLM:\SOFTWARE\OEM','HKLM:\SOFTWARE\WOW6432Node\OEM','HKCU:\SOFTWARE\OEM')) {
  W ('-- {0}' -f $root)
  if (-not (Test-Path $root)) { W '  missing'; continue }
  Get-ChildItem $root -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
    W ('  [{0}]' -f $_.Name)
    try {
      Get-ItemProperty $_.PSPath | Format-List | Out-String | ForEach-Object { W $_.TrimEnd() }
    } catch {}
  }
}

Section 'power and nvidia'
try { W (powercfg /getactivescheme | Out-String).Trim() } catch {}
$nvsmi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
if ($nvsmi) {
  W (nvidia-smi --query-gpu=name,power.draw,power.limit,clocks.gr,clocks.mem,temperature.gpu --format=csv | Out-String).Trim()
} else { W 'no nvidia-smi' }

Section 'done'
W ('dir={0}' -f $CapDir)
Write-Host ('PASS2 done {0}' -f $CapDir)
