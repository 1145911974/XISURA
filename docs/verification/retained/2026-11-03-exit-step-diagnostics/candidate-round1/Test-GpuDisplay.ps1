param([Parameter(Mandatory)][string]$Exe,[switch]$WindowMemory,[switch]$FitSizing)
$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
if($WindowMemory){$dir=(New-Item -ItemType Directory -Path "$PSScriptRoot\window-memory" -Force).FullName}
if($FitSizing){if(-not $WindowMemory){throw 'FitSizing requires WindowMemory'};$dir=(New-Item -ItemType Directory -Path "$PSScriptRoot\window-fit-sizing" -Force).FullName}
$report=[ordered]@{StartedAt=[DateTimeOffset]::Now.ToString('o');Success=$false;DirectHardwareCommandRequests=0}
Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes,System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class GpuDisplayNative {
 [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; }
 public delegate bool EnumProc(IntPtr hwnd,IntPtr parameter);
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc callback,IntPtr parameter);
 [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
 [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint thread);
 [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd,out Rect rect);
 [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
 [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd,int command);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr wParam,IntPtr lParam);
 [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")] public static extern IntPtr SendSimple(IntPtr hwnd,uint message,IntPtr wParam,IntPtr lParam,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")] public static extern IntPtr SendSizing(IntPtr hwnd,uint message,IntPtr wParam,ref Rect rect,uint flags,uint timeout,out IntPtr result);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string className,string title);
}
'@
function Find-Element($root,$property,$value){$root.FindFirst([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new($property,$value))}
function Wait-Element($root,$property,$value){$deadline=[DateTime]::UtcNow.AddSeconds(5);do{$element=Find-Element $root $property $value;if($element){return $element};Start-Sleep -Milliseconds 100}while([DateTime]::UtcNow -lt $deadline);throw "UI element timeout: $value"}
function Invoke-Element($element){if($null -eq $element){throw 'Expected UI element missing'};([Windows.Automation.InvokePattern]$element.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern)).Invoke()}
function Wait-ClientSize($hwnd,[int]$width,[int]$height){$deadline=[DateTime]::UtcNow.AddSeconds(5);do{$rect=[GpuDisplayNative+Rect]::new();[void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$rect);if([Math]::Abs($rect.Right-$width) -le 1 -and [Math]::Abs($rect.Bottom-$height) -le 1){return};Start-Sleep -Milliseconds 100}while([DateTime]::UtcNow -lt $deadline);throw "Client size mismatch: expected $width x $height; actual $($rect.Right) x $($rect.Bottom)"}
function Find-Window([int]$processId){
 $script:foundWindow=[IntPtr]::Zero
 $callback=[GpuDisplayNative+EnumProc]{param($h,$unused);[uint32]$owner=0;[void][GpuDisplayNative]::GetWindowThreadProcessId($h,[ref]$owner);if($owner -eq $processId){try{$e=[Windows.Automation.AutomationElement]::FromHandle($h);if($e.Current.Name -eq 'XISURA'){$script:foundWindow=$h;return $false}}catch{}};return $true}
 [void][GpuDisplayNative]::EnumWindows($callback,[IntPtr]::Zero)
 return $script:foundWindow
}
function Invoke-TrayMenuItem([int]$processId,[string]$name){
 $callback=[GpuDisplayNative]::FindWindowEx([IntPtr](-3),[IntPtr]::Zero,'Static','蛟龙控制中心托盘回调')
 [uint32]$owner=0;[void][GpuDisplayNative]::GetWindowThreadProcessId($callback,[ref]$owner)
 if($callback -eq [IntPtr]::Zero -or $owner -ne $processId){throw 'Candidate tray callback identity mismatch'}
 [void][GpuDisplayNative]::PostMessage($callback,0x8000,[IntPtr]::Zero,[IntPtr]0x007B)
 $exit=$null;$deadline=[DateTime]::UtcNow.AddSeconds(10)
 do{
  $windows=[Windows.Automation.AutomationElement]::RootElement.FindAll([Windows.Automation.TreeScope]::Children,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ProcessIdProperty,$processId))
  foreach($window in $windows){$exit=Find-Element $window ([Windows.Automation.AutomationElement]::NameProperty) $name;if($exit){break}}
  if(-not $exit){Start-Sleep -Milliseconds 200}
 }while(-not $exit -and [DateTime]::UtcNow -lt $deadline)
 Invoke-Element $exit
}
function Exit-Candidate([int]$processId){
 Invoke-TrayMenuItem $processId '退出'
 $deadline=[DateTime]::UtcNow.AddSeconds(30)
 do{Start-Sleep -Milliseconds 250;$running=Get-Process -Id $processId -ErrorAction SilentlyContinue}while($running -and [DateTime]::UtcNow -lt $deadline)
 if($running){throw 'Normal exit did not complete; candidate left running for recovery'}
}
$process=$null
$preferenceTouched=$false
try{
 if(Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue){throw 'Existing GUI; do not redirect or interfere'}
 if(@([Windows.Forms.Screen]::AllScreens|Where-Object {-not $_.Primary}).Count -eq 0){throw 'Secondary display unavailable'}
 & "$PSScriptRoot\Read-State.ps1" -Output "$dir\before-launch.json"
 $before=Get-Content -LiteralPath "$dir\before-launch.json" -Raw|ConvertFrom-Json
 $gpu=$before.getDeviceState.controls.gpuVf
 if($null -eq $gpu.coreOffsetKhz -or $null -eq $gpu.memoryOffsetKhz -or $gpu.coreOffsetKhz -ne 0 -or $gpu.memoryOffsetKhz -ne 0 -or @($gpu.nodes).Count -ne 127 -or @($gpu.nodes|Where-Object offsetKhz -ne 0).Count){throw 'GPU baseline requires writes at exit; display-only trial stopped'}
 $journal='C:\ProgramData\JiaolongControlCenter\control-journal-110'
 $session=Get-Content -LiteralPath "$journal\client-control-session.json" -Raw|ConvertFrom-Json
 if($session.phase -ne 'Completed'){throw 'Prior control session is not completed'}
 $preferences='C:\Users\Administrator\AppData\Local\Jiaolong Control Center'
 $prefs=Get-Content -LiteralPath "$preferences\preferences.json" -Raw|ConvertFrom-Json
 if($prefs.AdaptiveModeEnabled -or $prefs.PerformanceFollowPreset -or $prefs.GpuFollowPreset -or $prefs.FanFollowPreset -or $prefs.LightingFollowPreset -or $prefs.KeepChangesOnExit -or $before.getDeviceState.controls.adaptiveAutomation.enabled){throw 'Active automation, follow or Keep requires separate review'}
 if(@(Get-ChildItem -LiteralPath "$preferences\exit-defaults" -File -ErrorAction SilentlyContinue).Count){throw 'Device exit defaults require separate review'}
 $backup=New-Item -ItemType Directory -Path "$dir\preferences-before" -Force
 Get-ChildItem -LiteralPath $preferences -File|Where-Object {$_.Name -eq 'preferences.json' -or $_.Name -eq 'last-applied-controls.json' -or $_.Name -like 'control-presets-*.json'}|Copy-Item -Destination $backup.FullName
 $foreground=[GpuDisplayNative]::GetForegroundWindow();[uint32]$foregroundProcess=0
 $foregroundThread=[GpuDisplayNative]::GetWindowThreadProcessId($foreground,[ref]$foregroundProcess)
 $report.OriginalKeyboardLayout=[GpuDisplayNative]::GetKeyboardLayout($foregroundThread).ToInt64()
 $report.CandidateDllSha=(Get-FileHash -LiteralPath (Join-Path (Split-Path $Exe) 'Jiaolong.ControlCenter.dll') -Algorithm SHA256).Hash
 $process=Start-Process -FilePath $Exe -ArgumentList '--accept-secondary' -PassThru
 $report.ProcessId=$process.Id
 $hwnd=[IntPtr]::Zero;$deadline=[DateTime]::UtcNow.AddSeconds(30)
 do{Start-Sleep -Milliseconds 250;$hwnd=Find-Window $process.Id}while($hwnd -eq [IntPtr]::Zero -and [DateTime]::UtcNow -lt $deadline)
 if($hwnd -eq [IntPtr]::Zero){throw 'Candidate main window missing'}
 $actual=Get-Process -Id $process.Id
 if($actual.Path -ne $Exe){throw 'Candidate process path mismatch'}
 $report.ProcessPath=$actual.Path
 Invoke-TrayMenuItem $process.Id '打开客户端'
 Start-Sleep -Seconds 2
 [void][GpuDisplayNative]::SetThreadDpiAwarenessContext([IntPtr](-4))
 $root=[Windows.Automation.AutomationElement]::FromHandle($hwnd)
 $rect=$root.Current.BoundingRectangle
 $screen=[Windows.Forms.Screen]::FromPoint([Drawing.Point]::new([int]($rect.X+$rect.Width/2),[int]($rect.Y+$rect.Height/2)))
 $report.WindowRect=@($rect.X,$rect.Y,$rect.Width,$rect.Height);$report.Display=$screen.DeviceName
 if($screen.Primary){throw 'Candidate appeared on primary display'}
 if($WindowMemory){
  Invoke-Element (Find-Element $root ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'Nav.Settings')
  Start-Sleep -Milliseconds 500
  $toggle=Find-Element $root ([Windows.Automation.AutomationElement]::NameProperty) '记住窗口大小'
  if($null -eq $toggle){throw 'Remember window size toggle missing'}
  $pattern=[Windows.Automation.TogglePattern]$toggle.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
  if($pattern.Current.ToggleState -ne [Windows.Automation.ToggleState]::Off){throw 'Remember baseline changed'}
  $preferenceTouched=$true;$pattern.Toggle();Start-Sleep -Milliseconds 500
  $outer=[GpuDisplayNative+Rect]::new();$client=[GpuDisplayNative+Rect]::new()
  [void][GpuDisplayNative]::GetWindowRect($hwnd,[ref]$outer);[void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$client)
  $dpi=[GpuDisplayNative]::GetDpiForWindow($hwnd)
  $report.InitialClientDip=@(($client.Right*96/$dpi),($client.Bottom*96/$dpi))
  $width=[int][Math]::Round(1280*$dpi/96)+($outer.Right-$outer.Left-$client.Right)
  $height=[int][Math]::Round(800*$dpi/96)+($outer.Bottom-$outer.Top-$client.Bottom)
  if(-not [GpuDisplayNative]::SetWindowPos($hwnd,[IntPtr]::Zero,0,0,$width,$height,0x16)){throw 'Window resize failed'}
  Start-Sleep -Seconds 1
  [void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$client)
  $report.ResizedClient=@($client.Right,$client.Bottom);$report.ResizeDpi=$dpi
  $expectedWidthDip=1280;$expectedHeightDip=800
  if($FitSizing){
   [void][GpuDisplayNative]::PostMessage($hwnd,0x0112,[IntPtr]0xF030,[IntPtr]::Zero);Start-Sleep -Milliseconds 500
   [void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$client);$report.FittedClient=@($client.Right,$client.Bottom)
   if($client.Right -le 1280 -or $client.Bottom -le 800){throw 'Fit did not enlarge the client'}
   [void][GpuDisplayNative]::PostMessage($hwnd,0x0112,[IntPtr]0xF030,[IntPtr]::Zero)
   Wait-ClientSize $hwnd 1280 800;$report.FitRestorePassed=$true
   [void][GpuDisplayNative]::PostMessage($hwnd,0x0112,[IntPtr]0xF030,[IntPtr]::Zero);Start-Sleep -Milliseconds 500
   $result=[IntPtr]::Zero
   if([GpuDisplayNative]::SendSimple($hwnd,0x0231,[IntPtr]::Zero,[IntPtr]::Zero,2,3000,[ref]$result) -eq [IntPtr]::Zero){throw 'Sizing enter timeout'}
   if([GpuDisplayNative]::SendSimple($hwnd,0x0232,[IntPtr]::Zero,[IntPtr]::Zero,2,3000,[ref]$result) -eq [IntPtr]::Zero){throw 'Sizing cancel timeout'}
   [void][GpuDisplayNative]::PostMessage($hwnd,0x0112,[IntPtr]0xF030,[IntPtr]::Zero)
   Wait-ClientSize $hwnd 1280 800;$report.CancelledSizingKeptFitCache=$true
   [void][GpuDisplayNative]::PostMessage($hwnd,0x0112,[IntPtr]0xF030,[IntPtr]::Zero);Start-Sleep -Milliseconds 500
   [void][GpuDisplayNative]::GetWindowRect($hwnd,[ref]$outer);[void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$client)
   $proposed=[GpuDisplayNative+Rect]::new();$proposed.Left=$outer.Left;$proposed.Top=$outer.Top
   $proposed.Right=$outer.Left+1360+($outer.Right-$outer.Left-$client.Right)
   $proposed.Bottom=$outer.Top+850+($outer.Bottom-$outer.Top-$client.Bottom)
   if([GpuDisplayNative]::SendSimple($hwnd,0x0231,[IntPtr]::Zero,[IntPtr]::Zero,2,3000,[ref]$result) -eq [IntPtr]::Zero){throw 'Native sizing enter timeout'}
   if([GpuDisplayNative]::SendSizing($hwnd,0x0214,[IntPtr]8,[ref]$proposed,2,3000,[ref]$result) -eq [IntPtr]::Zero -or $result.ToInt64() -ne 1){throw 'Native sizing callback did not accept the rectangle'}
   if(-not [GpuDisplayNative]::SetWindowPos($hwnd,[IntPtr]::Zero,0,0,($proposed.Right-$proposed.Left),($proposed.Bottom-$proposed.Top),0x16)){throw 'Native constrained resize failed'}
   if([GpuDisplayNative]::SendSimple($hwnd,0x0232,[IntPtr]::Zero,[IntPtr]::Zero,2,3000,[ref]$result) -eq [IntPtr]::Zero){throw 'Native sizing exit timeout'}
   Wait-ClientSize $hwnd 1360 850;$report.NativeSizingAfterFit=$true
   $expectedWidthDip=1360;$expectedHeightDip=850
  }
 }else{
  Invoke-Element (Find-Element $root ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'Nav.Gpu')
  Start-Sleep -Seconds 3
  $texts=$root.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Text))
  $report.PowerCeilingTexts=@($texts|ForEach-Object {$_.Current.Name}|Where-Object {$_ -match '最高.*W|当前上限.*W|驱动上限.*W'})
  if(-not ($report.PowerCeilingTexts -match '最高 140 W')){throw 'GPU power ceiling text did not show the real maximum'}
 }
 [void][GpuDisplayNative]::PostMessage($hwnd,0x0010,[IntPtr]::Zero,[IntPtr]::Zero)
 Start-Sleep -Seconds 1
 $report.CloseHidesToTray=-not [GpuDisplayNative]::IsWindowVisible($hwnd)
 if(-not $report.CloseHidesToTray){throw 'WM_CLOSE did not hide to tray'}
 Exit-Candidate $process.Id
 $report.NormalExit=$true
 if($WindowMemory){
  $saved=Get-Content -LiteralPath "$preferences\preferences.json" -Raw|ConvertFrom-Json
  $report.SavedRemember=$saved.RememberWindowSize;$report.SavedDip=@($saved.WindowWidthDip,$saved.WindowHeightDip)
  if(-not $saved.RememberWindowSize -or [Math]::Abs($saved.WindowWidthDip-$expectedWidthDip) -gt 1 -or [Math]::Abs($saved.WindowHeightDip-$expectedHeightDip) -gt 1){throw 'Remembered size differs from requested DIP'}
  $process=Start-Process -FilePath $Exe -ArgumentList '--accept-secondary' -PassThru
  $report.ReopenedProcessId=$process.Id;$hwnd=[IntPtr]::Zero;$deadline=[DateTime]::UtcNow.AddSeconds(25)
  do{Start-Sleep -Milliseconds 250;$hwnd=Find-Window $process.Id}while($hwnd -eq [IntPtr]::Zero -and [DateTime]::UtcNow -lt $deadline)
  if($hwnd -eq [IntPtr]::Zero){throw 'Reopened candidate window missing'}
  Invoke-TrayMenuItem $process.Id '打开客户端';Start-Sleep -Seconds 1
  [void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$client);$dpi=[GpuDisplayNative]::GetDpiForWindow($hwnd)
  $report.ReopenedDip=@(($client.Right*96/$dpi),($client.Bottom*96/$dpi))
  if([Math]::Abs($report.ReopenedDip[0]-$expectedWidthDip) -gt 1 -or [Math]::Abs($report.ReopenedDip[1]-$expectedHeightDip) -gt 1){throw 'New process did not restore window size'}
  $root=[Windows.Automation.AutomationElement]::FromHandle($hwnd)
  Invoke-Element (Find-Element $root ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'Nav.Settings')
  $toggle=Wait-Element $root ([Windows.Automation.AutomationElement]::NameProperty) '记住窗口大小'
  $pattern=[Windows.Automation.TogglePattern]$toggle.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
  if($pattern.Current.ToggleState -ne [Windows.Automation.ToggleState]::On){throw 'Reopened remember toggle is not on'}
  $pattern.Toggle();Start-Sleep -Milliseconds 300
  Exit-Candidate $process.Id;$report.ReopenedNormalExit=$true
  $disabled=Get-Content -LiteralPath "$preferences\preferences.json" -Raw|ConvertFrom-Json
  if($disabled.RememberWindowSize){throw 'Remember toggle did not persist off'}
  $process=Start-Process -FilePath $Exe -ArgumentList '--accept-secondary' -PassThru
  $report.DisabledReopenedProcessId=$process.Id;$hwnd=[IntPtr]::Zero;$deadline=[DateTime]::UtcNow.AddSeconds(25)
  do{Start-Sleep -Milliseconds 250;$hwnd=Find-Window $process.Id}while($hwnd -eq [IntPtr]::Zero -and [DateTime]::UtcNow -lt $deadline)
  if($hwnd -eq [IntPtr]::Zero){throw 'Disabled remember candidate window missing'}
  Invoke-TrayMenuItem $process.Id '打开客户端';Start-Sleep -Seconds 1
  [void][GpuDisplayNative]::GetClientRect($hwnd,[ref]$client);$dpi=[GpuDisplayNative]::GetDpiForWindow($hwnd)
  $report.DisabledReopenedDip=@(($client.Right*96/$dpi),($client.Bottom*96/$dpi))
  if([Math]::Abs($report.DisabledReopenedDip[0]-$report.InitialClientDip[0]) -gt 1 -or [Math]::Abs($report.DisabledReopenedDip[1]-$report.InitialClientDip[1]) -gt 1){throw 'Disabled remember did not use original automatic size'}
  Exit-Candidate $process.Id;$report.DisabledReopenedNormalExit=$true
 }
 & "$PSScriptRoot\Read-State.ps1" -Output "$dir\after-exit.json"
 $after=Get-Content -LiteralPath "$dir\after-exit.json" -Raw|ConvertFrom-Json
 $report.ControlsUnchanged=($before.getDeviceState.controls.cpuTuning|ConvertTo-Json -Depth 15 -Compress) -eq ($after.getDeviceState.controls.cpuTuning|ConvertTo-Json -Depth 15 -Compress)
 $report.GpuOffsetsUnchanged=$after.getDeviceState.controls.gpuVf.coreOffsetKhz -eq 0 -and $after.getDeviceState.controls.gpuVf.memoryOffsetKhz -eq 0 -and @($after.getDeviceState.controls.gpuVf.nodes|Where-Object offsetKhz -ne 0).Count -eq 0
 $report.OriginalKeyboardLayoutAfter=[GpuDisplayNative]::GetKeyboardLayout($foregroundThread).ToInt64()
 $report.Success=$report.ControlsUnchanged -and $report.GpuOffsetsUnchanged
}catch{$report.Error=$_|Out-String}finally{
 if($process -and (Get-Process -Id $process.Id -ErrorAction SilentlyContinue)){try{Exit-Candidate $process.Id;$report.CleanupNormalExit=$true}catch{$report.CleanupError=$_|Out-String}}
 if($preferenceTouched -and -not (Get-Process Jiaolong.ControlCenter -ErrorAction SilentlyContinue)){
  try{
   $path="$preferences\preferences.json";$hash=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
   $current=Get-Content -LiteralPath $path -Raw|ConvertFrom-Json
   $original=Get-Content -LiteralPath "$dir\preferences-before\preferences.json" -Raw|ConvertFrom-Json
   foreach($key in @('RememberWindowSize','WindowWidthDip','WindowHeightDip')){$current.$key=$original.$key}
   if(($current|ConvertTo-Json -Depth 30 -Compress) -ne ($original|ConvertTo-Json -Depth 30 -Compress)){throw 'Concurrent preference changes; original file not restored'}
   if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $hash){throw 'Preference changed during cleanup'}
   Copy-Item -LiteralPath "$dir\preferences-before\preferences.json" -Destination $path
   $report.PreferencesRestored=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath "$dir\preferences-before\preferences.json" -Algorithm SHA256).Hash
  }catch{$report.PreferenceCleanupError=$_|Out-String;$report.Success=$false}
 }
 if($WindowMemory -and -not $report.PreferencesRestored){$report.Success=$false}
 $report.FinishedAt=[DateTimeOffset]::Now.ToString('o')
 $report|ConvertTo-Json -Depth 10|Set-Content -LiteralPath "$dir\gui-result.json" -Encoding utf8
}
