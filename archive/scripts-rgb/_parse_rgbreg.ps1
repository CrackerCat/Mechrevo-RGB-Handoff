$ErrorActionPreference = 'Stop'
$root = Get-ChildItem 'C:\Users\ppkun\Driver\Package' -Directory | Where-Object { $_.Name -like '*控制中心*' -or $_.Name -like '*9.*' }
Write-Host 'dirs:'
Get-ChildItem 'C:\Users\ppkun\Driver\Package' -Directory | ForEach-Object { Write-Host $_.FullName }
$reg = Get-ChildItem 'C:\Users\ppkun\Driver\Package' -Recurse -Filter 'RGBKeyboard.reg' -ErrorAction SilentlyContinue | Select-Object -First 3
foreach ($r in $reg) { Write-Host ("HIT {0} {1}" -f $r.FullName, $r.Length) }
$f = $reg | Select-Object -First 1
if (-not $f) { throw 'RGBKeyboard.reg not found' }
$bytes = [IO.File]::ReadAllBytes($f.FullName)
Write-Host ('len={0} bom={1:X2},{2:X2}' -f $bytes.Length, $bytes[0], $bytes[1])
$enc = if ($bytes[0] -eq 0xFF -and $bytes[1] -eq 0xFE) { [Text.Encoding]::Unicode } else { [Text.Encoding]::UTF8 }
$text = $enc.GetString($bytes)
$out = 'D:\Mechrevo-RGB-Handoff\_rgbkeyboard_reg.txt'
[IO.File]::WriteAllText($out, $text)
Write-Host ('chars={0}' -f $text.Length)
[regex]::Matches($text, '(?m)^\[.+\]') | ForEach-Object { Write-Host $_.Value }
