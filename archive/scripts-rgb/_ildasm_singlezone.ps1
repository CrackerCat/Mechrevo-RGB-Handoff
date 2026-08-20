$ErrorActionPreference = 'Continue'
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
$asm = [Reflection.Assembly]::LoadFrom($exe)
try { $types = $asm.GetTypes() } catch [System.Reflection.ReflectionTypeLoadException] {
  $types = $_.Exception.Types | Where-Object { $_ }
}
$t = $types | Where-Object { $_.FullName -eq 'MyControlCenter.MyRgbKeyboard.SingleZone' } | Select-Object -First 1
$mod = $t.Module
$names = @(
  'SetRGBLevel','SetRGBColor','SetBrightness_EC','StartRainbowMode','StopRainbowMode',
  'StartBreathingMode','StopBreathingMode','WriteECRAM','ReadECRAM','SetColorMode',
  'Translate_EC_EffectIndex','RGBValueToLevel','RunEffct','SetPowerDisable_EC'
)
$op = [System.Reflection.Emit.OpCodes]
$opmap = @{}
foreach ($f in [System.Reflection.Emit.OpCodes].GetFields()) {
  $v = $f.GetValue($null)
  $opmap[[int16]$v.Value] = $v.Name
}

function Decode-IL($method) {
  $body = $method.GetMethodBody()
  if (-not $body) { return @('  (no body)') }
  $il = $body.GetILAsByteArray()
  $lines = New-Object System.Collections.Generic.List[string]
  $i = 0
  while ($i -lt $il.Length) {
    $off = $i
    $b = $il[$i]; $i++
    $code = $b
    if ($b -eq 0xFE) { $code = (0xFE00 -bor $il[$i]); $i++ }
    $oname = $opmap[[int16]$code]
    if (-not $oname) { $oname = ('unk_{0:X4}' -f $code) }
    $arg = ''
    switch ($oname) {
      { $_ -in 'ldstr' } {
        $tok = [BitConverter]::ToInt32($il, $i); $i += 4
        try { $arg = '"' + $mod.ResolveString($tok) + '"' } catch { $arg = ('strtok 0x{0:X8}' -f $tok) }
      }
      { $_ -in 'call','callvirt','newobj','ldftn','ldvirtftn' } {
        $tok = [BitConverter]::ToInt32($il, $i); $i += 4
        try { $mb = $mod.ResolveMethod($tok); $arg = $mb.DeclaringType.Name + '::' + $mb.Name } catch { $arg = ('mtok 0x{0:X8}' -f $tok) }
      }
      { $_ -in 'ldfld','stfld','ldsfld','stsfld','ldflda','ldsflda' } {
        $tok = [BitConverter]::ToInt32($il, $i); $i += 4
        try { $fb = $mod.ResolveField($tok); $arg = $fb.DeclaringType.Name + '::' + $fb.Name } catch { $arg = ('ftok 0x{0:X8}' -f $tok) }
      }
      { $_ -in 'box','unbox','unbox.any','castclass','isinst','newarr','ldelema','initobj','constrained.' } {
        $tok = [BitConverter]::ToInt32($il, $i); $i += 4
        try { $arg = $mod.ResolveType($tok).Name } catch { $arg = ('ttok 0x{0:X8}' -f $tok) }
      }
      { $_ -in 'ldc.i4','ldc.r4' } { $arg = [BitConverter]::ToInt32($il, $i); $i += 4 }
      'ldc.i4.s' { $arg = [sbyte]$il[$i]; $i++ }
      'ldc.i8' { $arg = [BitConverter]::ToInt64($il, $i); $i += 8 }
      { $_ -in 'br','br.s','beq','beq.s','bne.un','bne.un.s','blt','blt.s','bgt','bgt.s','ble','ble.s','bge','bge.s','brfalse','brfalse.s','brtrue','brtrue.s','leave','leave.s' } {
        if ($oname.EndsWith('.s')) { $arg = ('-> {0:X4}' -f ($i + 1 + [sbyte]$il[$i])); $i++ }
        else { $arg = ('-> {0:X4}' -f ($i + 4 + [BitConverter]::ToInt32($il, $i))); $i += 4 }
      }
      { $_ -in 'ldarg.s','starg.s','ldloc.s','stloc.s','ldloca.s' } { $arg = $il[$i]; $i++ }
      'switch' {
        $n = [BitConverter]::ToInt32($il, $i); $i += 4
        $i += 4 * $n
        $arg = ('n={0}' -f $n)
      }
      default { }
    }
    $lines.Add(('  {0:X4} {1} {2}' -f $off, $oname, $arg))
  }
  return $lines
}

$dest = 'D:\Mechrevo-RGB-Handoff\_il_singlezone.txt'
$all = New-Object System.Collections.Generic.List[string]
foreach ($n in $names) {
  $ms = $t.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly') | Where-Object { $_.Name -eq $n }
  foreach ($m in $ms) {
    $ps = ($m.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ','
    $all.Add('')
    $all.Add(('==== {0}({1}) ====' -f $m.Name, $ps))
    Decode-IL $m | ForEach-Object { $all.Add($_) }
  }
}
$all | Set-Content -LiteralPath $dest -Encoding UTF8
Write-Host ("WROTE {0} lines={1}" -f $dest, $all.Count)
