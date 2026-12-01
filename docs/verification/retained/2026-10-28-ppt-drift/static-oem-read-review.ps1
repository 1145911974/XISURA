# Offline PE/IL inspection. Does not load target assemblies or invoke their methods.
param([string]$InstallRoot = 'C:\Program Files\Jiaolong Control Center')
$ErrorActionPreference = 'Stop'
$opcodes = @{}
[Reflection.Emit.OpCodes].GetFields([Reflection.BindingFlags]'Public,Static') | ForEach-Object {
    $op = $_.GetValue($null)
    $opcodes[[int]$op.Value -band 65535] = $op
}
'CapturedAt=' + [DateTimeOffset]::Now.ToString('O')
foreach ($filename in @('Jiaolong.Service.dll','Jiaolong.Hardware.Mechrevo.dll')) {
    $path = Join-Path $InstallRoot $filename
    'FILE=' + $path
    'SHA256=' + (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    $stream = [IO.File]::OpenRead($path)
    try {
        $pe = [Reflection.PortableExecutable.PEReader]::new($stream)
        $md = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        'AssemblyVersion=' + $md.GetAssemblyDefinition().Version
        function Type-Name($handle) {
            $handle = [Reflection.Metadata.EntityHandle]$handle
            switch ($handle.Kind.ToString()) {
                'TypeDefinition' {
                    $definition = $md.GetTypeDefinition([Reflection.Metadata.TypeDefinitionHandle]$handle)
                    $parent = $definition.GetDeclaringType()
                    if (!$parent.IsNil) { return (Type-Name $parent) + '+' + $md.GetString($definition.Name) }
                    return $md.GetString($definition.Namespace) + '.' + $md.GetString($definition.Name)
                }
                'TypeReference' {
                    $reference = $md.GetTypeReference([Reflection.Metadata.TypeReferenceHandle]$handle)
                    return $md.GetString($reference.Namespace) + '.' + $md.GetString($reference.Name)
                }
                default { return $handle.Kind.ToString() }
            }
        }
        function Resolve-Token([int]$token) {
            $handle = [Reflection.Metadata.Ecma335.MetadataTokens]::EntityHandle($token)
            switch ($handle.Kind.ToString()) {
                'MethodDefinition' {
                    $definition = $md.GetMethodDefinition([Reflection.Metadata.MethodDefinitionHandle]$handle)
                    return (Type-Name $definition.GetDeclaringType()) + '::' + $md.GetString($definition.Name)
                }
                'MemberReference' {
                    $reference = $md.GetMemberReference([Reflection.Metadata.MemberReferenceHandle]$handle)
                    return (Type-Name $reference.Parent) + '::' + $md.GetString($reference.Name)
                }
                'MethodSpecification' {
                    $spec = $md.GetMethodSpecification([Reflection.Metadata.MethodSpecificationHandle]$handle)
                    return Resolve-Token ([Reflection.Metadata.Ecma335.MetadataTokens]::GetToken($spec.Method))
                }
                'FieldDefinition' { return $md.GetString($md.GetFieldDefinition([Reflection.Metadata.FieldDefinitionHandle]$handle).Name) }
                { $_ -in @('TypeDefinition','TypeReference') } { return Type-Name $handle }
                default { return 'token:0x{0:X8}' -f $token }
            }
        }
        foreach ($typeHandle in $md.TypeDefinitions) {
            $type = $md.GetTypeDefinition($typeHandle)
            $typeName = Type-Name $typeHandle
            $isProvider = $typeName -eq 'Jiaolong.Service.Home.WindowsHomeHardwareProvider'
            $isReadLambda = $typeName -like 'Jiaolong.Service.Home.WindowsHomeHardwareProvider+*'
            $isMi = $typeName -match '\.(WindowsMiReadTransport|MiCommonInterfaceClient|MiCpuPowerCodec|MiCpuPowerBindingFactory|MiHomeControlBindingFactory)(\+|$)'
            $isCpu = $typeName -eq 'Jiaolong.Hardware.Mechrevo.Controls.WindowsCpuTuningTransport'
            $isLighting = $typeName -match '\.MiKeyboardLightingController(\+<(ReadHardwareAsync|Read)>|$)'
            $isExit = $typeName -eq 'Jiaolong.Service.Home.HomeServiceRuntime' -or $typeName -match '\.HomeServiceRuntime\+'
            if (!$isProvider -and !$isReadLambda -and !$isMi -and !$isCpu -and !$isLighting -and !$isExit) { continue }
            foreach ($methodHandle in $type.GetMethods()) {
                $method = $md.GetMethodDefinition($methodHandle)
                $name = $md.GetString($method.Name)
                $wanted = $isMi -or ($isProvider -and $name -in @('.ctor','DiagnoseAsync','ConfigureCpuTuning','ReadCpuTuningState','ReadSmuLimits','ReadOptionalCpuField','ReadCpuField','ReadControlsCoreAsync','ReadModeEvidenceAsync','ReadNativeModeEvidenceAsync','ReadPerformanceMode','ReadLightingLocked','ReadControlByte','StopLightingOwnershipLocked','ReadProviderHardware')) -or
                    ($isReadLambda -and $name -match '<(DiagnoseAsync|ConfigureCpuTuning|ReadControlsCoreAsync|ReadModeEvidenceAsync|ReadNativeModeEvidenceAsync|ReadCpuTuningState|ReadLightingLocked|ReadPerformanceMode)>') -or
                    ($isCpu -and $name -in @('.ctor','get_OemCustomPowerMode','IsMiCpuPowerProtocolAvailable')) -or
                    ($isLighting -and ($name -in @('.ctor','ReadHardwareAsync','Read') -or ($typeName.Contains('+<') -and $name -eq 'MoveNext'))) -or
                    ($isExit -and ($name -in @('ExitMatches','SameRestoration','RunExitPlanAsync') -or
                        ($typeName -match '\+<RunExitPlanAsync>' -and $name -eq 'MoveNext') -or $name -match '<RunExitPlanAsync>'))
                if (!$wanted -or !$method.RelativeVirtualAddress) { continue }
                $body = [Reflection.Metadata.PEReaderExtensions]::GetMethodBody($pe,$method.RelativeVirtualAddress)
                $bytes = [byte[]]$body.GetILBytes()
                'METHOD={0}::{1}; ILBytes={2}' -f $typeName,$name,$bytes.Length
                $offset = 0
                while ($offset -lt $bytes.Length) {
                    $start = $offset
                    $code = [int]$bytes[$offset++]
                    if ($code -eq 254) { $code = 65024 + [int]$bytes[$offset++] }
                    $op = $opcodes[$code]
                    if ($null -eq $op) { throw "Unknown opcode at $start" }
                    $kind = $op.OperandType.ToString()
                    $size = switch ($kind) {
                        'InlineNone' { 0 }
                        { $_ -in @('ShortInlineBrTarget','ShortInlineI','ShortInlineVar') } { 1 }
                        'InlineVar' { 2 }
                        { $_ -in @('InlineI8','InlineR') } { 8 }
                        'InlineSwitch' { 4 + 4 * [BitConverter]::ToInt32($bytes,$offset) }
                        default { 4 }
                    }
                    $argument = ''
                    if ($size -eq 4) {
                        $value = [BitConverter]::ToInt32($bytes,$offset)
                        $argument = switch ($kind) {
                            'InlineString' { $md.GetUserString([Reflection.Metadata.Ecma335.MetadataTokens]::UserStringHandle($value -band 16777215)) }
                            { $_ -in @('InlineMethod','InlineField','InlineType','InlineTok') } { Resolve-Token $value }
                            default { $value }
                        }
                    } elseif ($size -gt 0) { $argument = [BitConverter]::ToString($bytes,$offset,$size) }
                    if ($kind -eq 'InlineBrTarget') { $argument = 'IL{0:X4}' -f ($offset + 4 + $value) }
                    if ($kind -eq 'ShortInlineBrTarget') {
                        $delta = [int]$bytes[$offset]
                        if ($delta -gt 127) { $delta -= 256 }
                        $argument = 'IL{0:X4}' -f ($offset + 1 + $delta)
                    }
                    $offset += $size
                    'IL{0:X4}: {1} {2}' -f $start,$op.Name,$argument
                }
            }
        }
        $pe.Dispose()
    } finally { $stream.Dispose() }
}
