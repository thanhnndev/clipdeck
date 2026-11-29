# Build bản Release và cài ClipDeck vào %LOCALAPPDATA%\Programs\ClipDeck
# Dùng: powershell -ExecutionPolicy Bypass -File install.ps1
$ErrorActionPreference = 'Stop'
$dest = Join-Path $env:LOCALAPPDATA 'Programs\ClipDeck'

Write-Host 'Dừng ClipDeck đang chạy (nếu có)...'
Get-Process ClipDeck -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

Write-Host "Publish vào $dest ..."
dotnet publish (Join-Path $PSScriptRoot 'ClipDeck.csproj') -c Release -o $dest --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Publish thất bại' }

# Shortcut trong Start Menu
$lnk = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\ClipDeck.lnk'
$shell = New-Object -ComObject WScript.Shell
$s = $shell.CreateShortcut($lnk)
$s.TargetPath = Join-Path $dest 'ClipDeck.exe'
$s.WorkingDirectory = $dest
$s.IconLocation = Join-Path $dest 'Assets\ClipDeck.ico'
$s.Description = 'Clipboard manager'
$s.Save()

Start-Process (Join-Path $dest 'ClipDeck.exe')
Write-Host 'Đã cài và khởi động ClipDeck.'
