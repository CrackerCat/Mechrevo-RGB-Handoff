$ErrorActionPreference = 'Stop'
$dll = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll | Select-Object -First 1).FullName
$exe = (Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe | Select-Object -First 1).FullName
Write-Host "dll=$dll"
Write-Host "exe=$exe"

function Get-PeExports([string]$path) {
  $fs = [IO.File]::OpenRead($path)
  $br = New-Object IO.BinaryReader $fs
  $fs.Seek(0x3C, 'Begin') | Out-Null
  $pe = $br.ReadInt32()
  $fs.Seek($pe, 'Begin') | Out-Null
  $sig = $br.ReadUInt32()
  if ($sig -ne 0x4550) { throw 'not PE' }
  $fs.Seek($pe + 4 + 16, 'Begin') | Out-Null
  $optSize = $br.ReadUInt16()
  $fs.Seek($pe + 24, 'Begin') | Out-Null
  $magic = $br.ReadUInt16()
  $pe32plus = ($magic -eq 0x20B)
  $ddOff = if ($pe32plus) { $pe + 24 + 112 } else { $pe + 24 + 96 }
  $fs.Seek($ddOff, 'Begin') | Out-Null
  $exportRva = $br.ReadUInt32()
  $exportSize = $br.ReadUInt32()
  # section table
  $coffOff = $pe + 4
  $fs.Seek($coffOff + 2, 'Begin') | Out-Null
  $nsec = $br.ReadUInt16()
  $secOff = $pe + 24 + $optSize
  $secs = @()
  for ($i=0; $i -lt $nsec; $i++) {
    $fs.Seek($secOff + $i*40 + 8, 'Begin') | Out-Null
    $vsize = $br.ReadUInt32()
    $va = $br.ReadUInt32()
    $rawSize = $br.ReadUInt32()
    $rawPtr = $br.ReadUInt32()
    $secs += [pscustomobject]@{va=$va; vsize=$vsize; raw=$rawPtr}
  }
  function RvaToOff([uint32]$rva) {
    foreach ($s in $secs) {
      if ($rva -ge $s.va -and $rva -lt ($s.va + [Math]::Max($s.vsize, $s.raw))) {
        return [int64]($s.raw + ($rva - $s.va))
      }
    }
    return -1
  }
  $off = RvaToOff $exportRva
  $fs.Seek($off + 12, 'Begin') | Out-Null
  $nameRva = $br.ReadUInt32()
  $ordBase = $br.ReadUInt32()
  $nfunc = $br.ReadUInt32()
  $nnames = $br.ReadUInt32()
  $addrRva = $br.ReadUInt32()
  $namesRva = $br.ReadUInt32()
  $ordsRva = $br.ReadUInt32()
  $namesOff = RvaToOff $namesRva
  $ordsOff = RvaToOff $ordsRva
  for ($i=0; $i -lt $nnames; $i++) {
    $fs.Seek($namesOff + $i*4, 'Begin') | Out-Null
    $nr = $br.ReadUInt32()
    $fs.Seek((RvaToOff $nr), 'Begin') | Out-Null
    $chars = New-Object System.Collections.Generic.List[byte]
    while (($b = $br.ReadByte()) -ne 0) { $chars.Add($b) }
    $name = [Text.Encoding]::ASCII.GetString($chars.ToArray())
    Write-Host ("export {0}" -f $name)
  }
  $br.Close()
}

Get-PeExports $dll

Write-Host '=== try load GCUService ==='
try {
  $asm = [Reflection.Assembly]::LoadFrom($exe)
  $asm.GetTypes() | Where-Object { $_.Name -match 'SingleZone|RGBKB|EcCtrl|RGB' } |
    Select-Object -First 40 FullName | ForEach-Object { Write-Host $_ }
} catch {
  Write-Host ("load fail: {0}" -f $_.Exception.Message)
}
