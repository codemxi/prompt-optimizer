@echo off
setlocal
set "app=%~dp0bin\PromptOptimizer"
if not exist "%app%\PromptOptimizer.exe" (
    echo PromptOptimizer.exe is missing. Build the Windows app first.
    echo See docs\development.md
    pause
    exit /b 1
)
start "" /D "%app%" "%app%\PromptOptimizer.exe"
