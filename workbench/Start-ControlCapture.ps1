#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string[]]$ProcessName = @('GCUService', 'GCUBridge'),
    [string]$OutputPath,
    [double]$Duration = 0
)

$ErrorActionPreference = 'Stop'
$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
$Capture = Join-Path $Here 'Capture-ControlCenter.py'
if (-not (Test-Path -LiteralPath $Capture)) {
    throw "Capture host not found: $Capture"
}

$Python = Get-Command py -ErrorAction SilentlyContinue
if (-not $Python) {
    throw 'Python launcher not found: py.exe'
}

& $Python.Source -c 'import frida' 2>$null
if ($LASTEXITCODE -ne 0) {
    throw @'
The Python frida package is not installed. In an Administrator terminal run:
  py -m pip install --user frida-tools
'@
}

$Arguments = @($Capture)
foreach ($Name in $ProcessName) {
    $Arguments += @('--process', $Name)
}
if ($OutputPath) {
    $Arguments += @('--output', $OutputPath)
}
if ($Duration -gt 0) {
    $Arguments += @('--duration', $Duration.ToString([Globalization.CultureInfo]::InvariantCulture))
}

Write-Host 'Passive targets:' ($ProcessName -join ', ') -ForegroundColor Cyan
Write-Host 'No EC, UEFI, WMI or driver function is called by the capture host.' -ForegroundColor Green
Write-Host ''
& $Python.Source @Arguments
exit $LASTEXITCODE
