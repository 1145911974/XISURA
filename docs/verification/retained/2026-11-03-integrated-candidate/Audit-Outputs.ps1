param([string]$Round = 'post-fix')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..')).Path
$suffix = 'bin\Release\net10.0-windows10.0.26100.0\win-x64'
$gui = Join-Path $root "src\Jiaolong.ControlCenter\$suffix"
$service = Join-Path $root "src\Jiaolong.Service\$suffix"
$runner = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "$Round-build-test-result.json") | ConvertFrom-Json
if ($runner.ExitCode -ne 0 -or $runner.Error) { throw 'Build/test runner did not succeed.' }
$serviceRunner = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot "$Round-service-regression-elevated-result.json") | ConvertFrom-Json
if (-not $serviceRunner.Elevated -or $serviceRunner.ExitCode -ne 0 -or $serviceRunner.Error) { throw 'Elevated Service regression did not succeed.' }
$runs = foreach ($name in @('gui-regression', 'diagnostics-regression', 'service-regression-elevated')) {
    $path = Join-Path $PSScriptRoot "$Round-$name.trx"
    $doc = [xml][IO.File]::ReadAllText($path)
    $counts = $doc.SelectSingleNode('//*[local-name()="Counters"]')
    $units = $doc.SelectNodes('//*[local-name()="UnitTestResult"]')
    if ([int]$counts.total -le 0 -or [int]$counts.total -ne $units.Count -or [int]$counts.passed -ne $units.Count -or [int]$counts.notExecuted -ne 0) {
        throw "Incomplete or failed test results: $name"
    }
    [ordered]@{ Name = $name; Total = [int]$counts.total; Passed = [int]$counts.passed; Failed = [int]$counts.failed;
        NotExecuted = [int]$counts.notExecuted; TrxSha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
}
$common = foreach ($name in @('Jiaolong.Automation.dll', 'Jiaolong.Contracts.dll', 'Jiaolong.Diagnostics.dll')) {
    $guiHash = (Get-FileHash -LiteralPath (Join-Path $gui $name) -Algorithm SHA256).Hash
    $serviceHash = (Get-FileHash -LiteralPath (Join-Path $service $name) -Algorithm SHA256).Hash
    if ($guiHash -ne $serviceHash) { throw "GUI/Service dependency mismatch: $name" }
    [ordered]@{ Name = $name; GuiSha256 = $guiHash; ServiceSha256 = $serviceHash; Equal = $true }
}
$artifacts = foreach ($directory in @($gui, $service)) {
    $name = if ($directory -eq $gui) { 'Jiaolong.ControlCenter' } else { 'Jiaolong.Service' }
    $names = @('.exe', '.dll', '.deps.json', '.runtimeconfig.json') | ForEach-Object { $name + $_ }
    $names += @('coreclr.dll', 'hostfxr.dll', 'hostpolicy.dll', 'System.Private.CoreLib.dll')
    foreach ($fileName in $names) {
        $path = Join-Path $directory $fileName
        $file = Get-Item -LiteralPath $path
        if ($file.Length -eq 0) { throw "Empty output: $path" }
        [ordered]@{ Path = $path.Substring($root.Length + 1); Bytes = $file.Length;
            Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
    }
    $runtime = Get-Content -Raw -LiteralPath (Join-Path $directory ($name + '.runtimeconfig.json')) | ConvertFrom-Json
    if (-not $runtime.runtimeOptions.includedFrameworks -or $runtime.runtimeOptions.frameworks -or $runtime.runtimeOptions.framework) {
        throw "Expected self-contained runtime configuration: $name"
    }
}
$sourceFiles = foreach ($relative in @('Directory.Build.props', 'src\Jiaolong.ControlCenter\Jiaolong.ControlCenter.csproj', 'src\Jiaolong.Service\Jiaolong.Service.csproj', 'global.json')) {
    [ordered]@{ Path = $relative; Sha256 = (Get-FileHash -LiteralPath (Join-Path $root $relative) -Algorithm SHA256).Hash }
}
$audit = [ordered]@{ CapturedAtUtc = [DateTime]::UtcNow.ToString('o'); Runner = $runner; ServiceRunner = $serviceRunner; Tests = $runs; SourceFiles = $sourceFiles;
    CommonAssemblies = $common; Artifacts = $artifacts; StartedGui = $false; StartedServiceCandidate = $false;
    Installed = $false; Published = $false }
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'output-audit.json'), ($audit | ConvertTo-Json -Depth 7), [Text.UTF8Encoding]::new($false))
$runs | ConvertTo-Json -Compress
$common | ConvertTo-Json -Compress
