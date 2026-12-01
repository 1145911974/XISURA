param([string]$ResultName = 'startup-green', [switch]$NoBuild, [string]$Filter = 'FullyQualifiedName~Startup_diagnostics')
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..\..')).Path
$guard = [Threading.Mutex]::new($false, 'Local\Xisura-release108-build')
$held = $false
try {
    try { $held = $guard.WaitOne(0) } catch [Threading.AbandonedMutexException] { $held = $true }
    if (-not $held) { throw 'Shared build is already running.' }
    Set-Location -LiteralPath $root
    $arguments = @('test', 'tests/Jiaolong.Service.Tests/Jiaolong.Service.Tests.csproj', '-c', 'Release', '-p:RestoreLockedMode=true',
        '--logger', "trx;LogFileName=$ResultName.trx", '--results-directory', $PSScriptRoot, '--verbosity', 'quiet')
    if ($Filter) { $arguments += @('--filter', $Filter) }
    if ($NoBuild) { $arguments += @('--no-build', '--no-restore') }
    & 'C:\Program Files\dotnet\dotnet.exe' @arguments 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot "$ResultName.log")
    exit $LASTEXITCODE
} finally {
    if ($held) { $guard.ReleaseMutex() }
    $guard.Dispose()
}
