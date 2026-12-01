param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$dest = [IO.Path]::GetFullPath($Destination)
if (-not $dest.StartsWith('D:\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Destination must be on D:.' }
New-Item -ItemType Directory -Force -Path $dest | Out-Null
Push-Location $root
try {
    $serviceRoot = "$dest\intermediate\service"
    $guiRoot = "$dest\intermediate\gui"
    $installerRoot = "$dest\intermediate\installer"
    dotnet restore src/Jiaolong.Service/Jiaolong.Service.csproj -r win-x64 "-p:XisuraBuildRoot=$serviceRoot"
    if ($LASTEXITCODE -ne 0) { throw 'Service restore failed.' }
    dotnet publish src/Jiaolong.Service/Jiaolong.Service.csproj -c Release -r win-x64 --self-contained true --no-restore -t:Rebuild,Publish "-p:XisuraBuildRoot=$serviceRoot" -p:XisuraBuildChannel=Candidate -p:PublishTrimmed=false -p:PublishReadyToRun=false -o "$dest\service"
    if ($LASTEXITCODE -ne 0) { throw 'Service publish failed.' }
    dotnet restore src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj -r win-x64 "-p:XisuraBuildRoot=$guiRoot"
    if ($LASTEXITCODE -ne 0) { throw 'GUI restore failed.' }
    dotnet publish src/Jiaolong.ControlCenter/Jiaolong.ControlCenter.csproj -c Release -r win-x64 --self-contained true --no-restore -t:Rebuild,Publish "-p:XisuraBuildRoot=$guiRoot" -p:WindowsPackageType=None -p:XisuraBuildChannel=Candidate -p:PublishTrimmed=false -p:PublishReadyToRun=false -o "$dest\gui"
    if ($LASTEXITCODE -ne 0) { throw 'GUI publish failed.' }
    $makepri = 'C:\Program Files (x86)\Windows Kits\10\bin\10.0.18362.0\x64\makepri.exe'
    & $makepri dump /if "$dest\gui\Jiaolong.ControlCenter.pri" /of "$dest\gui-pri.xml" /o
    if ($LASTEXITCODE -ne 0 -or -not (Select-String -LiteralPath "$dest\gui-pri.xml" -SimpleMatch 'Prototype/PrototypeWindow.xbf' -Quiet)) { throw 'GUI PRI resource path is invalid.' }
    New-Item -ItemType Directory -Force -Path "$dest\payload" | Out-Null
    foreach ($component in @('service','gui')) { Get-ChildItem -LiteralPath "$dest\$component" -Force | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination "$dest\payload" -Recurse -Force } }
    dotnet restore installer/Jiaolong.Installer/Jiaolong.Installer.wixproj "-p:XisuraBuildRoot=$installerRoot"
    if ($LASTEXITCODE -ne 0) { throw 'Installer restore failed.' }
    dotnet build installer/Jiaolong.Installer/Jiaolong.Installer.wixproj -c Release --no-restore -t:Rebuild "-p:XisuraBuildRoot=$installerRoot" -p:XisuraBuildChannel=Candidate -p:SkipPayloadPublish=true "-p:PayloadPublishDir=$dest\payload" -o "$dest\installer"
    if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
} finally { Pop-Location }
