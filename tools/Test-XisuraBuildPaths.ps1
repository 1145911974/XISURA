$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$taskBuildRoot = 'D:\Workspace\Builds\Xisura\release108'
$env:TEMP = 'D:\Workspace\Temp'
$env:TMP = $env:TEMP
$env:DOTNET_CLI_HOME = 'D:\Workspace\BuildCaches\Dotnet'
$env:NUGET_PACKAGES = 'D:\Workspace\BuildCaches\NuGet\packages'
$env:NUGET_HTTP_CACHE_PATH = 'D:\Workspace\BuildCaches\NuGet\http'
$env:NUGET_PLUGINS_CACHE_PATH = 'D:\Workspace\BuildCaches\NuGet\plugins'
$projects = @('src/Jiaolong.Contracts/Jiaolong.Contracts.csproj', 'src/Jiaolong.Service/Jiaolong.Service.csproj',
    'tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj', 'installer/Jiaolong.Installer/Jiaolong.Installer.wixproj')
$seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$results = foreach ($project in $projects) {
    $raw = & 'C:\Program Files\dotnet\dotnet.exe' msbuild (Join-Path $root $project) -p:Configuration=Release -getProperty:BaseOutputPath,BaseIntermediateOutputPath,MSBuildProjectExtensionsPath,PayloadPublishDir,VSTestResultsDirectory -nologo
    if ($LASTEXITCODE -ne 0) { throw "MSBuild query failed: $project" }
    $properties = ($raw -join [Environment]::NewLine | ConvertFrom-Json).Properties
    foreach ($name in @('BaseOutputPath', 'BaseIntermediateOutputPath', 'MSBuildProjectExtensionsPath')) {
        $path = [IO.Path]::GetFullPath($properties.$name, (Split-Path -Parent (Join-Path $root $project)))
        if (-not $path.StartsWith($taskBuildRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "$project $name is outside D build root: $path" }
        if ($name -eq 'BaseIntermediateOutputPath' -and -not $seen.Add($path)) { throw "Shared intermediate path: $path" }
    }
    if ($project.EndsWith('.wixproj') -and -not $properties.PayloadPublishDir.StartsWith($taskBuildRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw "Installer payload is outside D build root: $($properties.PayloadPublishDir)"
    }
    if (-not $properties.VSTestResultsDirectory.StartsWith($taskBuildRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Test results are outside D build root: $project" }
    [pscustomobject]@{ Project = $project; Output = $properties.BaseOutputPath; Intermediate = $properties.BaseIntermediateOutputPath; Payload = $properties.PayloadPublishDir }
}
$results | ConvertTo-Json -Compress
