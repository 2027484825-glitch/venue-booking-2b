@echo off
setlocal
cd /d "%~dp0"

set "DOTNET=%LOCALAPPDATA%\B1Lab\dotnet8\dotnet.exe"
if not exist "%DOTNET%" set "DOTNET=dotnet"

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "if (-not (Get-NetTCPConnection -State Listen -LocalPort 5401 -ErrorAction SilentlyContinue)) { & '%~dp0docs\test\web-ui\d3\start-courts.ps1' -Database WebD3_750b4af398 -Dotnet '%DOTNET%' }"
if errorlevel 1 (
    pause
    exit /b 1
)

start "" "http://127.0.0.1:5401/Venues"
