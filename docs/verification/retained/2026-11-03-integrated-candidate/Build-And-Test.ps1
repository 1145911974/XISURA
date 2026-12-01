param([string]$Round = 'post-fix')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..')).Path
$guard = [Threading.Mutex]::new($false, 'Local\Xisura-release108-build')
$held = $false
$report = [ordered]@{ StartedUtc = [DateTime]::UtcNow.ToString('o'); ProcessId = $PID; ExitCode = -1; Steps = @(); Error = $null }
try {
    try { $held = $guard.WaitOne(0) } catch [Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { throw 'Shared build is already running.' }
    Set-Location -LiteralPath $root
    $steps = @(
        @{ Name = 'gui-build'; Arguments = @('build', 'src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj', '-c', 'Release', '-p:RestoreLockedMode=true', '--verbosity', 'quiet') },
        @{ Name = 'service-build'; Arguments = @('build', 'src/Jiaolong.Service/Jiaolong.Service.csproj', '-c', 'Release', '-p:RestoreLockedMode=true', '--verbosity', 'quiet') },
        @{ Name = 'gui-regression'; Arguments = @('test', 'tests/Jiaolong.ControlCenter.Tests/Jiaolong.ControlCenter.Tests.csproj', '-c', 'Release', '-p:RestoreLockedMode=true', '--logger', "trx;LogFileName=$Round-gui-regression.trx", '--results-directory', $PSScriptRoot, '--verbosity', 'quiet') },
        @{ Name = 'diagnostics-regression'; Arguments = @('test', 'tests/Jiaolong.Diagnostics.Tests/Jiaolong.Diagnostics.Tests.csproj', '-c', 'Release', '-p:RestoreLockedMode=true', '--logger', "trx;LogFileName=$Round-diagnostics-regression.trx", '--results-directory', $PSScriptRoot, '--verbosity', 'quiet') },
        @{ Name = 'service-test-build'; Arguments = @('build', 'tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj', '-c', 'Release', '-p:RestoreLockedMode=true', '--verbosity', 'quiet') }
    )
    foreach ($step in $steps) {
        $arguments = $step.Arguments
        & 'C:\Program Files\dotnet\dotnet.exe' @arguments 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot ($Round + '-' + $step.Name + '.log'))
        $code = $LASTEXITCODE
        $report.Steps += [ordered]@{ Name = $step.Name; ExitCode = $code }
        if ($code -ne 0) { throw "Build/test failed: $($step.Name), exit $code" }
    }
    $report.ExitCode = 0
} catch {
    $report.Error = $_.Exception.ToString()
} finally {
    if ($held) { $guard.ReleaseMutex() }
    $guard.Dispose()
    $report.FinishedUtc = [DateTime]::UtcNow.ToString('o')
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot "$Round-build-test-result.json"), ($report | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
}
exit $report.ExitCode
