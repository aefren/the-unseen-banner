@echo off
setlocal
title The Unseen Banner - Uninstaller

rem --- Re-launch as administrator if we are not elevated. ---
rem Through cmd.exe, not this file, so a downloaded copy shows the security
rem warning once rather than twice (see install.bat).
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Requesting administrator permission...
    set "UB_SELF=%~f0"
    powershell -NoProfile -Command "$q = [char]34; Start-Process -FilePath $env:ComSpec -ArgumentList ('/c ' + $q + $q + $env:UB_SELF + $q + $q) -Verb RunAs"
    exit /b
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\uninstall.ps1"

echo.
echo Press any key to close this window . . .
pause >nul
