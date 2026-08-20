$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$a = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($exe))
foreach ($n in @('AmdSPL','SetSPL','STAPM','RyzenAdj','ConfigurableTGP','HWOCSetCoreMem','RamFan1p5','WriteFanTable','0F00')) {
  Write-Host ("==== {0} ====" -f $n)
  $idx = $a.IndexOf($n)
  if ($idx -lt 0) { Write-Host 'none'; continue }
  $start = [Math]::Max(0, $idx - 60)
  Write-Host (($a.Substring($start, [Math]::Min(180, $a.Length-$start))) -replace '[^\x20-\x7E]', '.')
}
