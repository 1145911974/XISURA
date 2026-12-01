param([string]$ResultName = 'default-build-green')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..')).Path
Set-Location -LiteralPath $root
$cases = foreach ($project in @('src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj', 'src/Jiaolong.Service/Jiaolong.Service.csproj')) {
    foreach ($explicitFalse in @($false, $true)) {
        $arguments = @('msbuild', $project, '-p:Configuration=Release', '-getProperty:OutputType,SelfContained', '-nologo')
        if ($explicitFalse) { $arguments += '-p:SelfContained=false' }
        $json = & 'C:\Program Files\dotnet\dotnet.exe' @arguments
        if ($LASTEXITCODE -ne 0) { throw "Property evaluation failed: $project" }
        $properties = ($json -join [Environment]::NewLine | ConvertFrom-Json).Properties
        $expected = if ($explicitFalse) { 'false' } else { 'true' }
        [ordered]@{ Project = $project; ExplicitFalse = $explicitFalse; Expected = $expected;
            Actual = $properties.SelfContained; OutputType = $properties.OutputType; Passed = $properties.SelfContained -eq $expected }
    }
}
$passed = @($cases | Where-Object Passed).Count
$report = [ordered]@{ CapturedAtUtc = [DateTime]::UtcNow.ToString('o'); Cases = $cases; Total = $cases.Count; Passed = $passed }
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "$ResultName.json"), ($report | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
$cases | ConvertTo-Json -Compress
if ($passed -ne $cases.Count) { exit 1 }
