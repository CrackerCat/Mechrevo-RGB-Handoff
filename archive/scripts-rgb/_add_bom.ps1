$path = Join-Path $PSScriptRoot 'Capture.ps1'
$bytes = [IO.File]::ReadAllBytes($path)
$hasBom = ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF)
if (-not $hasBom) {
  $bom = [byte[]](0xEF, 0xBB, 0xBF)
  $out = New-Object byte[] ($bytes.Length + 3)
  [Array]::Copy($bom, 0, $out, 0, 3)
  [Array]::Copy($bytes, 0, $out, 3, $bytes.Length)
  [IO.File]::WriteAllBytes($path, $out)
  Write-Host 'BOM added'
} else {
  Write-Host 'BOM already present'
}
$check = [IO.File]::ReadAllBytes($path)
Write-Host ('bom={0:X2},{1:X2},{2:X2} len={3}' -f $check[0], $check[1], $check[2], $check.Length)
$err = $null
[void][System.Management.Automation.Language.Parser]::ParseFile($path, [ref]$null, [ref]$err)
if ($err) {
  Write-Host 'PARSE FAIL'
  $err | ForEach-Object { Write-Host $_.ToString() }
  exit 1
}
Write-Host 'PARSE OK'
