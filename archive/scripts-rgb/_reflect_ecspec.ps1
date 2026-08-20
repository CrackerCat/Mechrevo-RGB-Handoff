$ErrorActionPreference = 'Continue'
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$out = 'D:\Mechrevo-RGB-Handoff\_gcu_ecspec_fields.txt'
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("exe=$exe")
try {
  $asm = [Reflection.Assembly]::LoadFrom($exe)
} catch {
  $lines.Add("LoadFrom: $($_.Exception.Message)")
}
# LoadFrom may still set $asm with ReflectionTypeLoadException on GetTypes
try {
  $types = $asm.GetTypes()
} catch [System.Reflection.ReflectionTypeLoadException] {
  $types = $_.Exception.Types | Where-Object { $_ -ne $null }
  $lines.Add(("partial types={0} loaderEx={1}" -f $types.Count, $_.Exception.LoaderExceptions.Count))
  $_.Exception.LoaderExceptions | Select-Object -First 8 | ForEach-Object { $lines.Add("  lex $($_.Message)") }
} catch {
  $types = @()
  $lines.Add("GetTypes: $($_.Exception.Message)")
}
$lines.Add(("types={0}" -f $types.Count))
$types | Where-Object { $_.Name -match 'ECSpec|ECRam|Rgb|FanTable|SingleZone|GetSetULong' } |
  ForEach-Object { $lines.Add("TYPE $($_.FullName)") }

foreach ($t in $types) {
  if ($t.Name -notmatch 'ECSpec|ECRam|EC_') { continue }
  $lines.Add(("==== {0} ====" -f $t.FullName))
  foreach ($f in $t.GetFields([Reflection.BindingFlags]'Public,NonPublic,Static,Instance')) {
    $val = ''
    try { if ($f.IsStatic) { $val = $f.GetValue($null) } } catch { $val = $_.Exception.Message }
    $lines.Add(("  {0} {1} = {2}" -f $f.FieldType.Name, $f.Name, $val))
  }
}
$lines | Set-Content -LiteralPath $out -Encoding UTF8
Write-Host ("WROTE {0} lines={1}" -f $out, $lines.Count)
Get-Content $out -TotalCount 80
