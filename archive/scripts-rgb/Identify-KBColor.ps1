#Requires -RunAsAdministrator
# Identify which of 0x769/76A/76B is R, G, B. Watch the keyboard.
# Each channel holds 5 seconds. Tell me the three colors.
$ErrorActionPreference = 'Stop'
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll |
  Select-Object -First 1 -ExpandProperty FullName
if (-not $dll) { throw 'ACPIDriverDll.dll not found' }
$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcId {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "WriteEC")]
  public static extern int WriteEC(int addr, int value);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src

function Trigger {
  $cur = [AcpiEcId]::ReadEC(0x767) -band 0xFF
  [void][AcpiEcId]::WriteEC(0x767, (($cur -band 0xFE) -bor 0x20))
  [void][AcpiEcId]::WriteEC(0x767, (($cur -band 0xFE) -bor 0x21))
  [void][AcpiEcId]::WriteEC(0x78C, 0x90)
}

function SetLevels([int]$r, [int]$g, [int]$b) {
  [void][AcpiEcId]::WriteEC(0x769, $r)
  [void][AcpiEcId]::WriteEC(0x76A, $g)
  [void][AcpiEcId]::WriteEC(0x76B, $b)
  Trigger
  $rr = [AcpiEcId]::ReadEC(0x769) -band 0xFF
  $gg = [AcpiEcId]::ReadEC(0x76A) -band 0xFF
  $bb = [AcpiEcId]::ReadEC(0x76B) -band 0xFF
  $en = [AcpiEcId]::ReadEC(0x78C) -band 0xFF
  Write-Host ('now 769={0} 76A={1} 76B={2} 78C=0x{3:X2}' -f $rr, $gg, $bb, $en)
}

Write-Host 'Step1 5s: 0x769=50 others 0. What color?'
SetLevels 50 0 0
Start-Sleep -Seconds 5

Write-Host 'Step2 5s: 0x76A=50 others 0. What color?'
SetLevels 0 50 0
Start-Sleep -Seconds 5

Write-Host 'Step3 5s: 0x76B=50 others 0. What color?'
SetLevels 0 0 50
Start-Sleep -Seconds 5

Write-Host 'Done. Reply with Step1/2/3 colors (red/green/blue/yellow/other).'
