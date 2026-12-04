@echo off
rem One-command dev run: build Debug + launch elevated (UAC).
rem The app manifest requires administrator rights, so plain `dotnet run` fails with error 740.
setlocal
cd /d "%~dp0"

dotnet build agp.csproj -c Debug --nologo
if errorlevel 1 exit /b 1

powershell -NoProfile -ExecutionPolicy Bypass -Command "try { Start-Process -FilePath '%~dp0bin\Debug\net8.0-windows\agp.exe' -Verb RunAs -ErrorAction Stop } catch { Write-Host 'Elevation was cancelled.'; exit 1 }"
