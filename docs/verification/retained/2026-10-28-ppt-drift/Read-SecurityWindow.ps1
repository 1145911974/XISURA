$ErrorActionPreference = 'Stop'
$start = [datetime]'2026-10-28T16:41:00'
$end = [datetime]'2026-10-28T16:45:00'
$result = [ordered]@{ CollectedAt = (Get-Date).ToString('o'); Start = $start.ToString('o'); End = $end.ToString('o') }
try {
    $log = Get-WinEvent -ListLog Security
    $result.Enabled = $log.IsEnabled
    $result.RecordCount = $log.RecordCount
    $result.OldestEventAt = (Get-WinEvent -LogName Security -Oldest -MaxEvents 1).TimeCreated.ToString('o')
    $result.NewestEventAt = (Get-WinEvent -LogName Security -MaxEvents 1).TimeCreated.ToString('o')
    $events = @(Get-WinEvent -FilterHashtable @{LogName='Security'; StartTime=$start; EndTime=$end} -ErrorAction SilentlyContinue)
    $result.WindowEventCount = $events.Count
    $result.EventCounts = @($events | Group-Object Id | Select-Object Name,Count)
    $result.ProcessAndRegistryEvents = @($events | Where-Object Id -in 4688,4689,4657,4697,4698,4702 | ForEach-Object {
        [ordered]@{ Time=$_.TimeCreated.ToString('o'); Id=$_.Id; RecordId=$_.RecordId; Xml=$_.ToXml() }
    })
    $result.AuditPolicy = @(& "$env:SystemRoot\System32\auditpol.exe" /get '/subcategory:{0CCE922B-69AE-11D9-BED3-505054503030}' /r)
} catch { $result.Error = $_.Exception.Message }
$result | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'security-window.json') -Encoding utf8
