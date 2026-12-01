$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$evidence = $PSScriptRoot
$env:TEMP = 'C:\Users\Administrator\AppData\Local\Temp'
$env:TMP = $env:TEMP
$journal = 'C:\ProgramData\JiaolongControlCenter\control-journal-110'
$serviceExe = Join-Path $root 'src\Jiaolong.Service\bin\Release\net10.0-windows10.0.26100.0\win-x64\Jiaolong.Service.exe'
$guiExe = Join-Path $root 'src\Jiaolong.ControlCenter\bin\Release\net10.0-windows10.0.26100.0\win-x64\Jiaolong.ControlCenter.exe'
$rawExe = Join-Path $root 'tools\Xisura.ReadOnlyHost\bin\Release\net10.0-windows10.0.26100.0\win-x64\Xisura.ReadOnlyHost.exe'
$readState = Join-Path $evidence 'candidate-round1\Read-State.ps1'
$resultPath = Join-Path $evidence 'candidate-result.json'
$stopFile = Join-Path $evidence 'candidate-stop.marker'
if (Test-Path -LiteralPath $resultPath) { throw 'Trial result already exists.' }
if (Test-Path -LiteralPath $stopFile) { throw 'Stop marker already exists.' }
[IO.File]::Open($resultPath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::Read).Dispose()
$candidate = $null; $sampler = $null; $helper = $null; $stoppedInstalled = $false
$result = [ordered]@{ startedUtc = [DateTimeOffset]::UtcNow.ToString('O'); success = $false; serviceRestored = $false; phase = 'preflight'; rounds = @() }
function Save-Result { $result | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $resultPath -Encoding UTF8 }
function Read-State([string]$name) {
    $path = Join-Path $evidence $name
    if (Test-Path -LiteralPath $path) { throw "Snapshot already exists: $name" }
    $reader = Start-Process -FilePath (Get-Command pwsh.exe).Source -WindowStyle Hidden -PassThru -ArgumentList @('-NoProfile', '-File', ('"' + $readState + '"'), '-Output', ('"' + $path + '"')) -RedirectStandardOutput ($path + '.stdout.txt') -RedirectStandardError ($path + '.stderr.txt')
    if (-not $reader.WaitForExit(30000)) {
        # This owned child only reads IPC; it never creates a GUI or control session.
        if (-not $reader.HasExited) { $reader.Kill(); [void]$reader.WaitForExit(10000) }
        throw "Read-only IPC helper timed out: $name"
    }
    if ($reader.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $path)) { throw "Read-only IPC helper failed: $name" }
    return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
}
function Control-Key($state) {
    $c = $state.getDeviceState.controls
    return [ordered]@{ mode = $c.performanceMode; strongCooling = $c.strongCooling; quickSettings = $c.quickSettings;
        cpu = $c.cpuTuning; lighting = $c.keyboardLighting; core = $c.gpuVf.coreOffsetKhz; memory = $c.gpuVf.memoryOffsetKhz;
        vf = @($c.gpuVf.nodes | ForEach-Object offsetKhz) } | ConvertTo-Json -Depth 25 -Compress
}
try {
    if (@(Get-Process Jiaolong.ControlCenter,Xisura.ReadOnlyHost -ErrorAction SilentlyContinue).Count) { throw 'Existing GUI or sampler.' }
    $service = Get-Service JiaolongControlService
    if ($service.Status -ne 'Running') { throw 'Installed service was not running.' }
    $installed = Get-CimInstance Win32_Service -Filter "Name='JiaolongControlService'"
    $result.installedService = @{ path = $installed.PathName; processId = $installed.ProcessId; startMode = $installed.StartMode }
    $serviceDll = Join-Path (Split-Path $serviceExe) 'Jiaolong.Service.dll'
    $guiDll = Join-Path (Split-Path $guiExe) 'Jiaolong.ControlCenter.dll'
    $result.serviceSha256 = (Get-FileHash -LiteralPath $serviceDll -Algorithm SHA256).Hash
    $result.guiSha256 = (Get-FileHash -LiteralPath $guiDll -Algorithm SHA256).Hash
    if ($result.serviceSha256 -ne '4F9A54EEEF32914F45CFE585020CE7A31ECDA0CFD7BB483A9FF9AA8C96A24FC9' -or
        $result.guiSha256 -ne 'AED4F171CA6CB47F9C7EFF70B64FD8176658308A6209AD3460E8AD1899B52CC1') { throw 'Candidate hashes changed.' }
    $session = Get-Content -LiteralPath (Join-Path $journal 'client-control-session.json') -Raw | ConvertFrom-Json
    $execution = Get-Content -LiteralPath (Join-Path $journal 'control-execution.json') -Raw | ConvertFrom-Json
    if ($session.phase -ne 'Completed' -or @($execution.unresolved).Count -or
        @($execution.current.fields.PSObject.Properties).Count -or $execution.fanEcRecovery -or $execution.fanFirmwareRecovery -or
        $execution.current.cpuWriteBatch -or $execution.current.pendingStep) { throw 'Recovery authority is not idle.' }
    $before = Read-State 'candidate-before-installed.json'
    $gpu = $before.getDeviceState.controls.gpuVf
    if ($null -eq $gpu.coreOffsetKhz -or $null -eq $gpu.memoryOffsetKhz -or $gpu.coreOffsetKhz -ne 0 -or
        $gpu.memoryOffsetKhz -ne 0 -or @($gpu.nodes).Count -ne 127 -or @($gpu.nodes | Where-Object offsetKhz -ne 0).Count) {
        throw 'GPU baseline would require exit writes.'
    }
    $preferences = 'C:\Users\Administrator\AppData\Local\Jiaolong Control Center'
    $prefs = Get-Content -LiteralPath (Join-Path $preferences 'preferences.json') -Raw | ConvertFrom-Json
    if ($prefs.AdaptiveModeEnabled -or $prefs.PerformanceFollowPreset -or $prefs.GpuFollowPreset -or
        $prefs.FanFollowPreset -or $prefs.LightingFollowPreset -or $prefs.KeepChangesOnExit -or
        @(Get-ChildItem -LiteralPath (Join-Path $preferences 'exit-defaults') -File -ErrorAction SilentlyContinue).Count) {
        throw 'Active automation, follow, Keep or exit defaults.'
    }
    if ($before.getDeviceState.controls.strongCooling -or $before.getDeviceState.controls.adaptiveAutomation.enabled -or
        $null -eq $before.getDeviceState.controls.cpuTuning.advancedLimits.pptWatts) { throw 'Unsupported fresh baseline.' }
    $baselineKey = Control-Key $before
    $result.pptBefore = $before.getDeviceState.controls.cpuTuning.advancedLimits.pptWatts
    $result.phase = 'stoppingInstalled'; Save-Result
    $stoppedInstalled = $true
    Stop-Service JiaolongControlService
    (Get-Service JiaolongControlService).WaitForStatus('Stopped', [TimeSpan]::FromSeconds(20))
    if (Get-Process Jiaolong.Service -ErrorAction SilentlyContinue) { throw 'Another service process remains.' }
    $candidate = Start-Process -FilePath $serviceExe -WindowStyle Hidden -PassThru -ArgumentList @('--control-journal-root', ('"' + $journal + '"'), '--candidate-stop-file', ('"' + $stopFile + '"')) -RedirectStandardOutput (Join-Path $evidence 'candidate-stdout.txt') -RedirectStandardError (Join-Path $evidence 'candidate-stderr.txt')
    $result.candidatePid = $candidate.Id; $result.phase = 'candidateStarting'; Save-Result
    Start-Sleep -Seconds 3
    if ($candidate.HasExited) { throw "Candidate exited during startup: $($candidate.ExitCode)" }
    $candidateState = Read-State 'candidate-after-start.json'
    if ((Control-Key $candidateState) -cne $baselineKey) { throw 'Controls changed during service transition; no historical restore attempted.' }
    $sampler = Start-Process -FilePath $rawExe -WindowStyle Hidden -PassThru -ArgumentList @('--capture-smu-raw', ('"' + (Join-Path $evidence 'candidate-raw.ndjson') + '"'), '30') -RedirectStandardOutput (Join-Path $evidence 'candidate-raw-stdout.txt') -RedirectStandardError (Join-Path $evidence 'candidate-raw-stderr.txt')
    $result.samplerPid = $sampler.Id; $result.phase = 'guiRound1'; Save-Result
    foreach ($round in @('candidate-round1', 'candidate-round2')) {
        $result.phase = $round; Save-Result
        # Separate PowerShell processes avoid redefining the helper's native UI types.
        $helper = Start-Process -FilePath (Get-Command pwsh.exe).Source -WindowStyle Hidden -PassThru -ArgumentList @('-NoProfile', '-File', ('"' + (Join-Path $evidence "$round\Test-GpuDisplay.ps1") + '"'), '-Exe', ('"' + $guiExe + '"'))
        if (-not $helper.WaitForExit(45000)) { throw "GUI helper still running: $($helper.Id); leave recovery authority intact." }
        $trial = Get-Content -LiteralPath (Join-Path $evidence "$round\gui-result.json") -Raw | ConvertFrom-Json
        $result.rounds += $trial
        if (-not $trial.Success -or -not $trial.NormalExit -or $trial.OriginalKeyboardLayoutAfter -ne $trial.OriginalKeyboardLayout) { throw "GUI trial failed: $round" }
        $current = Read-State "$round-after.json"
        if ((Control-Key $current) -cne $baselineKey) { throw "Controls changed in $round; no historical restore attempted." }
    }
    $result.phase = 'samplerFinishing'; Save-Result
    if (-not $sampler.WaitForExit(45000) -or $sampler.ExitCode -ne 0) { throw 'Raw capture did not finish successfully.' }
    $result.rawCapturePassed = $true
    $result.success = $true
} catch { $result.error = $_.Exception.Message }
finally {
    try {
        try {
            if ($sampler -and -not $sampler.HasExited) {
                $result.samplerFinished = $sampler.WaitForExit(45000)
                if (-not $result.samplerFinished) { $result.success = $false }
            }
        } catch { $result.samplerCleanupError = $_.Exception.Message; $result.success = $false }
        $guiPresent = $true; $helperActive = $true
        try {
            $guiPresent = @(Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue).Count -gt 0
            $helperActive = $helper -and -not $helper.HasExited
            if ($helperActive) { $result.helperLeftRunning = $helper.Id; $result.success = $false }
            if ($candidate -and -not $candidate.HasExited -and -not $guiPresent -and -not $helperActive) {
                [IO.File]::WriteAllText($stopFile, 'normal candidate stop')
                $result.candidateStopped = $candidate.WaitForExit(45000)
                if ($result.candidateStopped) {
                    $result.candidateExitCode = $candidate.ExitCode
                    if ($candidate.ExitCode -ne 0) { $result.success = $false }
                }
            }
        } catch { $result.candidateCleanupError = $_.Exception.Message; $result.success = $false }
        try {
            $remainingServices = @(Get-Process Jiaolong.Service -ErrorAction SilentlyContinue)
            if ($stoppedInstalled -and -not $guiPresent -and -not $helperActive -and (-not $candidate -or $candidate.HasExited)) {
                if ((Get-Service JiaolongControlService).Status -ne 'Running') {
                    if ($remainingServices.Count) { throw 'Unexpected service process; do not start a competing backend.' }
                    Start-Service JiaolongControlService
                    (Get-Service JiaolongControlService).WaitForStatus('Running', [TimeSpan]::FromSeconds(20))
                }
                $result.serviceRestored = $true
                $after = Read-State 'candidate-after-installed-restore.json'
                $result.exactControlsPreserved = (Control-Key $after) -ceq $baselineKey
                if (-not $result.exactControlsPreserved) { $result.success = $false }
            }
        } catch { $result.restoreError = $_.Exception.Message; $result.success = $false }
        if ($candidate -and -not $candidate.HasExited) { $result.success = $false; $result.candidateLeftRunning = $true }
        if ($stoppedInstalled -and -not $result.serviceRestored) { $result.success = $false }
    } finally {
        $result.phase = 'finished'; $result.finishedUtc = [DateTimeOffset]::UtcNow.ToString('O')
        try { Save-Result }
        catch {
            $result.success = $false
            Write-Error -Message ('Cannot save trial result: ' + $_.Exception.Message) -ErrorAction Continue
        }
    }
}
if (-not $result.success) { exit 1 }
