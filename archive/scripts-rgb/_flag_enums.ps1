$ErrorActionPreference = 'Continue'
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$asm = [Reflection.Assembly]::LoadFrom($exe)
try { $types = $asm.GetTypes() } catch [System.Reflection.ReflectionTypeLoadException] {
  $types = $_.Exception.Types | Where-Object { $_ }
}
$want = $types | Where-Object { $_.FullName -match 'ECSpec\+|TriggerByte|SupportByte|MyFanCTL|MyEcCtrl$' }
foreach ($t in ($want | Sort-Object FullName)) {
  Write-Host ("==== {0} enum={1} ====" -f $t.FullName, $t.IsEnum)
  if ($t.IsEnum) {
    [enum]::GetValues($t) | ForEach-Object { Write-Host ("  {0} = {1}" -f $_, [int]$_) }
  } else {
    foreach ($f in $t.GetFields([Reflection.BindingFlags]'Public,NonPublic,Static')) {
      $val = $null
      try { if ($f.IsLiteral) { $val = $f.GetRawConstantValue() } else { $val = $f.GetValue($null) } } catch {}
      if ($val -ne $null) { Write-Host ("  {0} {1} = {2}" -f $f.FieldType.Name, $f.Name, $val) }
    }
    $ms = $t.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance,DeclaredOnly')
    Write-Host ("  methods: {0}" -f (($ms | ForEach-Object { $_.Name }) -join ', '))
  }
}
