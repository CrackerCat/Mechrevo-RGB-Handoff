$ErrorActionPreference = 'Continue'
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$asm = [Reflection.Assembly]::LoadFrom($exe)
try { $types = $asm.GetTypes() } catch [System.Reflection.ReflectionTypeLoadException] {
  $types = $_.Exception.Types | Where-Object { $_ }
}
$out = New-Object System.Collections.Generic.List[string]
$want = @(
  'LightingModel.RGBKB_Type','LightingModel.RGBKB_Mode','LightingModel.RGBKB_Effect',
  'LightingModel.RGBKB_Direction','LightingModel.RGBKB_PowerMode','LightingModel.RGBKB_Solution',
  'LightingModel.EC_SPEC','Define.ECSpec+RGBLightBarCtrlByteFlag',
  'MyControlCenter.MyRgbKeyboard.SingleZone'
)
foreach ($name in $want) {
  $t = $types | Where-Object { $_.FullName -eq $name } | Select-Object -First 1
  $out.Add("==== $name ====")
  if (-not $t) { $out.Add('missing'); continue }
  if ($t.IsEnum) {
    [enum]::GetValues($t) | ForEach-Object { $out.Add(("  {0} = {1}" -f $_.ToString(), [int]$_)) }
  } else {
    foreach ($f in $t.GetFields([Reflection.BindingFlags]'Public,NonPublic,Static,Instance')) {
      $val = ''
      try { if ($f.IsStatic -and -not $f.IsLiteral) { $val = $f.GetValue($null) } elseif ($f.IsLiteral) { $val = $f.GetRawConstantValue() } } catch {}
      $out.Add(("  {0} {1} = {2}" -f $f.FieldType.Name, $f.Name, $val))
    }
    foreach ($m in $t.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly')) {
      if ($m.Name -match '^(get_|set_|add_|remove_)') { continue }
      $ps = ($m.GetParameters() | ForEach-Object { $_.ParameterType.Name + ' ' + $_.Name }) -join ', '
      $out.Add(("  method {0} {1}({2})" -f $m.ReturnType.Name, $m.Name, $ps))
    }
  }
}
$path = 'D:\Mechrevo-RGB-Handoff\_gcu_rgb_enums.txt'
$out | Set-Content -LiteralPath $path -Encoding UTF8
Write-Host ("WROTE {0} lines={1}" -f $path, $out.Count)
Get-Content $path
