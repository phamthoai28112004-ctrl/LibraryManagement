# Dong goi ban demo: build frontend -> chep vao Api/wwwroot -> dotnet publish ra thu muc publish/.
# Chay: powershell -ExecutionPolicy Bypass -File scripts/build-demo.ps1

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$frontend = Join-Path $root 'frontend'
$apiProject = Join-Path $root 'backend/src/Library.Api/Library.Api.csproj'
$wwwroot = Join-Path $root 'backend/src/Library.Api/wwwroot'
$publish = Join-Path $root 'publish'

function Invoke-Step([string] $title, [scriptblock] $action) {
    Write-Host "==> $title" -ForegroundColor Cyan
    & $action
    if ($LASTEXITCODE -ne 0) { throw "That bai o buoc: $title (ma loi $LASTEXITCODE)" }
}

Push-Location $frontend
try {
    if (-not (Test-Path 'node_modules')) {
        Invoke-Step 'Cai dat goi frontend' { npm ci }
    }
    Invoke-Step 'Build frontend' { npm run build }
}
finally {
    Pop-Location
}

Write-Host '==> Chep frontend vao wwwroot' -ForegroundColor Cyan
# Giu lai anh bia da tai len (uploads) va .gitkeep.
Get-ChildItem -LiteralPath $wwwroot -Force |
    Where-Object { $_.Name -notin @('uploads', '.gitkeep') } |
    Remove-Item -Recurse -Force
Copy-Item -Path (Join-Path $frontend 'dist/*') -Destination $wwwroot -Recurse -Force

# Xoa asset cu co ten bam theo noi dung; thu muc uploads cua ban demo van duoc giu.
$publishedAssets = Join-Path $publish 'wwwroot/assets'
if (Test-Path -LiteralPath $publishedAssets) { Remove-Item -LiteralPath $publishedAssets -Recurse -Force }

Invoke-Step 'dotnet publish' { dotnet publish $apiProject -c Release -o $publish --nologo }

Write-Host ''
Write-Host "Xong. Ban demo nam tai: $publish" -ForegroundColor Green
Write-Host 'Chay ban demo (xem README.md):'
Write-Host '  $env:Jwt__Key = "<chuoi ngau nhien it nhat 32 ky tu>"'
Write-Host '  $env:ASPNETCORE_URLS = "http://localhost:5080"'
Write-Host '  cd publish; dotnet Library.Api.dll'
