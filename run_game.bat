@echo off
chcp 65001 >nul 2>&1
cd /d "%~dp0IndigoEcho"
dotnet run --project IndigoEcho.csproj -- --scene play
pause
