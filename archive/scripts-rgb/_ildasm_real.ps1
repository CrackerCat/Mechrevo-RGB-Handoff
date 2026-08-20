$ErrorActionPreference = 'Continue'
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$asm = [Reflection.Assembly]::LoadFrom($exe)
try { $types = $asm.GetTypes() } catch [System.Reflection.ReflectionTypeLoadException] {
  $types = $_.Exception.Types | Where-Object { $_ }
}
$focus = $types | Where-Object {
  $_.FullName -match 'LM_EC_RGB|MyEcCtrl|ECSpec|GetSetULong|WMIEC|WriteEC|SingleZone|SetRGBLevel'
}
$out = New-Object System.Collections.Generic.List[string]
foreach ($t in ($focus | Sort-Object FullName)) {
  $ms = $t.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly')
  $real = 0
  foreach ($m in $ms) {
    $body = $m.GetMethodBody()
    if (-not $body) { continue }
    $il = $body.GetILAsByteArray()
    if (-not $il -or $il.Length -lt 12) { continue }
    # skip obfuscator stub: ldstr / newobj / throw (~11 bytes)
    if ($il.Length -le 16 -and $il[0] -eq 0x72) { continue }
    $real++
    $ps = ($m.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
    $out.Add(('{0}::{1}({2}) il={3}' -f $t.FullName, $m.Name, $ps, $il.Length))
  }
  if ($real -eq 0) { $out.Add(('{0} :: all stubs or empty' -f $t.FullName)) }
}
$path = 'D:\Mechrevo-RGB-Handoff\_il_real_methods.txt'
$out | Set-Content -LiteralPath $path -Encoding UTF8
Write-Host ("types={0} real-methods-listed={1}" -f $focus.Count, $out.Count)
Get-Content $path
