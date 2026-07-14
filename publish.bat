@echo off
setlocal

cd /d "%~dp0"
title DeskNest Packager

echo ========================================
echo          DeskNest Packager
echo ========================================
echo.

where powershell.exe >nul 2>&1
if errorlevel 1 (
    echo [ERROR] PowerShell was not found.
    echo.
    pause
    exit /b 1
)

powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\package.ps1"
set "EXIT_CODE=%ERRORLEVEL%"

echo.
if not "%EXIT_CODE%"=="0" (
    echo [ERROR] Packaging failed. Review the errors above.
    echo Make sure the .NET SDK and Inno Setup 6 are installed.
    echo.
    pause
    exit /b %EXIT_CODE%
)

echo [SUCCESS] Installer created:
echo %~dp0bin\Installer\DeskNest-Setup-1.0.0-win-x64.exe
echo.
pause
exit /b 0
