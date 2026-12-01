$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$evidence = Join-Path $root 'docs\verification\retained\2026-11-03-exit-step-diagnostics'
$resultPath = Join-Path $evidence 'fresh-read-result.json'
if (Test-Path -LiteralPath $resultPath) { throw 'Evidence already exists.' }
$result = [ordered]@{ atUtc = [DateTimeOffset]::UtcNow.ToString('O'); passed = $false; operations = @('getDeviceState', 'getSnapshot') }
try {
    $output = Join-Path $evidence 'fresh-installed-state.json'
    if (Test-Path -LiteralPath $output) { throw 'Snapshot already exists.' }
    & (Join-Path $root 'docs\verification\retained\2026-10-28-ppt-drift\gui-correlated\Read-State.ps1') -Output $output | Out-Null
    if (-not (Test-Path -LiteralPath $output)) { throw 'No snapshot produced.' }
    $result.passed = $true
} catch { $result.error = $_.Exception.Message }
$result | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $resultPath -Encoding UTF8
if (-not $result.passed) { exit 1 }
