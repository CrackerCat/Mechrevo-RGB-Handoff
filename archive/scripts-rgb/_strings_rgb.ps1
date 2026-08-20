$ErrorActionPreference = 'Continue'
$root = Get-ChildItem 'C:\Program Files\OEM' -Directory | Select-Object -First 1
Write-Host ("root={0}" -f $root.FullName)
$files = Get-ChildItem $root.FullName -Recurse -Include ACPIDriverDll.dll,GCUService.exe -ErrorAction SilentlyContinue
$needles = @(
  'SetColor','SetRGB','RGBKB','GetSetULong','SetULong','SingleZone',
  'ADDR_RGB','SetBrightness','WriteEC','ReadEC','0769','0x769','0x78C',
  'SetRGBLevel','Monochrome','UserDefine'
)
foreach ($f in $files) {
  Write-Host ("==== {0} {1} ====" -f $f.Name, $f.Length)
  $bytes = [IO.File]::ReadAllBytes($f.FullName)
  $ascii = [Text.Encoding]::ASCII.GetString($bytes)
  $uni = [Text.Encoding]::Unicode.GetString($bytes)
  foreach ($n in $needles) {
    $hits = @()
    foreach ($text in @($ascii, $uni)) {
      $idx = 0
      $c = 0
      while (($idx = $text.IndexOf($n, $idx, [StringComparison]::Ordinal)) -ge 0) {
        $start = [Math]::Max(0, $idx - 32)
        $len = [Math]::Min(100, $text.Length - $start)
        $snip = ($text.Substring($start, $len) -replace '[^\x20-\x7E]', '.')
        $hits += $snip
        $c++
        if ($c -ge 4) { break }
        $idx += $n.Length
      }
    }
    if ($hits.Count -eq 0) { Write-Host ("  {0}: none" -f $n) }
    else { $hits | Select-Object -First 5 | ForEach-Object { Write-Host ("  {0}: {1}" -f $n, $_) } }
  }
}
