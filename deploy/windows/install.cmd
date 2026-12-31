@echo off
title Sherkatyar install
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install-Sherkatyar.ps1" %*
if errorlevel 1 (
  echo.
  echo Install failed. Run this file as Administrator.
  pause
  exit /b 1
)
echo.
pause