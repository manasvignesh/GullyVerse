@echo off
powershell.exe -NoProfile -STA -ExecutionPolicy RemoteSigned -File "%~dp0Tools\Phase1E\server-launcher.ps1"
if errorlevel 1 pause
