$ErrorActionPreference = 'Continue'
Write-Host '=== registry ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard' |
  Select-Object PowerSwitch, DCLight, ACLight | Format-List
$sz = Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone'
Write-Host ('26_LastEffect={0}' -f $sz.'26_LastEffect')
Write-Host '=== log tail ==='
$log = 'C:\ProgramData\ControlCenter\2026-08-19.log'
Write-Host ('mtime={0}' -f (Get-Item $log).LastWriteTime)
Get-Content $log -Tail 12
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll | Select-Object -First 1 -ExpandProperty FullName
$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcStuck {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src
Write-Host '=== EC ==='
foreach ($a in @(0x767,0x769,0x76A,0x76B,0x76C,0x76D,0x76E,0x78C)) {
  $v = [AcpiEcStuck]::ReadEC($a) -band 0xFF
  Write-Host ('0x{0:X3}=0x{1:X2}' -f $a, $v)
}
