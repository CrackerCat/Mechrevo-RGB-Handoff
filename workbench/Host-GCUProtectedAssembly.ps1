#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$AssemblyPath,
    [string]$ReadyFile
)

$ErrorActionPreference = 'Stop'
if (-not $AssemblyPath) {
    $AssemblyPath = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $AssemblyPath -or -not (Test-Path -LiteralPath $AssemblyPath)) {
    throw "GCUService.exe not found: $AssemblyPath"
}

# Only the module initializer is run. Main and every business/control method stay untouched.
# The initializer installs the assembly protector's runtime/native method bodies.
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath))
[Runtime.CompilerServices.RuntimeHelpers]::RunModuleConstructor($assembly.ManifestModule.ModuleHandle)

$types = @()
$loaderErrors = @()
try {
    $types = @($assembly.GetTypes())
} catch [Reflection.ReflectionTypeLoadException] {
    $types = @($_.Exception.Types | Where-Object { $null -ne $_ })
    $loaderErrors = @($_.Exception.LoaderExceptions | ForEach-Object { $_.Message })
}

$prepared = 0
$prepareFailures = 0
$flags = [Reflection.BindingFlags]'Public,NonPublic,Static,Instance,DeclaredOnly'
foreach ($type in $types) {
    $members = @($type.GetMethods($flags)) + @($type.GetConstructors($flags))
    foreach ($method in $members) {
        if ($method.ContainsGenericParameters) { continue }
        try {
            # PrepareMethod resolves/JITs the body but never invokes it.
            [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle)
            $prepared++
        } catch {
            $prepareFailures++
        }
    }
}

$record = [ordered]@{
    pid = $PID
    assembly = $assembly.FullName
    path = $assembly.Location
    initializedAt = (Get-Date).ToString('o')
    loadedTypes = $types.Count
    preparedMethods = $prepared
    prepareFailures = $prepareFailures
    loaderErrors = $loaderErrors
    safety = 'Module initializer plus RuntimeHelpers.PrepareMethod only; GCUService Main and business/control methods were not invoked.'
}
$json = $record | ConvertTo-Json -Compress
if ($ReadyFile) {
    [IO.File]::WriteAllText($ReadyFile, $json, (New-Object Text.UTF8Encoding($false)))
}
Write-Output "GCU_PROTECTED_HOST_READY $json"

try {
    while ($true) { Start-Sleep -Seconds 60 }
} finally {
    if ($ReadyFile) { Remove-Item -LiteralPath $ReadyFile -Force -ErrorAction SilentlyContinue }
}
