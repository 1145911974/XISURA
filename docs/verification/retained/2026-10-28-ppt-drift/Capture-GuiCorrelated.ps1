$ErrorActionPreference='Stop'
$root='C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$dir=Join-Path $root 'docs\verification\retained\2026-10-28-ppt-drift'
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp';$env:TMP=$env:TEMP
try{
 if(Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue){throw 'GUI present'}
 $exe=Join-Path $root 'tools\Xisura.ReadOnlyHost\bin\Release\net10.0-windows10.0.26100.0\win-x64\Xisura.ReadOnlyHost.exe'
 $sampler=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList @('--capture-smu-raw',('"'+"$dir\raw-gui-correlated.ndjson"+'"'),'30') -RedirectStandardOutput "$dir\raw-gui-output.txt" -RedirectStandardError "$dir\raw-gui-error.txt" -PassThru
 Start-Sleep -Seconds 2
 & "$dir\gui-correlated\Test-GpuDisplay.ps1" -Exe "$root\src\Jiaolong.ControlCenter\bin\Release\net10.0-windows10.0.26100.0\win-x64\Jiaolong.ControlCenter.exe" -WindowMemory -FitSizing
 if(-not $sampler.WaitForExit(45000)){throw 'Sampler timeout'}
 $sampler.Refresh()
 if($sampler.ExitCode -ne 0){throw "Sampler exit $($sampler.ExitCode)"}
 @{Completed=$true;At=[DateTimeOffset]::Now.ToString('o');SamplerExit=$sampler.ExitCode}|ConvertTo-Json|Set-Content "$dir\gui-correlated-run.json" -Encoding UTF8
}catch{
 @{Completed=$false;At=[DateTimeOffset]::Now.ToString('o');Error=$_.Exception.Message}|ConvertTo-Json|Set-Content "$dir\gui-correlated-run.json" -Encoding UTF8
 throw
}