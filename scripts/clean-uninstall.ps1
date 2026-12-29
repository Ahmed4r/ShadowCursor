# ShadowCursor Complete Cleanup & Uninstall Script
# Removes running background process, local AppData storage, and app-local credentials.

Write-Host "Shutting down ShadowCursor if running..." -ForegroundColor Cyan
Get-Process -Name "ShadowCursor" -ErrorAction SilentlyContinue | Stop-Process -Force

$appDataPath = Join-Path $env:LOCALAPPDATA "ShadowCursor"
if (Test-Path $appDataPath) {
    Write-Host "Removing AppData directory: $appDataPath" -ForegroundColor Yellow
    Remove-Item -Path $appDataPath -Recurse -Force -ErrorAction SilentlyContinue
}

$localKey = Join-Path $PSScriptRoot "..\api-key.dat"
if (Test-Path $localKey) {
    Write-Host "Removing local API key file: $localKey" -ForegroundColor Yellow
    Remove-Item -Path $localKey -Force -ErrorAction SilentlyContinue
}

Write-Host "ShadowCursor cleanup complete. System is completely clean." -ForegroundColor Green
