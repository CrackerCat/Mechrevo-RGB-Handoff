$ErrorActionPreference = 'Continue'
Write-Host '=== RGBKeyboard now ==='
$k = 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard'
Get-ItemProperty $k | Select-Object PowerSwitch, DCLight, ACLight | Format-List
Write-Host '=== SingleZone now ==='
Get-ItemProperty (Join-Path $k 'SingleZone') | Format-List
Get-ItemProperty (Join-Path $k 'SingleZone\Default') | Format-List

Write-Host '=== find logs ==='
$roots = @(
  'C:\Program Files\OEM',
  'C:\ProgramData\OEM',
  'C:\ProgramData\ControlCenter'
)
foreach ($r in $roots) {
  if (Test-Path $r) {
    Write-Host ("root {0}" -f $r)
    Get-ChildItem $r -Recurse -Filter '*.log' -ErrorAction SilentlyContinue |
      Sort-Object LastWriteTime -Descending |
      Select-Object -First 15 FullName, Length, LastWriteTime |
      Format-Table -AutoSize
  }
}
