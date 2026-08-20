#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$AssemblyPath,
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
if (-not $OutputPath) {
    $OutputPath = Join-Path $PSScriptRoot 'gcu_control_schema.json'
}


if (-not $AssemblyPath) {
    $AssemblyPath = Get-ChildItem 'C:\Program Files\OEM' -Recurse -Filter GCUService.exe -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $AssemblyPath -or -not (Test-Path -LiteralPath $AssemblyPath)) {
    throw "GCUService.exe not found: $AssemblyPath"
}

function Get-TypeName([Type]$Type) {
    if ($null -eq $Type) { return '<unknown>' }
    try {
        if ($Type.IsByRef) { return ((Get-TypeName $Type.GetElementType()) + '&') }
        if ($Type.IsArray) { return ((Get-TypeName $Type.GetElementType()) + '[]') }
        if ($Type.IsGenericType) {
            $name = $Type.GetGenericTypeDefinition().FullName -replace '`\d+$', ''
            $args = $Type.GetGenericArguments() | ForEach-Object { Get-TypeName $_ }
            return ('{0}<{1}>' -f $name, ($args -join ', '))
        }
        if ($Type.FullName) { return $Type.FullName }
        return $Type.Name
    } catch {
        return '<unresolved>'
    }
}

function Get-Visibility($Member) {
    if ($Member.IsPublic) { return 'public' }
    if ($Member.IsFamily) { return 'protected' }
    if ($Member.IsAssembly) { return 'internal' }
    if ($Member.IsFamilyOrAssembly) { return 'protected-internal' }
    if ($Member.IsFamilyAndAssembly) { return 'private-protected' }
    return 'private'
}

function Get-MetadataConstant([Reflection.FieldInfo]$Field) {
    if (-not $Field.IsLiteral) { return $null }
    try { return $Field.GetRawConstantValue() } catch { return $null }
}

# Loading metadata and reading signatures only. No GCUService method is invoked and
# non-literal static fields are deliberately not evaluated, so type initializers do not run.
$assembly = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $AssemblyPath))
$loaderErrors = @()
try {
    $types = $assembly.GetTypes()
} catch [Reflection.ReflectionTypeLoadException] {
    $types = $_.Exception.Types | Where-Object { $null -ne $_ }
    $loaderErrors = $_.Exception.LoaderExceptions | ForEach-Object { $_.Message }
}

$namespacePattern = '^(Define|LightingModel|MyECIO|MyControlCenter|MyRGBKeyboard|GCUService|Utility)(\.|$)'
$namePattern = '(?i)(ECSpec|ECRam|MyEcCtrl|AcpiCtrl|WMIEC|SMAPC|Fan|Power|Turbo|Battery|Charge|RGB|Light|TGP|DynamicBoost|Whisper|Thermal|OverClock|Silent|Shutter|Performance|OperatingMode|CustomMode|LCD_OD|LocalDimming|GpuFeatures|GameProfile|GPUInfo)'
$selected = $types | Where-Object {
    $_.FullName -match $namespacePattern -and $_.FullName -match $namePattern -and
    $_.FullName -notmatch '\+\u003c|\+<'
} | Sort-Object FullName

$typeRecords = foreach ($type in $selected) {
    $enumValues = @()
    if ($type.IsEnum) {
        try {
            $names = [Enum]::GetNames($type)
            $values = [Enum]::GetValues($type)
            for ($i = 0; $i -lt $names.Length; $i++) {
                $enumValues += [ordered]@{
                    name = $names[$i]
                    value = [Convert]::ToUInt64($values.GetValue($i))
                }
            }
        } catch {
            $enumValues += [ordered]@{ error = $_.Exception.Message }
        }
    }

    $fields = foreach ($field in $type.GetFields([Reflection.BindingFlags]'Public,NonPublic,Static,Instance,DeclaredOnly') | Sort-Object MetadataToken) {
        [ordered]@{
            name = $field.Name
            type = Get-TypeName $field.FieldType
            visibility = Get-Visibility $field
            static = $field.IsStatic
            literal = $field.IsLiteral
            metadata_token = ('0x{0:X8}' -f $field.MetadataToken)
            constant = Get-MetadataConstant $field
        }
    }

    $methods = foreach ($method in $type.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Static,Instance,DeclaredOnly') |
        Where-Object { $_.Name -notmatch '^(get_|set_|add_|remove_)' } |
        Sort-Object Name, MetadataToken) {
        $parameters = foreach ($parameter in $method.GetParameters()) {
            $default = $null
            if ($parameter.HasDefaultValue) {
                try { $default = $parameter.DefaultValue } catch { $default = '<unavailable>' }
            }
            [ordered]@{
                name = $parameter.Name
                type = Get-TypeName $parameter.ParameterType
                out = $parameter.IsOut
                optional = $parameter.IsOptional
                default = $default
            }
        }
        [ordered]@{
            name = $method.Name
            return_type = Get-TypeName $method.ReturnType
            visibility = Get-Visibility $method
            static = $method.IsStatic
            metadata_token = ('0x{0:X8}' -f $method.MetadataToken)
            parameters = @($parameters)
        }
    }
    $layout = $type.StructLayoutAttribute
    $layoutKind = $null
    $layoutPack = 0
    $layoutSize = 0
    if ($null -ne $layout) {
        $layoutKind = $layout.Value.ToString()
        $layoutPack = $layout.Pack
        $layoutSize = $layout.Size
    }


    [ordered]@{
        full_name = $type.FullName
        namespace = $type.Namespace
        base_type = Get-TypeName $type.BaseType
        enum = $type.IsEnum
        value_type = $type.IsValueType
        layout = $layoutKind
        pack = $layoutPack
        size = $layoutSize
        fields = @($fields)
        enum_values = @($enumValues)
        methods = @($methods)
    }
}

$document = [ordered]@{
    source = (Resolve-Path -LiteralPath $AssemblyPath).Path
    assembly = $assembly.FullName
    extracted_at = (Get-Date).ToString('o')
    safety = 'Metadata/signatures only; no GCUService method or non-literal static field evaluated.'
    total_loaded_types = @($types).Count
    selected_types = @($typeRecords).Count
    loader_errors = @($loaderErrors)
    types = @($typeRecords)
}

$json = $document | ConvertTo-Json -Depth 12
[IO.File]::WriteAllText($OutputPath, $json, (New-Object Text.UTF8Encoding($false)))
Write-Host ("WROTE {0} selected={1} loaded={2}" -f $OutputPath, $document.selected_types, $document.total_loaded_types)
