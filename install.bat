@echo off
setlocal
title The Unseen Banner - Installer

rem --- Re-launch as administrator if we are not elevated (needed to write into ---
rem --- the Steam game folder, which usually lives under Program Files). ---------
rem The elevated copy is started as cmd.exe running this file, not as this file:
rem a release unzipped from a download marks every file, and asking the shell to
rem open a marked .bat raises the "Open File - Security Warning" again, a second
rem dialog right after the one the player already answered. cmd.exe carries no
rem mark. The path travels in UB_SELF and the quotes are built in PowerShell, so
rem a folder name with spaces, brackets or an apostrophe survives the hand-off.
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Requesting administrator permission...
    set "UB_SELF=%~f0"
    powershell -NoProfile -Command "$q = [char]34; Start-Process -FilePath $env:ComSpec -ArgumentList ('/c ' + $q + $q + $env:UB_SELF + $q + $q) -Verb RunAs"
    exit /b
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0installer\install.ps1"

echo.
echo Press any key to close this window . . .
pause >nul
