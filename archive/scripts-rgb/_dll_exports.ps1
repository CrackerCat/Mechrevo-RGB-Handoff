$ErrorActionPreference = 'Continue'
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll -ErrorAction SilentlyContinue | Select-Object -First 1
Write-Host ("dll={0}" -f $dll.FullName)
$dumpbin = Get-Command dumpbin.exe -ErrorAction SilentlyContinue
if ($dumpbin) {
  & dumpbin.exe /EXPORTS $dll.FullName
} else {
  $bytes = [IO.File]::ReadAllBytes($dll.FullName)
  $ascii = [Text.Encoding]::ASCII.GetString($bytes)
  foreach ($n in @('ReadEC','WriteEC','ReadIO','WriteIO','WMIReadECRAM','WMIWriteECRAM','GetSetULong','GetULong')) {
    $i = $ascii.IndexOf($n)
    Write-Host ("{0} ascii-idx={1}" -f $n, $i)
  }
}

Write-Host '=== WMI methods all ACPI-ish ==='
Get-CimClass -Namespace root\wmi -ErrorAction SilentlyContinue |
  Where-Object { $_.CimClassName -match 'Acpi|WMI|EC|ODM|MULong' } |
  ForEach-Object {
    $ms = $_.CimClassMethods | ForEach-Object { $_.Name }
    if ($ms) { Write-Host ("{0}: {1}" -f $_.CimClassName, ($ms -join ', ')) }
  }
