@echo off
title ASVI Dahua bridge - TEST MODE
cd /d "%~dp0"
where node >nul 2>&1
if errorlevel 1 (
  echo Node.js is not installed on this PC.
  echo Install the LTS version from https://nodejs.org then run this file again.
  pause
  exit /b
)
echo This PC's addresses (use the IPv4 one in the Dahua HTTP upload settings):
ipconfig | findstr /C:"IPv4"
echo.
start "" http://localhost:5679/
node dahua-bridge-test.js
pause
