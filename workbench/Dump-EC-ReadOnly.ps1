# Read-only EC dump via ACPIDriverDll.ReadEC. Never writes.
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$dll = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter ACPIDriverDll.dll |
  Select-Object -First 1 -ExpandProperty FullName
if (-not $dll) { throw 'ACPIDriverDll.dll not found' }

$tag = if ($args.Count -ge 1) { [string]$args[0] } else { Get-Date -Format 'HHmmss' }
$out = Join-Path $here ("ecdump-{0}.txt" -f $tag)

$src = @"
using System;
using System.Runtime.InteropServices;
public static class AcpiEcDump {
  [DllImport(@"DLLPATH", CallingConvention = CallingConvention.Winapi, EntryPoint = "ReadEC")]
  public static extern int ReadEC(int addr);
}
"@
$src = $src.Replace('DLLPATH', ($dll -replace '\\','\\'))
Add-Type -TypeDefinition $src

$sb = New-Object System.Text.StringBuilder 180000
[void]$sb.AppendLine(('# ReadEC dump {0}' -f (Get-Date -Format o)))
[void]$sb.AppendLine(('# dll {0}' -f $dll))

# Full 4K EC space used by this firmware map (0x000-0xFFF).
for ($base = 0; $base -lt 0x1000; $base += 16) {
  $bytes = New-Object string[] 16
  for ($i = 0; $i -lt 16; $i++) {
    $v = [AcpiEcDump]::ReadEC($base + $i) -band 0xFF
    $bytes[$i] = '{0:X2}' -f $v
  }
  [void]$sb.AppendLine(('{0:X3}: {1}' -f $base, ($bytes -join ' ')))
  if (($base -band 0xFF) -eq 0) { Write-Host ('dumped 0x{0:X3}' -f $base) }
}

[IO.File]::WriteAllText($out, $sb.ToString())
Write-Host ("WROTE {0}" -f $out)
