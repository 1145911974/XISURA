$ErrorActionPreference = 'Stop'
$trial = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'candidate-result.json') -Raw | ConvertFrom-Json
if ($trial.phase -ne 'finished') { throw 'Coordinator has not finished.' }
$output = Join-Path $PSScriptRoot 'candidate-audit.json'
$tracePath = Join-Path $PSScriptRoot 'candidate-exit-events.ndjson'
if ((Test-Path -LiteralPath $output) -or (Test-Path -LiteralPath $tracePath)) { throw 'Audit evidence already exists.' }
$start = [DateTimeOffset]::Parse($trial.startedUtc)
$end = [DateTimeOffset]::Parse($trial.finishedUtc)
$events = @(); $lines = @(); $sources = @()
foreach ($file in Get-ChildItem -LiteralPath 'C:\ProgramData\JiaolongControlCenter\Diagnostics\Logs' -Filter 'events*.ndjson' -File) {
    $matched = $false
    foreach ($line in [IO.File]::ReadLines($file.FullName)) {
        if ($line -notmatch 'control.exitStep') { continue }
        $event = $line | ConvertFrom-Json
        $at = [DateTimeOffset]::Parse($event.TimestampUtc)
        if ($event.EventName -ne 'control.exitStep' -or $at -lt $start -or $at -gt $end) { continue }
        $events += $event; $lines += $line; $matched = $true
    }
    if ($matched) { $sources += @{ path = $file.FullName; sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash } }
}
[IO.File]::WriteAllLines($tracePath, [string[]]$lines, [Text.UTF8Encoding]::new($false))
$raw = @(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'candidate-raw.ndjson') | ForEach-Object { $_ | ConvertFrom-Json })
$samples = @($raw | Where-Object kind -eq 'smu-pm-sample')
$sessions = @($events | Group-Object { $_.Fields.clientSessionId } | ForEach-Object {
    $ordered = @($_.Group | Sort-Object { [long]$_.Fields.sequence })
    $sequences = @($ordered | ForEach-Object { [long]$_.Fields.sequence })
    $contiguous = $true
    for ($i = 1; $i -lt $sequences.Count; $i++) { if ($sequences[$i] -ne $sequences[$i - 1] + 1) { $contiguous = $false } }
    [ordered]@{ sessionId = $_.Name; eventCount = $ordered.Count; sequenceContiguous = $contiguous;
        droppedEvents = @($ordered | ForEach-Object { $_.Fields.droppedEvents } | Select-Object -Unique);
        dispatchAttempts = @($ordered | Where-Object { $_.Fields.stage -eq 'dispatchAttempt' }).Count;
        providerEntries = @($ordered | Where-Object { $_.Fields.stage -eq 'providerEntered' }).Count;
        targetSatisfied = @($ordered | Where-Object { $_.Fields.stage -eq 'targetSatisfied' }).Count;
        planFinished = @($ordered | Where-Object { $_.Fields.stage -eq 'planFinished' }).Count;
        observedPpt = @($ordered | Where-Object { $_.Fields.pptWatts -ne 'unreadable' } | ForEach-Object { $_.Fields.pptWatts } | Select-Object -Unique);
        firstUtc = $ordered[0].TimestampUtc; lastUtc = $ordered[-1].TimestampUtc }
})
$summary = [ordered]@{ auditedUtc = [DateTimeOffset]::UtcNow.ToString('O'); coordinatorSuccess = $trial.success;
    serviceRestored = $trial.serviceRestored; exactControlsPreserved = $trial.exactControlsPreserved;
    traceSourceFiles = $sources; exitSessions = $sessions; rawSamples = $samples.Count;
    rawErrors = @($raw | Where-Object kind -match 'error').Count;
    rawPpt = @($samples | ForEach-Object { $_.decoded.limits.pptWatts } | Select-Object -Unique);
    rawSlot2 = @($samples | ForEach-Object { $_.slots[2] } | Select-Object -Unique);
    pmVersions = @($samples | ForEach-Object { $_.decoded.pmTableVersion } | Select-Object -Unique);
    rawStartedUtc = $samples[0].startedAtUtc; rawCompletedUtc = $samples[-1].completedAtUtc;
    rawCoversExitEvents = $events.Count -gt 0 -and
        [DateTimeOffset]::Parse($samples[0].startedAtUtc) -le [DateTimeOffset]::Parse(($events | Sort-Object TimestampUtc | Select-Object -First 1).TimestampUtc) -and
        [DateTimeOffset]::Parse($samples[-1].completedAtUtc) -ge [DateTimeOffset]::Parse(($events | Sort-Object TimestampUtc | Select-Object -Last 1).TimestampUtc) }
$summary | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $output -Encoding UTF8
$summary | ConvertTo-Json -Depth 12
