@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\Play-Windows.ps1"
if errorlevel 1 (
  echo.
  echo Launch failed. Read START_HERE_RU.md or START_HERE_EN.md for help.
  pause
)
endlocal
