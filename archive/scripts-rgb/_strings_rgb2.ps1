$ErrorActionPreference = 'Continue'
$exe = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe -ErrorAction SilentlyContinue | Select-Object -First 1
Write-Host $exe.FullName
$bytes = [IO.File]::ReadAllBytes($exe.FullName)
$uni = [Text.Encoding]::Unicode.GetString($bytes)
$needles = @(
  'SetRGBLevel','SetRGBColor','StartRainbowMode','StopRainbowMode',
  'WriteECRAM','ADDR_RGBKB_LEVEL_R','ADDR_SET_RGB','TRIG',
  'save_effect','SingleZonePower','SetEffect','GetDefaultRGB'
)
foreach ($n in $needles) {
  Write-Host ("==== {0} ====" -f $n)
  $idx = 0
  $c = 0
  while (($idx = $uni.IndexOf($n, $idx, [StringComparison]::Ordinal)) -ge 0) {
    $start = [Math]::Max(0, $idx - 20)
    $len = [Math]::Min(160, $uni.Length - $start)
    $snip = ($uni.Substring($start, $len) -replace '[^\x20-\x7E]', '.')
    Write-Host $snip
    $c++
    if ($c -ge 8) { break }
    $idx += $n.Length
  }
  if ($c -eq 0) { Write-Host 'none' }
}
