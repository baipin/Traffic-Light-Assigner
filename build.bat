@echo off
setlocal
cd /d "%~dp0"
dotnet build TrafficLightAssigner.csproj -c Release %*
exit /b %errorlevel%
