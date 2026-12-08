@echo off
chcp 65001 >nul
cd /d "%~dp0"
if not exist bin\TaskTracker.Web.exe (
    call build.bat
    if errorlevel 1 exit /b 1
)
echo Запуск веб-приложения ИС «Управление задачами проекта»...
if /i not "%~1"=="--no-browser" start "" http://localhost:5080
bin\TaskTracker.Web.exe --port 5080
