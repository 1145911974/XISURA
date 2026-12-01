$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$results = 'D:\Workspace\Builds\Xisura\release108\test-results'
$guard = [Threading.Mutex]::new($false, 'Local\Xisura-release108-build')
$held = $false
$report = [ordered]@{ StartedUtc = [DateTime]::UtcNow.ToString('o'); Elevated = $false; ExitCode = -1; Error = $null }
try {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $report.Elevated = ([Security.Principal.WindowsPrincipal]::new($identity)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if (-not $report.Elevated) { throw 'Service pipe tests require the existing administrator ACL.' }
    try { $held = $guard.WaitOne(30000) } catch [Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { throw 'Build lock busy.' }
    $env:TEMP = 'D:\Workspace\Temp'; $env:TMP = $env:TEMP
    $env:XisuraBuildDirectory = 'D:\Workspace\Builds\Xisura\release108'
    $env:DOTNET_CLI_HOME = 'D:\Workspace\BuildCaches\Dotnet'
    $env:NUGET_PACKAGES = 'D:\Workspace\BuildCaches\NuGet\packages'
    $env:NUGET_HTTP_CACHE_PATH = 'D:\Workspace\BuildCaches\NuGet\http'
    $env:NUGET_PLUGINS_CACHE_PATH = 'D:\Workspace\BuildCaches\NuGet\plugins'
    Set-Location -LiteralPath $root
    & 'C:\Program Files\dotnet\dotnet.exe' test tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj -c Release -p:RestoreLockedMode=true --results-directory $results --logger 'trx;LogFileName=cpu-follow-dispatch-service-full.trx' --verbosity quiet 2>&1 |
        Tee-Object -FilePath (Join-Path $results 'cpu-follow-dispatch-service-full.log')
    $report.ExitCode = $LASTEXITCODE
} catch { $report.Error = $_.Exception.ToString() }
finally {
    if ($held) { $guard.ReleaseMutex() }
    $guard.Dispose()
    $report.FinishedUtc = [DateTime]::UtcNow.ToString('o')
    [IO.File]::WriteAllText((Join-Path $results 'cpu-follow-dispatch-service-full-result.json'), ($report | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
}
exit $report.ExitCode
