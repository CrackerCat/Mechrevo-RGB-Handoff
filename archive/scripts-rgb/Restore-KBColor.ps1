#Requires -RunAsAdministrator
# Restore SingleZone solid color after Capture.ps1 GetSetULong may have
# scrambled 0x767/769/76A/76B. Writes red (50,0,0) via ACPIDriverDll WriteEC.
$ErrorActionPreference = 'Stop'
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll -ErrorAction SilentlyContinue |
  Select-Object -First 1 -ExpandProperty FullName
if (-not $dll) { throw 'ACPIDriverDll.dll not found' }
Write-Host "dll=$dll"

$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcRestore {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "WriteEC")]
  public static extern int WriteEC(int addr, int value);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src

function Show([string]$tag) {
  $addrs = @(0x73C,0x740,0x766,0x767,0x769,0x76A,0x76B,0x78C)
  $parts = foreach ($a in $addrs) {
    $v = [AcpiEcRestore]::ReadEC($a)
    '0x{0:X3}=0x{1:X2}' -f $a, ($v -band 0xFF)
  }
  Write-Host ("{0}: {1}" -f $tag, ($parts -join '  '))
}

Show 'before'

# Match linux/mechrevo_ec.py rgb path: levels 0-50, then trigger.
# TRIG_KEYBOARD=0x20, TRIG_RGBLEVEL=0x01
[void][AcpiEcRestore]::WriteEC(0x769, 50)   # R
[void][AcpiEcRestore]::WriteEC(0x76A, 0)    # G
[void][AcpiEcRestore]::WriteEC(0x76B, 0)    # B
$cur = [AcpiEcRestore]::ReadEC(0x767) -band 0xFF
[void][AcpiEcRestore]::WriteEC(0x767, (($cur -band 0xFE) -bor 0x20))
[void][AcpiEcRestore]::WriteEC(0x767, (($cur -band 0xFE) -bor 0x21))
[void][AcpiEcRestore]::WriteEC(0x78C, 0x90) # 4th brightness + enable

Start-Sleep -Milliseconds 200
Show 'after'
Write-Host 'If keyboard is solid red, color path is back. Then use Control Center single-color mode again.'
Write-Host 'If still rainbow/wrong, tell me before/after lines. Do not rerun Capture.ps1.'
