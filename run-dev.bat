@echo off
cd /d "%~dp0src\Modiresho.Web"
dotnet run --launch-profile http %*
