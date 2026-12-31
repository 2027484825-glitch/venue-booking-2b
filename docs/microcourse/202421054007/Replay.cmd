@echo off
setlocal
cd /d "%~dp0replay" || exit /b 1
set "runtime=%LOCALAPPDATA%\B1Lab\dotnet8\dotnet.exe"
if not exist "%runtime%" set "runtime=dotnet"
"%runtime%" run --project Replay.csproj --no-launch-profile
if errorlevel 1 pause
