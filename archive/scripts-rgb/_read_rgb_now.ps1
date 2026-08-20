$ErrorActionPreference = 'Continue'
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll |
  Select-Object -First 1 -ExpandProperty FullName
Write-Host "dll=$dll"
$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcPeek {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src
foreach ($a in @(0x73C,0x740,0x765,0x766,0x767,0x768,0x769,0x76A,0x76B,0x76C,0x76D,0x76E,0x78C,0x78E)) {
  $v = [AcpiEcPeek]::ReadEC($a)
  Write-Host ('0x{0:X3} = {1} (0x{1:X2})' -f $a, ($v -band 0xFF))
}
Write-Host ('admin={0}' -f ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator))
$log = 'C:\ProgramData\ControlCenter\2026-08-19.log'
if (Test-Path $log) {
  Write-Host ('log mtime={0}' -f (Get-Item $log).LastWriteTime)
  Get-Content $log -Tail 8
}
