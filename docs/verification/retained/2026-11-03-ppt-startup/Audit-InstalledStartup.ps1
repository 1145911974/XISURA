$ErrorActionPreference = 'Stop'
$install = 'C:\Program Files\Jiaolong Control Center'
$previous = Join-Path $PSScriptRoot '..\2026-10-28-ppt-drift\static-oem-read-review.ps1'
$source = [IO.File]::ReadAllText($previous)
$source = $source.Replace("@('Jiaolong.Service.dll','Jiaolong.Hardware.Mechrevo.dll')", "@('Jiaolong.ControlCenter.dll')")
$oldFilter = '$isProvider = $typeName -eq ''Jiaolong.Service.Home.WindowsHomeHardwareProvider'''
$newFilter = '$isProvider = $typeName -in @(''Jiaolong_ControlCenter.Services.HomeControlSession'',''Jiaolong_ControlCenter.Prototype.PrototypeWindow'') -or $typeName -like ''Jiaolong_ControlCenter.Services.HomeControlSession+<RestoreWhenReadyAsync>*'' -or $typeName -like ''Jiaolong_ControlCenter.Services.HomeControlSession+<StartAsync>*'''
if (-not $source.Contains($oldFilter)) { throw 'Pinned offline helper shape changed.' }
$source = $source.Replace($oldFilter, $newFilter)
$source = $source.Replace('$wanted = $isMi -or', '$wanted = ($isProvider -and ($name -in @(''.ctor'',''StartAsync'',''RestoreWhenReadyAsync'') -or $name -eq ''MoveNext'')) -or $isMi -or')
& ([scriptblock]::Create($source)) -InstallRoot $install |
    Set-Content -LiteralPath (Join-Path $PSScriptRoot 'installed-startup-il.txt') -Encoding utf8

# Read managed resource bytes without loading or executing the target assembly/module.
$library = Join-Path $install 'LibreHardwareMonitorLib.dll'
$stream = [IO.File]::OpenRead($library)
try {
    $pe = [Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        $md = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $fingerprint = $null
        foreach ($handle in $md.ManifestResources) {
            $resource = $md.GetManifestResource($handle)
            $name = $md.GetString($resource.Name)
            if ($name -ne 'LibreHardwareMonitor.Resources.PawnIo.RyzenSMU.bin') { continue }
            if (-not $resource.Implementation.IsNil) { throw 'Resource is not embedded.' }
            $block = $pe.GetSectionData($pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress + [int]$resource.Offset)
            $length = [BitConverter]::ToInt32([byte[]]$block.GetContent(0, 4), 0)
            if ($length -le 0 -or $length -gt 1MB) { throw 'Unexpected module resource length.' }
            [byte[]]$bytes = $block.GetContent(4, $length)
            [byte[]]$gitBytes = [Text.Encoding]::UTF8.GetBytes("blob $length`0") + $bytes
            $fingerprint = [ordered]@{
                Resource = $name; Length = $length
                SHA256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
                GitBlobSHA1 = [Convert]::ToHexString([Security.Cryptography.SHA1]::HashData($gitBytes)).ToLowerInvariant()
            }
        }
        if ($null -eq $fingerprint) { throw 'Expected resource missing.' }
        $report = [ordered]@{
            CapturedUtc = [DateTime]::UtcNow.ToString('o')
            InstalledLibrary = $library; LibrarySHA256 = (Get-FileHash -LiteralPath $library).Hash
            LibraryVersion = $md.GetAssemblyDefinition().Version.ToString()
            ProductVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($library).ProductVersion
            Module = $fingerprint; BaseHelperSHA256 = (Get-FileHash -LiteralPath $previous).Hash
            StartupReportSHA256 = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'installed-startup-il.txt')).Hash
            TargetAssembliesExecuted = $false; ModuleWrittenToDisk = $false
        }
        [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'installed-module-fingerprint.json'), ($report | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
        $report | ConvertTo-Json -Depth 6
    } finally { $pe.Dispose() }
} finally { $stream.Dispose() }
