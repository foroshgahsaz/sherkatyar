#Requires -RunAsAdministrator
param(
    [string]$InstallDir = "C:\Sherkatyar\App",
    [switch]$RemoveFiles
)

$ErrorActionPreference = "Stop"
$ServiceName = "Sherkatyar"

$svc = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
if ($svc) {
    if ($svc.Status -ne 'Stopped') {
        Stop-Service -Name $ServiceName -Force
    }
    sc.exe delete $ServiceName | Out-Null
    Write-Host "سرویس $ServiceName حذف شد."
}

if ($RemoveFiles -and (Test-Path $InstallDir)) {
    Remove-Item -Recurse -Force $InstallDir
    Write-Host "پوشه $InstallDir حذف شد."
}