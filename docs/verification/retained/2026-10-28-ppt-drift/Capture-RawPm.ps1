$ErrorActionPreference='Stop'
$root='C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$dir=Join-Path $root 'docs\verification\retained\2026-10-28-ppt-drift'
$env:TEMP='C:\Users\Administrator\AppData\Local\Temp'
$env:TMP=$env:TEMP
try {
 if(Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue){throw 'GUI present'}
 & "$root\docs\verification\retained\2026-10-28-direct-gui\Read-State.ps1" -Output "$dir\raw-before-ipc.json"
 $exe=Join-Path $root 'tools\Xisura.ReadOnlyHost\bin\Release\net10.0-windows10.0.26100.0\win-x64\Xisura.ReadOnlyHost.exe'
 & $exe --capture-smu-raw "$dir\raw-no-gui.ndjson" 15 *> "$dir\raw-host-output.txt"
 if($LASTEXITCODE -ne 0){throw "Raw host exit $LASTEXITCODE"}
 & "$root\docs\verification\retained\2026-10-28-direct-gui\Read-State.ps1" -Output "$dir\raw-after-ipc.json"
 @{Completed=$true;At=[DateTimeOffset]::Now.ToString('o');GuiAbsent=(-not [bool](Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue))}|ConvertTo-Json|Set-Content "$dir\raw-run-result.json" -Encoding UTF8
} catch {
 @{Completed=$false;At=[DateTimeOffset]::Now.ToString('o');Error=$_.Exception.Message}|ConvertTo-Json|Set-Content "$dir\raw-run-result.json" -Encoding UTF8
 throw
}