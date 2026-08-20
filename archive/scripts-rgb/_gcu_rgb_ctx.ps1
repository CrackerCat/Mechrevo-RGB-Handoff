$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$b = [IO.File]::ReadAllBytes($exe)
$a = [Text.Encoding]::ASCII.GetString($b)
$needles = @(
  'SetRGBLevel','ADDR_RGBKB_LEVEL_R','StartRainbowMode','StopRainbowMode',
  'ADDR_SINGLEKBL_ENABLE','TRIG_RGBLEVEL','TRIG_KEYBOARD','WriteECRAM'
)
foreach ($n in $needles) {
  Write-Host ("==== {0} ====" -f $n)
  $idx = 0
  $c = 0
  while (($idx = $a.IndexOf($n, $idx, [StringComparison]::Ordinal)) -ge 0) {
    $start = [Math]::Max(0, $idx - 80)
    $len = [Math]::Min(220, $a.Length - $start)
    $snip = $a.Substring($start, $len) -replace '[^\x20-\x7E]', '.'
    Write-Host $snip
    $c++
    if ($c -ge 3) { break }
    $idx += $n.Length
  }
  if ($c -eq 0) { Write-Host 'none' }
}
