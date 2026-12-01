# Reads durable session archives only; never connects to IPC or hardware.
param([string]$JournalRoot = 'C:\ProgramData\JiaolongControlCenter\control-journal-110')
$ErrorActionPreference = 'Stop'
$guiPath = Join-Path $PSScriptRoot '..\2026-10-28-direct-gui\window-fit-sizing\gui-result.json'
$gui = Get-Content -LiteralPath $guiPath -Raw | ConvertFrom-Json
$pids = @($gui.ProcessId, $gui.ReopenedProcessId, $gui.DisabledReopenedProcessId)
$names = @('79d2fb94a2594da8bf41c72bc18c5a07.json','f37ca7060d2741b189930509dfc76928.json','49a29f3c7b0b4814990b3d9f97e33e5f.json')
$rows = @(for ($index = 0; $index -lt $names.Count; $index++) {
    $path = Join-Path $JournalRoot ('completed-client-sessions\' + $names[$index])
    $archive = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    $session = $archive.session
    if ($session.processId -ne $pids[$index] -or $session.phase -ne 'Completed' -or
        $archive.recovery.sessionId -ne $session.handle.sessionId) { throw 'Incident archive identity/status mismatch' }
    [pscustomobject]@{
        Archive = $path
        Sha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        PreviousCompletedArchiveSha256 = $session.previousCompletedArchiveSha256
        SessionId = $session.handle.sessionId
        ServiceSessionId = $session.serviceSessionId
        HardwareEpoch = $session.handle.hardwareEpoch
        ProcessId = $session.processId
        ProcessCreatedAtUtc = [DateTime]::FromFileTimeUtc($session.processCreationFileTimeUtc).ToString('O')
        CapturedAt = ([DateTimeOffset]$session.handle.capturedAtUtc).ToString('O')
        BaselinePptWatts = $session.baseline.cpuTuning.advancedLimits.pptWatts
        Phase = $session.phase
        KeepChanges = $archive.recovery.keepChanges
        RestoreSteps = @($archive.recovery.steps | ForEach-Object {
            [pscustomobject]@{
                Key = $_.key
                Status = $_.status
                ExpectedEqualsTarget = (($_.expected | ConvertTo-Json -Depth 12 -Compress) -ceq ($_.target | ConvertTo-Json -Depth 12 -Compress)) -and
                    (($_.expectedDetails | ConvertTo-Json -Depth 12 -Compress) -ceq ($_.targetDetails | ConvertTo-Json -Depth 12 -Compress))
            }
        })
        FanEcRecoveryPresent = $null -ne $archive.fanEcRecovery
        FanFirmwareRecoveryPresent = $null -ne $archive.fanFirmwareRecovery
    }
})
if (@($rows.ServiceSessionId | Select-Object -Unique).Count -ne 1 -or
    @($rows.HardwareEpoch | Select-Object -Unique).Count -ne 1 -or
    ($rows.BaselinePptWatts -join ',') -ne '65,120,120') { throw 'Incident sequence differs from expected evidence' }
$links = @(for ($index = 1; $index -lt $rows.Count; $index++) {
    [pscustomobject]@{
        SessionId = $rows[$index].SessionId
        PreviousArchiveShaMatches = $rows[$index].PreviousCompletedArchiveSha256 -eq $rows[$index - 1].Sha256
    }
})
if ($links.PreviousArchiveShaMatches -contains $false) { throw 'Incident archive chain mismatch' }
[pscustomobject]@{
    CapturedAt = [DateTimeOffset]::Now.ToString('O')
    Rows = $rows
    ChainLinks = $links
    LastArchived65At = $rows[0].CapturedAt
    FirstArchived120At = $rows[1].CapturedAt
    IntervalSeconds = ([DateTimeOffset]::Parse($rows[1].CapturedAt) - [DateTimeOffset]::Parse($rows[0].CapturedAt)).TotalSeconds
    AnyPptOrModeRestoreStep = @($rows.RestoreSteps | Where-Object { $_.Key -eq 'mode' -or $_.Key -match '(?i)ppt' }).Count -gt 0
    Interpretation = '120 was observed before the second GUI exit; second/third exits cannot initiate the first observed transition. First exit, second initialization, read/cache/firmware/external effects remain unassigned. Final Verified status is not a per-write timestamp or proof of no writes.'
} | ConvertTo-Json -Depth 7
