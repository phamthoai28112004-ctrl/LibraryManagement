# Chạy website quản lý thư viện ở môi trường phát triển.
# Mở 2 cửa sổ: API (http://localhost:5080) và giao diện (http://localhost:5173).
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

function Test-Command($name) { return [bool](Get-Command $name -ErrorAction SilentlyContinue) }

if (-not (Test-Command 'dotnet')) {
    Write-Host 'Chưa cài .NET 10 SDK: https://dotnet.microsoft.com/download' -ForegroundColor Red; exit 1
}
if (-not (Test-Command 'npm')) {
    Write-Host 'Chưa cài Node.js (22.12 trở lên): https://nodejs.org' -ForegroundColor Red; exit 1
}

if (-not (Test-Path (Join-Path $root 'frontend\node_modules'))) {
    Write-Host 'Cài thư viện cho giao diện (chỉ lần đầu)...' -ForegroundColor Cyan
    Push-Location (Join-Path $root 'frontend')
    npm install
    if ($LASTEXITCODE -ne 0) { Pop-Location; Write-Host 'npm install thất bại.' -ForegroundColor Red; exit 1 }
    Pop-Location
}

Write-Host 'Khởi động API...' -ForegroundColor Cyan
Start-Process powershell -WorkingDirectory $root -ArgumentList '-NoExit', '-Command',
    "`$host.UI.RawUI.WindowTitle = 'Library API'; dotnet run --project backend/src/Library.Api --launch-profile http"

Write-Host 'Khởi động giao diện...' -ForegroundColor Cyan
Start-Process powershell -WorkingDirectory (Join-Path $root 'frontend') -ArgumentList '-NoExit', '-Command',
    "`$host.UI.RawUI.WindowTitle = 'Library Web'; npm run dev"

Write-Host 'Chờ API sẵn sàng (lần đầu mất 1-2 phút để build và tạo CSDL)...' -ForegroundColor Cyan
$ready = $false
for ($i = 0; $i -lt 180; $i++) {
    try {
        Invoke-WebRequest 'http://localhost:5080/swagger/index.html' -UseBasicParsing -TimeoutSec 2 | Out-Null
        $ready = $true; break
    } catch { Start-Sleep -Seconds 2 }
}

if ($ready) {
    Write-Host 'Đã sẵn sàng. Mở http://localhost:5173' -ForegroundColor Green
    Start-Process 'http://localhost:5173'
} else {
    Write-Host 'API chưa phản hồi. Xem lỗi trong cửa sổ "Library API" (thường do chưa cài hoặc sai tên SQL Server).' -ForegroundColor Yellow
}
