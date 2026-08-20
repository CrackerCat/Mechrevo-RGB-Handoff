$ErrorActionPreference = 'Continue'
Write-Host '=== boot ==='
try { (Get-CimInstance Win32_OperatingSystem).LastBootUpTime } catch {}
Write-Host '=== RGBKeyboard ==='
Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard' |
  Select-Object PowerSwitch, DCLight, ACLight | Format-List
$sz = Get-ItemProperty 'HKLM:\SOFTWARE\OEM\GamingCenter2\RGBKeyboard\SingleZone'
Write-Host ('26_LastEffect={0}' -f $sz.'26_LastEffect')
Write-Host '=== log today ==='
$log = Get-ChildItem 'C:\ProgramData\ControlCenter\2026-08-19.log','C:\ProgramData\ControlCenter\2026-08-20.log' -ErrorAction SilentlyContinue |
  Sort-Object LastWriteTime -Descending | Select-Object -First 1
if ($log) {
  Write-Host ("{0} mtime={1} len={2}" -f $log.FullName, $log.LastWriteTime, $log.Length)
  Get-Content $log.FullName -Tail 25
}
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll | Select-Object -First 1 -ExpandProperty FullName
$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcBoot {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src
Write-Host '=== EC light/fan ==='
foreach ($a in @(0x751,0x75B,0x75C,0x767,0x769,0x76A,0x76B,0x76C,0x76D,0x76E,0x78C,0x78E,0x7E8)) {
  $v = [AcpiEcBoot]::ReadEC($a) -band 0xFF
  Write-Host ('0x{0:X3}=0x{1:X2} ({1})' -f $a, $v)
}
Write-Host '=== CC procs ==='
Get-Process CCUWinUI, GCUService, GCUBridge, SystrayComponent -ErrorAction SilentlyContinue |
  Select-Object Name, Id | Format-Table -AutoSize
