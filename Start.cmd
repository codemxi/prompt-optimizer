@echo off
setlocal
set "app=%~dp0bin\PromptOptimizer"
if not exist "%app%\PromptOptimizer.exe" (
    echo PromptOptimizer.exe fehlt. Bitte zuerst die Windows-Fassung erstellen.
    echo Siehe doku\build-und-tests.md
    pause
    exit /b 1
)
start "" /D "%app%" "%app%\PromptOptimizer.exe"
