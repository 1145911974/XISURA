$ErrorActionPreference = 'Stop'
$url = 'https://github.com/namazso/PawnIO.Modules/releases/download/0.2.2/release_0_2_2.zip'
$expectedZipHash = 'B9E05E52C07FD76B7F9DB3DA0F542B710D55511DC995D4F4CA08E9179B4C4032'
$local = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'installed-module-fingerprint.json') -Raw | ConvertFrom-Json
$client = [Net.Http.HttpClient]::new()
$client.Timeout = [TimeSpan]::FromSeconds(30)
try {
    [byte[]]$zipBytes = $client.GetByteArrayAsync($url).GetAwaiter().GetResult()
} finally { $client.Dispose() }
$zipHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($zipBytes))
if ($zipBytes.Length -ne 47526 -or $zipHash -ne $expectedZipHash) { throw 'Official release ZIP fingerprint mismatch.' }
$memory = [IO.MemoryStream]::new($zipBytes, $false)
try {
    $zip = [IO.Compression.ZipArchive]::new($memory, [IO.Compression.ZipArchiveMode]::Read, $true)
    try {
        $entries = @($zip.Entries | Where-Object { $_.Name -eq 'RyzenSMU.bin' })
        if ($entries.Count -ne 1 -or $entries[0].Length -ne $local.Module.Length) { throw 'Unexpected release module entry.' }
        $entry = $entries[0]
        $stream = $entry.Open()
        $module = [IO.MemoryStream]::new()
        try {
            $stream.CopyTo($module)
            if ($module.Length -ne $local.Module.Length) { throw 'Release module size mismatch.' }
            $moduleHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($module.ToArray()))
            if ($moduleHash -ne $local.Module.SHA256) { throw 'Official module differs from installed embedded resource.' }
            $report = [ordered]@{
                ComparedUtc = [DateTime]::UtcNow.ToString('o'); URL = $url
                ZipLength = $zipBytes.Length; ZipSHA256 = $zipHash
                Entry = $entry.FullName; ModuleLength = $module.Length; ModuleSHA256 = $moduleHash
                MatchesInstalledResource = $true
                SourceCommitForReleaseTag = 'e12a858d952461ee2e919897cacbff7f905fe370'
                Limit = 'Release binary identity and tag source association; no reproducible source build or firmware-side-effect proof.'
                BinaryFilesWritten = $false; BinaryExecuted = $false
            }
            [IO.File]::WriteAllText((Join-Path $PSScriptRoot 'official-release-module-match.json'), ($report | ConvertTo-Json -Depth 4), [Text.UTF8Encoding]::new($false))
            $report | ConvertTo-Json -Depth 4
        } finally { $module.Dispose(); $stream.Dispose() }
    } finally { $zip.Dispose() }
} finally { $memory.Dispose() }
