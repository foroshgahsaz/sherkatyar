#Requires -RunAsAdministrator
<#
.SYNOPSIS
  Publish شرکت‌یار and register the Windows Service (Sherkatyar).
.PARAMETER InstallDir
  Target folder (default C:\Sherkatyar\App).
.PARAMETER Port
  HTTP port (default 5291). Written to appsettings.Production.json Kestrel section.
.PARAMETER SqlServerConnectionString
  Optional. Default: local SQL Express with Windows auth.
.PARAMETER UseSqlite
  Use SQLite file in InstallDir\App_Data instead of SQL Server.
.PARAMETER SkipPublish
  Only (re)register the service; skip dotnet publish.
#>
param(
    [string]$InstallDir = "C:\Sherkatyar\App",
    [int]$Port = 5291,
    [string]$SqlServerConnectionString = "Server=.\SQLEXPRESS;Database=Sherkatyar;Trusted_Connection=True;TrustServerCertificate=True",
    [switch]$UseSqlite,
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"
$ServiceName = "Sherkatyar"
$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")

Write-Host "== شرکت‌یار — نصب سرویس ویندوز ==" -ForegroundColor Cyan
Write-Host "پوشه نصب: $InstallDir"

if (-not $SkipPublish) {
    $dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
    if (-not $dotnet) {
        throw "dotnet SDK/runtime یافت نشد. ابتدا .NET 8 SDK را نصب کنید."
    }

    Write-Host "در حال publish (win-x64, self-contained)..."
    New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
    & dotnet publish (Join-Path $RepoRoot "src\Modiresho.Web\Modiresho.Web.csproj") `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -o $InstallDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }
}

$exePath = Join-Path $InstallDir "Modiresho.Web.exe"
if (-not (Test-Path $exePath)) {
    throw "فایل $exePath یافت نشد. publish را بدون -SkipPublish اجرا کنید."
}

$dataDir = Join-Path $InstallDir "App_Data"
foreach ($sub in @("backups", "uploads")) {
    New-Item -ItemType Directory -Force -Path (Join-Path $dataDir $sub) | Out-Null
}

$provider = if ($UseSqlite) { "Sqlite" } else { "SqlServer" }
$conn = if ($UseSqlite) { "Data Source=App_Data\modiresho.db" } else { $SqlServerConnectionString }

$productionSettings = @{
    Database = @{ Provider = $provider }
    ConnectionStrings = @{ Modiresho = $conn }
    Kestrel = @{
        Endpoints = @{
            Http = @{ Url = "http://0.0.0.0:$Port" }
        }
    }
    Backup = @{
        Enabled = $true
        IntervalHours = 24
        RetentionCount = 14
        Directory = "App_Data/backups"
    }
}

$settingsPath = Join-Path $InstallDir "appsettings.Production.json"
$productionSettings | ConvertTo-Json -Depth 6 | Set-Content -Path $settingsPath -Encoding UTF8

$appSettingsPath = Join-Path $InstallDir "appsettings.json"
if (Test-Path $appSettingsPath) {
    $appSettings = Get-Content $appSettingsPath -Raw | ConvertFrom-Json
    $appSettings.Database.Provider = $provider
    $appSettings.ConnectionStrings.Modiresho = $conn
    $appSettings | Add-Member -NotePropertyName Kestrel -NotePropertyValue $productionSettings.Kestrel -Force
    $appSettings | ConvertTo-Json -Depth 6 | Set-Content -Path $appSettingsPath -Encoding UTF8
}

$envPath = "HKLM:\SYSTEM\CurrentControlSet\Services\$ServiceName"
$existing = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
if ($existing) {
    Write-Host "توقف و حذف سرویس قبلی..."
    if ($existing.Status -ne 'Stopped') {
        Stop-Service -Name $ServiceName -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 2
    }
    sc.exe delete $ServiceName | Out-Null
    Start-Sleep -Seconds 1
}

$binPath = "`"$exePath`""
Write-Host "ثبت سرویس $ServiceName ..."
sc.exe create $ServiceName binPath= $binPath start= auto DisplayName= "Sherkatyar (شرکت‌یار)" | Out-Null
sc.exe description $ServiceName "سامانه اداری شرکت‌یار — Kestrel HTTP port $Port" | Out-Null

# Production environment for the service process
New-Item -Path $envPath -Force | Out-Null
Set-ItemProperty -Path $envPath -Name Environment -Value @(
    "ASPNETCORE_ENVIRONMENT=Production"
) -Type MultiString

$ruleName = "Sherkatyar HTTP $Port"
$existingRule = Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue
if (-not $existingRule) {
    Write-Host "افزودن قانون فایروال برای پورت $Port ..."
    New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
}

Write-Host "شروع سرویس..."
Start-Service -Name $ServiceName

$ip = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notlike '127.*' -and $_.PrefixOrigin -ne 'WellKnown' } | Select-Object -First 1).IPAddress
Write-Host ""
Write-Host "نصب انجام شد." -ForegroundColor Green
Write-Host "  محلی:    http://localhost:$Port"
if ($ip) { Write-Host "  شبکه:    http://${ip}:$Port" }
Write-Host "  ورود:    admin / modiresho123  (فوراً در /admin رمز را عوض کنید)"
Write-Host "  سرویس:   services.msc -> $ServiceName"
if (-not $UseSqlite) {
    Write-Host "  SQL:     اطمینان از اجرای SQL Server و دسترسی حساب سرویس (LocalSystem) به دیتابیس."
}