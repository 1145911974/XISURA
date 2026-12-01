$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..')).Path
$results = Join-Path $root 'docs\verification\retained\2026-11-03-adaptive-continuity'
$guard = [Threading.Mutex]::new($false, 'Local\Xisura-release108-build')
$held = $false
$report = [ordered]@{ StartedUtc = [DateTime]::UtcNow.ToString('o'); ProcessId = $PID; Elevated = $false; ExitCode = -1; Error = $null }
try {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $report.Elevated = ([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $report.Elevated) { throw 'The existing pipe ACL requires an elevated test token.' }
    try { $held = $guard.WaitOne(0) } catch [Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { throw 'Shared build is already running.' }
    Set-Location -LiteralPath $root
    & 'C:\Program Files\dotnet\dotnet.exe' test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj -c Release --no-build --no-restore --logger 'trx;LogFileName=service-regression-elevated.trx' --results-directory $results --verbosity quiet 2>&1 |
        Tee-Object -FilePath (Join-Path $results 'service-regression-elevated.log')
    $report.ExitCode = $LASTEXITCODE
} catch {
    $report.Error = $_.Exception.ToString()
} finally {
    if ($held) { $guard.ReleaseMutex() }
    $guard.Dispose()
    $report.FinishedUtc = [DateTime]::UtcNow.ToString('o')
    [IO.File]::WriteAllText((Join-Path $results 'service-regression-elevated-result.json'), ($report | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
}
exit $report.ExitCode
