$ErrorActionPreference = 'Stop'
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$distDir = Join-Path $scriptDir 'dist'
$port = 4280
$url = "http://127.0.0.1:$port/design-studio.html"

if (-not (Test-Path (Join-Path $distDir 'design-studio.html'))) {
  Write-Error "未找到 $distDir\design-studio.html，请先运行 npm run build:studio"
}

$listening = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
if (-not $listening) {
  $py = (Get-Command python -ErrorAction SilentlyContinue).Source
  if (-not $py) { Write-Error '未找到 Python，无法启动本地预览服务' }
  Start-Process -FilePath $py -ArgumentList '-m','http.server',"$port",'--bind','127.0.0.1','--directory',$distDir -WindowStyle Hidden | Out-Null
  Start-Sleep -Milliseconds 650
}

$edge = (Get-Item 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe','C:\Program Files\Microsoft\Edge\Application\msedge.exe' -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
if ($edge) {
  Start-Process -FilePath $edge -ArgumentList "--app=$url",'--window-size=1480,920' | Out-Null
} else {
  Start-Process $url | Out-Null
}
