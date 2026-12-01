$ErrorActionPreference='Stop'
$root='C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$dir=Join-Path $root 'docs\verification\retained\2026-10-28-startup-migration'
$installed='C:\Program Files\Jiaolong Control Center\Jiaolong.ControlCenter.exe'
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$name='XISURA Startup '+$sid
$runPath='Software\Microsoft\Windows\CurrentVersion\Run'
$approvedPath='Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run'
$valueName='JiaolongControlCenter'
$events=[Collections.Generic.List[object]]::new()
$expectedRun=$null;$expectedApproved=$null;$expectedTaskXml=$null;$seeded=$false
function Read-Value($path){
 $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($path)
 try{if($key -and $key.GetValueNames() -contains $valueName){return [ordered]@{Kind=$key.GetValueKind($valueName).ToString();Value=$key.GetValue($valueName,$null,[Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)}};return $null}finally{if($key){$key.Dispose()}}
}
function Same($a,$b){return ($a|ConvertTo-Json -Depth 8 -Compress) -eq ($b|ConvertTo-Json -Depth 8 -Compress)}
function Read-Task(){try{$task=$folder.GetTask($name);try{return [ordered]@{Xml=[string]$task.Xml;Enabled=[bool]$task.Enabled;State=[int]$task.State;LastRunTime=$task.LastRunTime;LastTaskResult=$task.LastTaskResult}}finally{[void][Runtime.InteropServices.Marshal]::ReleaseComObject($task)}}catch{if($_.Exception.HResult -eq -2147024894){return $null};throw}}
function Record($stage){$events.Add([ordered]@{Stage=$stage;At=[DateTimeOffset]::Now.ToString('o');Run=(Read-Value $runPath);Approved=(Read-Value $approvedPath);Task=(Read-Task)})}
function Remove-OwnedValue($path,$expected){
 $current=Read-Value $path
 if(-not (Same $current $expected)){throw "Concurrent registry change at $path; left untouched"}
 if($null -ne $current){$key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($path,$true);try{$key.DeleteValue($valueName,$false)}finally{$key.Dispose()}}
}
$scheduler=New-Object -ComObject Schedule.Service;$folder=$null
$result=[ordered]@{StartedAt=[DateTimeOffset]::Now.ToString('o');Passed=$false;TaskRunInvocations=0;GuiLaunches=0;Events=$events}
try{
 $scheduler.Connect();$folder=$scheduler.GetFolder('\')
 Record 'fresh-original'
 if($null -ne (Read-Task) -or $null -ne (Read-Value $runPath) -or $null -ne (Read-Value $approvedPath)){throw 'Original registration not empty; no mutation authorized by this fixture'}
 if(-not(Test-Path -LiteralPath $installed)){throw 'Installed executable missing'}
 $dll=Join-Path $root 'src\Jiaolong.ControlCenter\bin\Release\net10.0-windows10.0.26100.0\win-x64\Jiaolong.ControlCenter.dll'
 $assembly=[Reflection.Assembly]::LoadFrom($dll)
 $service=[Activator]::CreateInstance($assembly.GetType('Jiaolong_ControlCenter.Services.StartupRegistrationService',$true))
 $result.DllSha=(Get-FileHash -LiteralPath $dll).Hash
 if($service.IsEnabled){throw 'Product baseline is unexpectedly enabled'}
 $raw='"%ProgramFiles%\Jiaolong Control Center\Jiaolong.ControlCenter.exe"'
 $expectedRun=[ordered]@{Kind='ExpandString';Value=$raw}
 $expectedApproved=[ordered]@{Kind='Binary';Value=[byte[]](3,0,0,0,0,0,0,0,0,0,0,0)}
 $seeded=$true
 $key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($runPath,$true);try{$key.SetValue($valueName,$raw,[Microsoft.Win32.RegistryValueKind]::ExpandString)}finally{$key.Dispose()}
 $key=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($approvedPath,$true);try{$key.SetValue($valueName,$expectedApproved.Value,[Microsoft.Win32.RegistryValueKind]::Binary)}finally{$key.Dispose()}
 if(-not(Same (Read-Value $runPath) $expectedRun) -or -not(Same (Read-Value $approvedPath) $expectedApproved)){throw 'Seed readback mismatch'}
 Record 'disabled-legacy'
 if($service.IsEnabled){throw 'Disabled legacy Run was treated as enabled'}
 $expectedApproved=[ordered]@{Kind='Binary';Value=[byte[]](2,0,0,0,0,0,0,0,0,0,0,0)}
 $key=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($approvedPath,$true);try{$key.SetValue($valueName,$expectedApproved.Value,[Microsoft.Win32.RegistryValueKind]::Binary)}finally{$key.Dispose()}
 if(-not $service.IsEnabled){throw 'Enabled legacy Run was not detected'}
 Record 'enabled-legacy'
 $service.Enable($installed)
 $task=Read-Task
 if($null -eq $task){throw 'Migration task missing'}
 $expectedTaskXml=$task.Xml;$expectedRun=$null
 Record 'migrated-task-before-check'
 [xml]$xml=$task.Xml;$ns=[Xml.XmlNamespaceManager]::new($xml.NameTable);$ns.AddNamespace('t','http://schemas.microsoft.com/windows/2004/02/mit/task')
 $triggerUser=$xml.SelectSingleNode('//t:LogonTrigger/t:UserId',$ns).InnerText
 $triggerSid=if($triggerUser -match '^S-1-'){$triggerUser}else{[Security.Principal.NTAccount]::new($triggerUser).Translate([Security.Principal.SecurityIdentifier]).Value}
 if($xml.SelectSingleNode('//t:Exec/t:Command',$ns).InnerText -ne $installed -or
    $xml.SelectSingleNode('//t:Principal/t:UserId',$ns).InnerText -ne $sid -or
    $triggerSid -ne $sid -or
    $xml.SelectSingleNode('//t:Principal/t:LogonType',$ns).InnerText -ne 'InteractiveToken' -or
    $xml.SelectSingleNode('//t:Principal/t:RunLevel',$ns).InnerText -ne 'HighestAvailable' -or
    -not $task.Enabled -or $task.State -eq 4 -or $task.LastRunTime.Year -gt 2000 -or
    $null -ne (Read-Value $runPath) -or -not(Same (Read-Value $approvedPath) $expectedApproved) -or -not $service.IsEnabled){throw 'Migration readback mismatch or unexpected task execution'}
 Record 'migrated-task'
 if((Read-Task).Xml -ne $expectedTaskXml){throw 'Concurrent task change before Disable'}
 $service.Disable()
 $expectedTaskXml=$null
 if($null -ne (Read-Task) -or $null -ne (Read-Value $runPath) -or -not(Same (Read-Value $approvedPath) $expectedApproved) -or $service.IsEnabled){throw 'Disable readback mismatch'}
 Record 'disabled-task'
 $result.Passed=$true
}catch{$result.Error=$_|Out-String}finally{
 try{
  if($seeded){
   $task=Read-Task
   if($task){if($null -eq $expectedTaskXml -or $task.Xml -ne $expectedTaskXml -or $task.State -eq 4){throw 'Unknown/changed/running task; cleanup stopped'};$folder.DeleteTask($name,0)}
   Remove-OwnedValue $runPath $expectedRun
   Remove-OwnedValue $approvedPath $expectedApproved
  }
  Record 'after-cleanup'
  $result.OriginalRestored=($null -eq (Read-Task) -and $null -eq (Read-Value $runPath) -and $null -eq (Read-Value $approvedPath))
 }catch{$result.CleanupError=$_|Out-String;$result.OriginalRestored=$false;$result.Passed=$false}
 if(-not $result.OriginalRestored){$result.Passed=$false}
 $result.FinishedAt=[DateTimeOffset]::Now.ToString('o')
 $result|ConvertTo-Json -Depth 15|Set-Content (Join-Path $dir 'live-migration-sid-resolved-result.json') -Encoding UTF8
 if($folder){[void][Runtime.InteropServices.Marshal]::ReleaseComObject($folder)}
 [void][Runtime.InteropServices.Marshal]::ReleaseComObject($scheduler)
}