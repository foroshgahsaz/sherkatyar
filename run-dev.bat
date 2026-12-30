@echo off
setlocal
cd /d "%~dp0src\Modiresho.Web"
if errorlevel 1 (
  echo Could not find src\Modiresho.Web
  exit /b 1
)
echo Starting Modiresho on http://localhost:5291 ...
dotnet run --launch-profile http
endlocal