@echo off
title ASVI Dahua bridge - keep this window open
cd /d "%~dp0"
where node >nul 2>nul || (echo Node.js is not installed. Get it from https://nodejs.org ^(LTS^), then run this again. & pause & exit /b)
if not exist node_modules\mssql (echo First run: installing parts... & call npm install --omit=dev)
if not exist config.json copy config.example.json config.json >nul
node bridge.js
pause
