$ErrorActionPreference='Stop'
$dir='C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\docs\verification\retained\2026-10-28-ppt-drift'
$start=[datetime]'2026-10-28 16:40:00';$end=[datetime]'2026-10-28 16:46:00'
$events=@()
foreach($provider in @('Microsoft-Windows-UserModePowerService','Microsoft-Windows-Kernel-Power','Service Control Manager')){
 try{$events+=@(Get-WinEvent -FilterHashtable @{LogName='System';ProviderName=$provider;StartTime=$start;EndTime=$end} -ErrorAction Stop|Select-Object TimeCreated,ProviderName,Id,Message)}catch{if($_.FullyQualifiedErrorId -notlike 'NoMatchingEventsFound*'){throw}}
}
$service=Get-CimInstance Win32_Service -Filter "Name='JiaolongControlService'"|Select-Object Name,State,ProcessId,PathName
$processes=Get-CimInstance Win32_Process|Where-Object {$_.Name -match 'Jiaolong|AMD|Ryzen|Mech|Tong|ControlCenter|Predator|Aatu|Uxtu|Dragon|ASUS|Lenovo|Throttl|LHM|HWiNFO|Afterburner'}|Select-Object Name,ProcessId,ParentProcessId,ExecutablePath,CreationDate
$drivers=Get-CimInstance Win32_SystemDriver|Where-Object {$_.Name -match 'amdpmf|amdfendr|ryzen|amd3d|amdppm'}|Select-Object Name,State,PathName
$tasks=@(Get-ScheduledTask|Get-ScheduledTaskInfo|Where-Object {$_.LastRunTime -ge $start -and $_.LastRunTime -le $end}|Select-Object TaskName,TaskPath,LastRunTime,LastTaskResult)
$journal='C:\ProgramData\JiaolongControlCenter\control-journal-110'
$session=Get-Content "$journal\client-control-session.json" -Raw|ConvertFrom-Json
$recovery=Get-Content "$journal\client-session-recovery.json" -Raw|ConvertFrom-Json
$hashes=@()
$serviceDir=Split-Path (($service.PathName -replace '^"([^\"]+)".*$','$1'))
foreach($p in @((Join-Path $serviceDir 'LibreHardwareMonitorLib.dll'),"C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108\tools\Xisura.ReadOnlyHost\bin\Release\net10.0-windows10.0.26100.0\win-x64\LibreHardwareMonitorLib.dll")){
 if(Test-Path -LiteralPath $p){$hashes+=Get-FileHash -LiteralPath $p -Algorithm SHA256|Select-Object Path,Hash}
}
@{CapturedAt=[DateTimeOffset]::Now.ToString('o');Events=$events;Service=$service;Processes=$processes;Drivers=$drivers;ScheduledTasks=$tasks;LhmHashes=$hashes;Session=$session;Recovery=$recovery}|ConvertTo-Json -Depth 100|Set-Content "$dir\system-context.json" -Encoding UTF8