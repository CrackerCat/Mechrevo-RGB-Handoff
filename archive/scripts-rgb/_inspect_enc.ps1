$path = Join-Path $PSScriptRoot 'Capture.ps1'
$b = [IO.File]::ReadAllBytes($path)
Write-Host ('len=' + $b.Length)
Write-Host ('bom=' + $b[0] + ',' + $b[1] + ',' + $b[2])
$t = [Text.Encoding]::UTF8.GetString($b)
$lines = $t -split "`n"
Write-Host ('lines=' + $lines.Count)
$start = [Math]::Max(0, $lines.Count - 12)
for ($i = $start; $i -lt $lines.Count; $i++) {
  $s = $lines[$i]
  Write-Host ('--- ' + ($i+1) + ' len=' + $s.Length)
  Write-Host $s
  Write-Host ([BitConverter]::ToString([Text.Encoding]::UTF8.GetBytes($s)))
}
