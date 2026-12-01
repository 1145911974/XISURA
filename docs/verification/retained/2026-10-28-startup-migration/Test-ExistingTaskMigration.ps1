$ErrorActionPreference = 'Stop'
$root = 'C:\Users\Administrator\Documents\ChatGPT\蛟龙\.worktrees\release108'
$dll = Join-Path $root 'src\Jiaolong.ControlCenter\bin\Release\net10.0-windows10.0.26100.0\win-x64\Jiaolong.ControlCenter.dll'
$installed = 'C:\Program Files\Jiaolong Control Center\Jiaolong.ControlCenter.exe'
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$name = "XISURA Startup $sid"
$valueName = 'JiaolongControlCenter'
$paths = @('Software\Microsoft\Windows\CurrentVersion\Run', 'Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run')
$events = [Collections.Generic.List[object]]::new()
$expectedXml = $null
$scheduler = New-Object -ComObject Schedule.Service
$folder = $null
$result = [ordered]@{ StartedAt=(Get-Date).ToString('o'); Passed=$false; TaskRunInvocations=0; GuiLaunches=0; Events=$events }
function Read-Task {
    try {
        $task = $folder.GetTask($name)
        $definition = $null; $triggers = $null; $trigger = $null
        try {
            $definition = $task.Definition
            $triggers = $definition.Triggers
            $trigger = $triggers.Item(1)
            return [ordered]@{ Xml=[string]$task.Xml; Enabled=[bool]$task.Enabled; State=[int]$task.State; LastRunTime=$task.LastRunTime; TriggerEnabled=[bool]$trigger.Enabled; TriggerDelay=[string]$trigger.Delay }
        }
        finally {
            foreach ($item in @($trigger, $triggers, $definition, $task)) { if ($item) { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($item) } }
        }
    } catch { if ($_.Exception.HResult -eq -2147024894) { return $null }; throw }
}
function Assert-RegistryAbsent {
    foreach ($path in $paths) {
        $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($path)
        try { if ($key -and $key.GetValueNames() -contains $valueName) { throw "Registration changed at $path; untouched" } }
        finally { if ($key) { $key.Dispose() } }
    }
}
function Record($stage) { $events.Add([ordered]@{ Stage=$stage; At=(Get-Date).ToString('o'); Task=(Read-Task) }) }
function Assert-Unrun($task) {
    if ($null -eq $task -or $task.State -eq 4 -or $task.LastRunTime.Year -gt 2000) { throw 'Task unexpectedly missing or executed' }
}
function Assert-Migrated($task) {
    Assert-Unrun $task
    [xml]$xml = $task.Xml
    $ns = [Xml.XmlNamespaceManager]::new($xml.NameTable)
    $ns.AddNamespace('t', 'http://schemas.microsoft.com/windows/2004/02/mit/task')
    $triggerUser = $xml.SelectSingleNode('//t:LogonTrigger/t:UserId', $ns).InnerText
    $triggerSid = if ($triggerUser -match '^S-1-') { $triggerUser } else { [Security.Principal.NTAccount]::new($triggerUser).Translate([Security.Principal.SecurityIdentifier]).Value }
    if (-not $task.Enabled -or -not $service.IsEnabled -or
        $xml.SelectSingleNode('//t:Exec/t:Command', $ns).InnerText -ne $installed -or
        $xml.SelectSingleNode('//t:Exec/t:WorkingDirectory', $ns).InnerText -ne (Split-Path $installed) -or
        $xml.SelectSingleNode('//t:Principal/t:UserId', $ns).InnerText -ne $sid -or
        $triggerSid -ne $sid -or -not $task.TriggerEnabled -or $task.TriggerDelay -notin @('', 'PT0S') -or
        $xml.SelectSingleNode('//t:Principal/t:RunLevel', $ns).InnerText -ne 'HighestAvailable' -or
        $xml.SelectSingleNode('//t:Principal/t:LogonType', $ns).InnerText -ne 'InteractiveToken' -or
        $xml.SelectSingleNode('//t:LogonTrigger/t:Delay', $ns) -or $xml.SelectSingleNode('//t:Exec/t:Arguments', $ns)) {
        throw 'Existing task migration mismatch'
    }
    Assert-RegistryAbsent
}
try {
    $scheduler.Connect()
    $folder = $scheduler.GetFolder('\')
    Assert-RegistryAbsent
    if ((Read-Task) -or @(Get-Process -Name Jiaolong.ControlCenter -ErrorAction SilentlyContinue).Count) { throw 'Task or GUI already exists; fixture stopped before mutation' }
    $result.CandidateSha256 = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
    $assembly = [Reflection.Assembly]::LoadFrom($dll)
    $type = $assembly.GetType('Jiaolong_ControlCenter.Services.StartupRegistrationService', $true)
    $service = [Activator]::CreateInstance($type)
    $factory = $type.GetMethod('CreateTaskXml', [Reflection.BindingFlags]'NonPublic,Static')
    Record 'fresh-original-absent'
    foreach ($enabled in @($true, $false)) {
        [xml]$old = $factory.Invoke($null, @($installed, $sid))
        $ns = [Xml.XmlNamespaceManager]::new($old.NameTable)
        $ns.AddNamespace('t', 'http://schemas.microsoft.com/windows/2004/02/mit/task')
        $old.SelectSingleNode('//t:Exec/t:Command', $ns).InnerText = 'C:\Program Files\Jiaolong Control Center\retired\Jiaolong.ControlCenter.exe'
        $old.SelectSingleNode('//t:Principal/t:RunLevel', $ns).InnerText = 'LeastPrivilege'
        $old.SelectSingleNode('//t:Settings/t:Enabled', $ns).InnerText = $enabled.ToString().ToLowerInvariant()
        $old.SelectSingleNode('//t:LogonTrigger/t:Enabled', $ns).InnerText = 'false'
        $delay = $old.CreateElement('Delay', $ns.LookupNamespace('t'))
        $delay.InnerText = 'PT1M'
        [void]$old.SelectSingleNode('//t:LogonTrigger', $ns).AppendChild($delay)
        $task = $folder.RegisterTask($name, $old.OuterXml, 2, $sid, $null, 3, $null)
        try { $expectedXml = [string]$task.Xml } finally { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($task) }
        $seed = Read-Task
        Assert-Unrun $seed
        if ($seed.Enabled -ne $enabled -or $service.IsEnabled -ne $enabled) { throw 'Seed enabled-state mismatch' }
        Record "seed-enabled-$enabled"
        if (-not $enabled) {
            # A disabled task must not reach default Enable(), whose ProcessPath here is pwsh.
            $service.RepairEnabledRegistration()
            if ((Read-Task).Xml -cne $expectedXml -or $service.IsEnabled) { throw 'Repair changed the disabled registration' }
            Record 'disabled-repair-preserved'
        }
        if ((Read-Task).Xml -cne $expectedXml) { throw 'Concurrent task change before migration' }
        $service.Enable($installed)
        $migrated = Read-Task
        $expectedXml = $migrated.Xml
        Record "migrated-enabled-$enabled"
        Assert-Migrated $migrated
        if ((Read-Task).Xml -cne $expectedXml) { throw 'Concurrent task change before cleanup' }
        $service.Disable()
        $expectedXml = $null
        if ((Read-Task) -or $service.IsEnabled) { throw 'Product Disable did not restore original absence' }
        Assert-RegistryAbsent
        Record "restored-after-enabled-$enabled"
    }
    $result.Passed = $true
} catch { $result.Error = $_ | Out-String }
finally {
    try {
        if ($folder) {
            $current = Read-Task
            if ($current) {
                if ($null -eq $expectedXml -or $current.Xml -cne $expectedXml) { throw 'Unknown task change; cleanup stopped' }
                Assert-Unrun $current
                $folder.DeleteTask($name, 0)
            }
            Assert-RegistryAbsent
            $result.OriginalRestored = $null -eq (Read-Task)
        } else { $result.OriginalRestored = $false }
    } catch { $result.CleanupError = $_ | Out-String; $result.OriginalRestored = $false; $result.Passed = $false }
    if (-not $result.OriginalRestored) { $result.Passed = $false }
    $result.FinishedAt = (Get-Date).ToString('o')
    $result | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'existing-task-migration-com-result.json') -Encoding utf8
    if ($folder) { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($folder) }
    [void][Runtime.InteropServices.Marshal]::ReleaseComObject($scheduler)
}
if (-not $result.Passed) { exit 1 }
