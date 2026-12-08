@echo off
chcp 65001 >nul
setlocal

set "CSC="
if exist "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe" set "CSC=C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe"
if exist "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe" set "CSC=C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe"
if exist "C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\Roslyn\csc.exe" set "CSC=C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\Roslyn\csc.exe"
if exist "C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\Roslyn\csc.exe" set "CSC=C:\Program Files\Microsoft Visual Studio\2022\Enterprise\MSBuild\Current\Bin\Roslyn\csc.exe"

if "%CSC%"=="" (
    echo [ERROR] Не найден компилятор Roslyn csc.exe Visual Studio 2022.
    echo Вы можете запустить готовые сборки из каталога bin\ через run.bat и run_tests.bat.
    exit /b 1
)

if not exist bin mkdir bin

echo [1/5] Сборка TaskTracker.Core.dll...
"%CSC%" /nologo /utf8output /platform:x64 /target:library /out:bin\TaskTracker.Core.dll ^
    src\TaskTracker.Core\Models\*.cs ^
    src\TaskTracker.Core\Dto\*.cs ^
    src\TaskTracker.Core\Domain\*.cs ^
    src\TaskTracker.Core\Infrastructure\*.cs ^
    src\TaskTracker.Core\Interfaces\*.cs
if errorlevel 1 exit /b 1

echo [2/5] Сборка TaskTracker.Data.dll...
"%CSC%" /nologo /utf8output /platform:x64 /target:library /out:bin\TaskTracker.Data.dll ^
    /r:bin\TaskTracker.Core.dll ^
    src\TaskTracker.Data\*.cs ^
    src\TaskTracker.Data\Repositories\*.cs
if errorlevel 1 exit /b 1

echo [3/5] Сборка TaskTracker.Services.dll...
"%CSC%" /nologo /utf8output /platform:x64 /target:library /out:bin\TaskTracker.Services.dll ^
    /r:bin\TaskTracker.Core.dll ^
    src\TaskTracker.Services\*.cs
if errorlevel 1 exit /b 1

echo [4/5] Сборка TaskTracker.Web.exe...
"%CSC%" /nologo /utf8output /platform:x64 /target:exe /out:bin\TaskTracker.Web.exe ^
    /r:bin\TaskTracker.Core.dll ^
    /r:bin\TaskTracker.Data.dll ^
    /r:bin\TaskTracker.Services.dll ^
    /r:System.Web.Extensions.dll ^
    src\TaskTracker.Web\*.cs ^
    src\TaskTracker.Web\Controllers\*.cs ^
    src\TaskTracker.Web\Views\*.cs
if errorlevel 1 exit /b 1

echo [5/5] Сборка TaskTracker.Tests.exe...
"%CSC%" /nologo /utf8output /platform:x64 /target:exe /out:bin\TaskTracker.Tests.exe ^
    /r:bin\TaskTracker.Core.dll ^
    /r:bin\TaskTracker.Data.dll ^
    /r:bin\TaskTracker.Services.dll ^
    tests\TaskTracker.Tests\*.cs
if errorlevel 1 exit /b 1

echo [OK] Сборка всех проектов решения завершена без ошибок.
