$ErrorActionPreference = 'Stop'
$distDir = Join-Path $PSScriptRoot 'dist'
if (-not (Test-Path (Join-Path $distDir 'bg-studio.html'))) {
  Write-Host '尚未构建 BG Studio v2 产物，请先在 rust/apps/xisura-app 运行 npm run build:bg-studio' -ForegroundColor Yellow
  exit 1
}
$port = 4285
$existing = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
if (-not $existing) {
  Start-Process -FilePath 'python' -ArgumentList '-m','http.server',"$port",'--bind','127.0.0.1' -WorkingDirectory $distDir -WindowStyle Hidden
  Start-Sleep -Milliseconds 800
}
$edge = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
$profileDir = Join-Path $env:LOCALAPPDATA 'XisuraBgStudioV2Profile'
New-Item -ItemType Directory -Force -Path $profileDir | Out-Null
$url = "http://127.0.0.1:$port/bg-studio.html"
Start-Process -FilePath $edge -ArgumentList "--app=$url",'--window-size=1440,900',"--user-data-dir=`"$profileDir`""
Write-Host "已打开 XISURA 动态背景精修工坊 v2：$url" -ForegroundColor Cyan
