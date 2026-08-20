$ErrorActionPreference = 'Continue'
$dll = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll | Select-Object -First 1).FullName
Write-Host "dll=$dll"

$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEc1 {
  [DllImport(@"$dll", CallingConvention = CallingConvention.StdCall, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
  [DllImport(@"$dll", CallingConvention = CallingConvention.StdCall, EntryPoint = "WriteEC")]
  public static extern int WriteEC(int addr, int value);
}
"@
# escape backslashes for C#
$src = $src.Replace('\', '\\')
try {
  Add-Type -TypeDefinition $src -ErrorAction Stop
  foreach ($a in @(0x73C, 0x740, 0x765, 0x766, 0x767, 0x769, 0x76A, 0x76B, 0x78C, 0x78E)) {
    try {
      $v = [AcpiEc1]::ReadEC($a)
      Write-Host ("ReadEC(0x{0:X}) = {1} (0x{1:X})" -f $a, $v)
    } catch {
      Write-Host ("ReadEC(0x{0:X}) EX {1}" -f $a, $_.Exception.Message)
    }
  }
} catch {
  Write-Host ("Add-Type fail: {0}" -f $_.Exception.Message)
}
