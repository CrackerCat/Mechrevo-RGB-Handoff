$ErrorActionPreference = 'Continue'
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard' |
  Select-Object PowerSwitch, DCLight, ACLight | Format-List
$sz = Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone'
Write-Host ('26_LastEffect={0}' -f $sz.'26_LastEffect')
$def = Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone\Default' -ErrorAction SilentlyContinue
if ($def) { Write-Host ('26_DefaultRgbLevel={0}' -f $def.'26_DefaultRgbLevel') }
