#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$ProcessName = 'GCUService'
)

$ErrorActionPreference = 'Stop'
$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
$Hook = Join-Path $Here 'frida-power-hook.js'
if (-not (Test-Path $Hook)) {
    throw "Hook script not found: $Hook"
}

$Frida = Get-Command frida -ErrorAction SilentlyContinue
if (-not $Frida) {
    throw @'
frida-tools is not installed. Install it in an Administrator terminal:
  py -m pip install --user frida-tools
Then open a new Administrator PowerShell and run this script again.
'@
}

$BaseName = [IO.Path]::GetFileNameWithoutExtension($ProcessName)
$Targets = @(Get-Process -Name $BaseName -ErrorAction SilentlyContinue)
if ($Targets.Count -eq 0) {
    $Candidates = Get-Process -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match 'GCU|Bridge|ControlCenter|CCU|AiStone' } |
        Select-Object Name, Id, Path
    Write-Host 'Candidate processes:' -ForegroundColor Yellow
    $Candidates | Format-Table -AutoSize
    throw "Process not found: $BaseName"
}
if ($Targets.Count -gt 1) {
    $Targets | Select-Object Name, Id, Path | Format-Table -AutoSize
    throw "Multiple $BaseName processes found; stop duplicates or pass a unique process name."
}

$Target = $Targets[0]
$Stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$Log = Join-Path $Here "frida-power-$($Target.Name)-$Stamp.log"

Write-Host "Attaching read-only hook to $($Target.Name) PID $($Target.Id)" -ForegroundColor Cyan
Write-Host "Log: $Log"
Write-Host ''
Write-Host 'After the JSON ready line:' -ForegroundColor Yellow
Write-Host '  1. In Control Center, toggle keyboard PowerSwitch OFF once.'
Write-Host '  2. Wait two seconds.'
Write-Host '  3. Toggle it ON once.'
Write-Host '  4. Wait two seconds, then press Ctrl+C here.'
Write-Host ''
Write-Host 'The hook only observes exports and DeviceIoControl; it never changes arguments or calls hardware APIs.' -ForegroundColor Green
Write-Host ''

try {
    & $Frida.Source -p $Target.Id -l $Hook -o $Log
} finally {
    Write-Host "Capture stopped. Log retained at: $Log" -ForegroundColor Cyan
}
