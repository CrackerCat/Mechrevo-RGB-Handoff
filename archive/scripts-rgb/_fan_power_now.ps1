$ErrorActionPreference = 'Continue'
Write-Host '=== MainOption live ==='
$mo = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter MainOption.json -ErrorAction SilentlyContinue | Select-Object -First 1
if ($mo) { Get-Content $mo.FullName -Raw }

Write-Host '=== registry fan/power ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2' | Select-Object FanMode, ProjectID, IsAMDPlatform | Format-List
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\SMAPCTable' | Format-List

$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll | Select-Object -First 1 -ExpandProperty FullName
$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcFan {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src
Write-Host '=== EC fan/power ==='
foreach ($a in @(0x45B,0x464,0x465,0x46B,0x46C,0x743,0x744,0x745,0x746,0x751,0x75B,0x75C,0x7E8,0x783,0x784,0x785)) {
  $v = [AcpiEcFan]::ReadEC($a) -band 0xFF
  Write-Host ('0x{0:X3}=0x{1:X2} ({1})' -f $a, $v)
}
$nvsmi = Get-Command nvidia-smi -ErrorAction SilentlyContinue
if ($nvsmi) {
  Write-Host '=== nvidia-smi ==='
  nvidia-smi --query-gpu=name,power.draw,power.limit,power.default_limit,power.min_limit,power.max_limit,clocks.gr,temperature.gpu --format=csv
}
