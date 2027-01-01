@echo off
cd /d "%~dp0"
dotnet run --project demo/D5.csproj -p:UseSharedCompilation=false
if errorlevel 1 (pause & exit /b 1)
pause
