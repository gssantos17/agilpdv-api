@echo off
setlocal
chcp 65001 >nul

powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Backup-AgilPdv.ps1" -Action Menu
exit /b %ERRORLEVEL%
