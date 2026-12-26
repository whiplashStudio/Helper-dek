@echo off
title H.E.L.P.E.R. - Project Archive
cd /d "%~dp0"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0main.ps1"
if errorlevel 1 pause
