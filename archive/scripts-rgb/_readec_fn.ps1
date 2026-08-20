$ErrorActionPreference = 'Continue'
$dll = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll | Select-Object -First 1).FullName
$bytes = [IO.File]::ReadAllBytes($dll)
# find ASCII 'ReadEC\0' then look nearby; better parse export RVA
function Get-ExportRva([byte[]]$b, [string]$name) {
  $pe = [BitConverter]::ToInt32($b, 0x3C)
  $magic = [BitConverter]::ToUInt16($b, $pe + 24)
  $pe32plus = $magic -eq 0x20B
  $dd = if ($pe32plus) { $pe + 24 + 112 } else { $pe + 24 + 96 }
  $exportRva = [BitConverter]::ToUInt32($b, $dd)
  $optSize = [BitConverter]::ToUInt16($b, $pe + 20)
  $nsec = [BitConverter]::ToUInt16($b, $pe + 6)
  $secOff = $pe + 24 + $optSize
  $secs = @()
  for ($i=0; $i -lt $nsec; $i++) {
    $off = $secOff + $i*40
    $secs += [pscustomobject]@{
      va = [BitConverter]::ToUInt32($b, $off+12)
      vsize = [BitConverter]::ToUInt32($b, $off+8)
      raw = [BitConverter]::ToUInt32($b, $off+20)
    }
  }
  function RvaToOff([uint32]$rva) {
    foreach ($s in $script:secs) {
      if ($rva -ge $s.va -and $rva -lt ($s.va + [Math]::Max($s.vsize,1))) { return [int]($s.raw + ($rva - $s.va)) }
    }
    return -1
  }
  $script:secs = $secs
  $eoff = RvaToOff $exportRva
  $nnames = [BitConverter]::ToUInt32($b, $eoff+24)
  $addrRva = [BitConverter]::ToUInt32($b, $eoff+28)
  $namesRva = [BitConverter]::ToUInt32($b, $eoff+32)
  $ordsRva = [BitConverter]::ToUInt32($b, $eoff+36)
  $namesOff = RvaToOff $namesRva
  $ordsOff = RvaToOff $ordsRva
  $addrOff = RvaToOff $addrRva
  for ($i=0; $i -lt $nnames; $i++) {
    $nr = [BitConverter]::ToUInt32($b, $namesOff + $i*4)
    $no = RvaToOff $nr
    $end = $no
    while ($b[$end] -ne 0) { $end++ }
    $nm = [Text.Encoding]::ASCII.GetString($b, $no, $end-$no)
    if ($nm -eq $name) {
      $ord = [BitConverter]::ToUInt16($b, $ordsOff + $i*2)
      $rva = [BitConverter]::ToUInt32($b, $addrOff + $ord*4)
      return @{ rva = $rva; off = (RvaToOff $rva) }
    }
  }
}
foreach ($n in @('ReadEC','WriteEC')) {
  $x = Get-ExportRva $bytes $n
  Write-Host ("{0} rva=0x{1:X} off=0x{2:X}" -f $n, $x.rva, $x.off)
  $hex = ($bytes[$x.off..($x.off+47)] | ForEach-Object { '{0:X2}' -f $_ }) -join ' '
  Write-Host $hex
}
