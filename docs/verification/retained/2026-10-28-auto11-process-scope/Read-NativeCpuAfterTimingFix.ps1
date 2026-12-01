$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$dll = Join-Path $root 'src\Jiaolong.Service\bin\Release\net10.0-windows10.0.26100.0\win-x64\Jiaolong.Service.dll'
$assembly = [Reflection.Assembly]::LoadFrom($dll)
$type = $assembly.GetType('Jiaolong.Service.Home.AdaptiveProcessCpuReader', $true)
$reader = [Activator]::CreateInstance($type, @($null, $null, $null))
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$process = [Diagnostics.Process]::GetCurrentProcess()
$exe = [IO.Path]::GetFileName($process.MainModule.FileName)
$samples = [Collections.Generic.List[object]]::new()
try {
    for ($i = 0; $i -lt 5; $i++) {
        $started = [datetimeoffset]::Now
        $percent = $reader.Read($exe, $sid, $process.SessionId, 'post-timing-fix-native-query-only')
        $samples.Add([ordered]@{ At=$started.ToString('o'); Percent=$percent; CompletedAt=[datetimeoffset]::Now.ToString('o') })
        if ($i -lt 4) { Start-Sleep -Milliseconds 1000 }
    }
    $scopeReset = $reader.Read($exe, $sid, $process.SessionId, 'new-scope')
    $invalid = $reader.Read($exe, $sid, -1, 'invalid-session')
    $known = @($samples | Where-Object { $null -ne $_.Percent })
    $result = [ordered]@{
        CollectedAt=[datetimeoffset]::Now.ToString('o'); ServiceDllSha256=(Get-FileHash $dll -Algorithm SHA256).Hash
        ProcessId=$process.Id; Executable=$exe; Samples=$samples; KnownSamples=$known.Count
        ScopeResetUnknown=($null -eq $scopeReset); InvalidSessionUnknown=($null -eq $invalid)
        NoWorkloadStarted=$true; HardwareProvidersCreated=0; GuiLaunches=0
        Passed=($null -eq $samples[0].Percent -and $known.Count -eq 4 -and
            @($known | Where-Object { $_.Percent -lt 0 -or $_.Percent -gt 100 }).Count -eq 0 -and
            $null -eq $scopeReset -and $null -eq $invalid)
    }
    $result | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'native-cpu-after-timing-fix.json') -Encoding utf8
    if (-not $result.Passed) { exit 1 }
} finally { $process.Dispose() }
