$ErrorActionPreference = 'Continue'
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
Write-Host "exe=$exe"
$bytes = [IO.File]::ReadAllBytes($exe)
$ascii = [Text.Encoding]::ASCII.GetString($bytes)
$uni = [Text.Encoding]::Unicode.GetString($bytes)

function Harvest([string]$text, [string]$rx) {
  $set = New-Object 'System.Collections.Generic.HashSet[string]'
  [regex]::Matches($text, $rx) | ForEach-Object { [void]$set.Add($_.Value) }
  return $set
}

$names = New-Object 'System.Collections.Generic.HashSet[string]'
foreach ($t in @($ascii, $uni)) {
  foreach ($m in [regex]::Matches($t, 'ADDR_[A-Za-z0-9_]{3,80}')) { [void]$names.Add($m.Value) }
  foreach ($m in [regex]::Matches($t, 'ECSpec\.[A-Za-z0-9_]{3,80}')) { [void]$names.Add($m.Value) }
}

$out = 'D:\Mechrevo-RGB-Handoff\_gcu_addrs.txt'
($names | Sort-Object) | Set-Content -LiteralPath $out -Encoding UTF8
Write-Host ("ADDR/ECSpec names={0} -> {1}" -f $names.Count, $out)

Write-Host '=== interesting types ==='
foreach ($n in @(
  'class ECSpec','ECSpec','SetRGBLevel','SetRGBColor','SetEcFanTable',
  'RamFan1p5','SingleZone','WriteECRAM','ReadECRAM','GetSetULong2'
)) {
  $i = $ascii.IndexOf($n)
  $j = $uni.IndexOf($n)
  Write-Host ("{0} ascii={1} uni={2}" -f $n, $i, $j)
}
