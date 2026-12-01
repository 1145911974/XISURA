param([int]$Samples=12)
$ErrorActionPreference='Stop'
if($Samples -lt 1 -or $Samples -gt 20){throw 'Bounded sample count required'}
$dir=(New-Item -ItemType Directory -Path "$PSScriptRoot\ppt-series" -Force).FullName
$result=@()
for($i=0;$i -lt $Samples;$i++){
 if(Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue){throw 'GUI appeared; do not attribute observations to GUI absence'}
 $output=Join-Path $dir ('sample-{0:d2}.json' -f $i)
 if(Test-Path -LiteralPath $output){throw 'Existing evidence; do not overwrite'}
 & "$PSScriptRoot\Read-State.ps1" -Output $output
 $r=Get-Content -LiteralPath $output -Raw|ConvertFrom-Json
 $t=$r.getDeviceState.telemetry;$c=$r.getDeviceState.controls
 $result+=[pscustomobject]@{Sample=$i;Captured=$r.CapturedAt;PptWatts=$c.cpuTuning.advancedLimits.pptWatts;Native=$c.performanceMode;Ac=$t.acPowerConnected;CpuTemperatureC=$t.cpuTemperatureC;CpuPowerWatts=$t.cpuPowerWatts;CpuUsagePercent=$t.cpuUsagePercent;Epoch=$c.executionState.hardwareEpoch;Generation=$c.executionState.generation}
 if($i+1 -lt $Samples){Start-Sleep -Milliseconds 1000}
}
$result|ConvertTo-Json -Depth 5|Set-Content -LiteralPath "$dir\summary.json" -Encoding utf8
