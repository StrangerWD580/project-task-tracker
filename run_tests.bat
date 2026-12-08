@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist bin\TaskTracker.Tests.exe (
    call build.bat
    if errorlevel 1 exit /b 1
)
bin\TaskTracker.Tests.exe
pause
