param([Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference = 'Stop'
$output = [IO.Path]::GetFullPath($OutputFile)
if (-not $output.StartsWith('D:\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Native build output must be on D:.' }
$outDir = [IO.Path]::GetDirectoryName($output)
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if ($LASTEXITCODE -ne 0 -or -not $vs) { throw 'MSVC x64 tools are required.' }
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$source = Join-Path $PSScriptRoot 'InstalledCommandNative.cpp'
$action = Join-Path $PSScriptRoot 'UpgradeJournalCustomAction.cpp'
$library = Join-Path $outDir 'UpgradeJournalCA.lib'
$build = 'call "' + $vcvars + '" >nul && cl /nologo /W4 /WX /EHsc /std:c++17 /utf-8 /MT /LD /Fo"' + $outDir + '\\" /Fe"' + $output + '" "' + $source + '" "' + $action + '" /link /IMPLIB:"' + $library + '" Shell32.lib Msi.lib Advapi32.lib'
& cmd.exe /d /c $build
if ($LASTEXITCODE -ne 0) { throw "Native custom action build failed: $LASTEXITCODE" }
