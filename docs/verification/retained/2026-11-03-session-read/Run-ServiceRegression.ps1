$ErrorActionPreference = 'Stop'
$report = [ordered]@{ StartedUtc = [DateTime]::UtcNow.ToString('o'); ProcessId = $PID; Elevated = $false; ExitCode = -1; Error = $null }
try {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $report.Elevated = ([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $report.Elevated) { throw 'The existing pipe ACL requires an elevated test token.' }
    & (Join-Path $PSScriptRoot 'Run-Tests.ps1') -ResultName 'service-regression-elevated' -NoBuild -Filter ''
    $report.ExitCode = $LASTEXITCODE
} catch {
    $report.Error = $_.Exception.ToString()
} finally {
    $report.FinishedUtc = [DateTime]::UtcNow.ToString('o')
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'service-regression-elevated-result.json'), ($report | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
}
exit $report.ExitCode
