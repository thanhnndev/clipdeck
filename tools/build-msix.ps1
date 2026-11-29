# Build gói MSIX để nộp lên Microsoft Store.
#
# Lấy 3 giá trị ở Partner Center → app ClipDeck → Product management → Product identity:
#   Package/Identity/Name          → -IdentityName       (vd. 12345thanhnndev.ClipDeck)
#   Package/Identity/Publisher     → -Publisher          (vd. CN=1A2B3C4D-....)
#   Package/Properties/PublisherDisplayName → -PublisherDisplayName (vd. thanhnndev)
#
# Dùng:
#   .\tools\build-msix.ps1 -IdentityName "..." -Publisher "CN=..." -PublisherDisplayName "..."
# Lần sau (giá trị đã lưu trong Package.appxmanifest) chỉ cần: .\tools\build-msix.ps1
param(
    [string]$IdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$manifestPath = Join-Path $root 'Package.appxmanifest'

# Phiên bản lấy từ <Version> trong csproj (Store yêu cầu số cuối = 0)
[xml]$proj = Get-Content (Join-Path $root 'ClipDeck.csproj')
$version = ($proj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
$msixVersion = "$version.0"

[xml]$m = Get-Content $manifestPath
if ($IdentityName) { $m.Package.Identity.Name = $IdentityName }
if ($Publisher) { $m.Package.Identity.Publisher = $Publisher }
if ($PublisherDisplayName) { $m.Package.Properties.PublisherDisplayName = $PublisherDisplayName }
$m.Package.Identity.Version = $msixVersion
$m.Save($manifestPath)

if ($m.Package.Identity.Name -eq 'ClipDeck.Dev') {
    Write-Warning 'Đang dùng danh tính tạm (ClipDeck.Dev). Gói này chỉ để thử, Partner Center sẽ từ chối.'
}

$out = Join-Path $env:LOCALAPPDATA 'ClipDeckBuild\msix'
Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
dotnet publish (Join-Path $root 'ClipDeck.csproj') -c Release -p:StoreBuild=true --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Build MSIX thất bại' }

$msix = Get-ChildItem $out -Recurse -Filter *.msix | Select-Object -First 1
Write-Host ''
Write-Host "Gói MSIX: $($msix.FullName)" -ForegroundColor Green
Write-Host ("Kích thước: {0:N1} MB · Phiên bản {1}" -f ($msix.Length / 1MB), $msixVersion)
Write-Host 'Nộp file này ở Partner Center → Submission → Packages.'
