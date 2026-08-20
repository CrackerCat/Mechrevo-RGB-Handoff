$ErrorActionPreference = 'Continue'
Write-Host '=== SingleZone ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone' | Format-List
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone\Default' | Format-List
Write-Host '=== RGBKeyboard ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard' | Select-Object PowerSwitch,DCLight,ACLight | Format-List
$log = 'C:\ProgramData\ControlCenter\2026-08-19.log'
Write-Host ('log mtime={0} len={1}' -f (Get-Item $log).LastWriteTime, (Get-Item $log).Length)
Write-Host '=== last 20 log lines ==='
Get-Content $log -Tail 20 -Encoding UTF8
