# Read PE metadata/IL only. Never loads either target assembly or constructs hardware objects.
param([string]$InstallRoot = 'C:\Program Files\Jiaolong Control Center')
$ErrorActionPreference = 'Stop'
$opcodes = @{}
[Reflection.Emit.OpCodes].GetFields([Reflection.BindingFlags]'Public,Static') | ForEach-Object {
    $op = $_.GetValue($null)
    $opcodes[[int]$op.Value -band 65535] = $op
}
Get-CimInstance Win32_Service -Filter "Name='JiaolongControlService'" |
    ForEach-Object { 'Service={0}; PID={1}; PathName={2}' -f $_.Name,$_.ProcessId,$_.PathName }
foreach ($filename in @('Jiaolong.Service.dll','LibreHardwareMonitorLib.dll')) {
    $path = Join-Path $InstallRoot $filename
    'FILE=' + $path
    'SHA256=' + (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    $stream = [IO.File]::OpenRead($path)
    try {
        $pe = [Reflection.PortableExecutable.PEReader]::new($stream)
        $md = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        'AssemblyVersion=' + $md.GetAssemblyDefinition().Version
        function Resolve-Token([int]$token) {
            $handle = [Reflection.Metadata.Ecma335.MetadataTokens]::EntityHandle($token)
            switch ($handle.Kind.ToString()) {
                'MethodDefinition' { $md.GetString($md.GetMethodDefinition([Reflection.Metadata.MethodDefinitionHandle]$handle).Name) }
                'MemberReference' { $md.GetString($md.GetMemberReference([Reflection.Metadata.MemberReferenceHandle]$handle).Name) }
                'FieldDefinition' { $md.GetString($md.GetFieldDefinition([Reflection.Metadata.FieldDefinitionHandle]$handle).Name) }
                default { 'token:0x{0:X8}' -f $token }
            }
        }
        foreach ($typeHandle in $md.TypeDefinitions) {
            $type = $md.GetTypeDefinition($typeHandle)
            $typeName = $md.GetString($type.Name)
            if ($typeName -cnotin @('PawnIoCurveOptimizerTransport','RyzenSMU','RyzenSmu','Mutexes','Processor')) { continue }
            foreach ($methodHandle in $type.GetMethods()) {
                $method = $md.GetMethodDefinition($methodHandle)
                $name = $md.GetString($method.Name)
                $wanted = switch -CaseSensitive ($typeName) {
                    'PawnIoCurveOptimizerTransport' { $name -in @('.ctor','AcquirePciBus','ReadLimitSnapshot','ReadPmTableCapture','WriteAdvancedLimit') }
                    'RyzenSMU' { $name -in @('.ctor','IsPmTableLayoutDefined') }
                    'RyzenSmu' { $name -in @('ResolvePmTable','UpdatePmTable','ReadPmTable') }
                    'Mutexes' { $name -in @('Open','WaitMutex') }
                    'Processor' { $name -eq 'UpdateSensors' }
                }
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
                    $size = switch ($op.OperandType.ToString()) {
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
                        $argument = switch ($op.OperandType.ToString()) {
                            'InlineString' { $md.GetUserString([Reflection.Metadata.Ecma335.MetadataTokens]::UserStringHandle($value -band 16777215)) }
                            { $_ -in @('InlineMethod','InlineField','InlineType','InlineTok') } { Resolve-Token $value }
                            default { $value }
                        }
                    }
                    if ($op.OperandType.ToString() -eq 'InlineBrTarget') { $argument = 'IL{0:X4}' -f ($offset + 4 + $value) }
                    if ($op.OperandType.ToString() -eq 'ShortInlineBrTarget') { $argument = 'IL{0:X4}' -f ($offset + 1 + [int][sbyte]::Parse($bytes[$offset].ToString('X2'),[Globalization.NumberStyles]::HexNumber)) }
                    $offset += $size
                    $show = $op.Name -match '^call|^ldstr|^ldfld|^stfld|^leave|^endfinally|^brfalse'
                    if ($name -eq '.ctor') {
                        $show = ($typeName -ceq 'PawnIoCurveOptimizerTransport' -and $argument -match 'Global|mailboxGate|pciMutexName') -or
                            ($typeName -ceq 'RyzenSMU' -and (($op.Name -eq 'ldc.i4' -and $value -gt 65535) -or $argument -eq '_supportedPmTableVersions'))
                    }
                    if ($typeName -ceq 'Processor') { $show = $argument -in @('IsPmTableLayoutDefined','GetPmTable') -or ($op.Name -eq 'brfalse' -and $start -eq 0x771) }
                    if ($show) { 'IL{0:X4}: {1} {2}' -f $start,$op.Name,$argument }
                }
                foreach ($region in $body.ExceptionRegions) {
                    'EH {0}: try IL{1:X4}+0x{2:X4}; handler IL{3:X4}+0x{4:X4}' -f $region.Kind,$region.TryOffset,$region.TryLength,$region.HandlerOffset,$region.HandlerLength
                }
            }
        }
    } finally { $stream.Dispose() }
}
