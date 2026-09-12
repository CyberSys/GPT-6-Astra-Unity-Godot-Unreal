@echo off
setlocal
set "ASTRA_PACKAGED=%~dp0Builds\Windows\Unreal_Minecraft.exe"
if exist "%ASTRA_PACKAGED%" (
    start "" "%ASTRA_PACKAGED%" -windowed -ForceRes -ResX=1600 -ResY=900 %*
    exit /b 0
)
echo First source launch: locating Unreal Engine 5.8 and compiling the Editor module...
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Scripts\Launch_Windows.ps1" %*
if errorlevel 1 (
    echo.
    echo Launch failed. Read RUN_WINDOWS.md for the exact prerequisites and fixes.
    pause
    exit /b 1
)
exit /b 0
