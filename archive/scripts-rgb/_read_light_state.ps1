$ErrorActionPreference = 'Continue'
$k = 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard'
Write-Host '=== RGBKeyboard ==='
if (Test-Path $k) {
  Get-ItemProperty $k | Select-Object PowerSwitch, DCLight, ACLight, LightbarPowerSwitch | Format-List
} else { Write-Host 'missing RGBKeyboard' }

$sz = Join-Path $k 'SingleZone\Default'
Write-Host '=== SingleZone Default ==='
if (Test-Path $sz) { Get-ItemProperty $sz | Format-List } else { Write-Host 'missing SingleZone\Default' }

Write-Host '=== battery ==='
try {
  Get-CimInstance Win32_Battery | Select-Object BatteryStatus, EstimatedChargeRemaining | Format-List
} catch { Write-Host $_.Exception.Message }
try {
  Get-CimInstance -Namespace root\wmi -ClassName BatteryStatus -ErrorAction SilentlyContinue |
    Select-Object InstanceName, Charging, Discharging, PowerOnline, RemainingCapacity | Format-List
} catch {}

Write-Host '=== CC processes ==='
Get-Process CCUWinUI, GCUService, GCUBridge, SystrayComponent -ErrorAction SilentlyContinue |
  Select-Object Name, Id | Format-Table -AutoSize
