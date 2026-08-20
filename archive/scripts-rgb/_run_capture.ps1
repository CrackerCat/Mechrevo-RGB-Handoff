$ErrorActionPreference = 'Continue'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$log = Join-Path $here '_capture_run.log'
function L($s) { $s | Tee-Object -FilePath $log -Append }
try {
  $isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
  L ("start {0} admin={1} user={2}" -f (Get-Date -Format o), $isAdmin, $env:USERNAME)
  & (Join-Path $here 'Capture.ps1') *>&1 | ForEach-Object { L ($_ | Out-String).TrimEnd() }
  L ("done exit={0}" -f $LASTEXITCODE)
} catch {
  L ("ERR {0}" -f $_.Exception.Message)
  L ($_.ScriptStackTrace)
  exit 1
}
