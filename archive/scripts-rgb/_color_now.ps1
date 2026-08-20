$ErrorActionPreference = 'Continue'
Write-Host '=== SingleZone now ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone' | Format-List
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone\Default' | Format-List
Write-Host '=== RGBKeyboard now ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard' | Select-Object PowerSwitch,DCLight,ACLight | Format-List
Write-Host '=== OEM binaries ==='
Get-ChildItem 'C:\Program Files\OEM','C:\Program Files (x86)\OEM' -Recurse -ErrorAction SilentlyContinue -Include *.dll,*.exe |
  Where-Object { $_.Name -match 'ACPI|RGB|Keyboard|GCU|Hid|EC' } |
  Select-Object FullName, Length, LastWriteTime |
  Format-Table -AutoSize
