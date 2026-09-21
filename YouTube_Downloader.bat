@echo off
setlocal enabledelayedexpansion
title YouTube Downloader
cd /d "%~dp0"

:: 1. Prefer local .venv if available
if exist ".venv\Scripts\python.exe" (
    set "PY_CMD=.venv\Scripts\python.exe"
    goto :found_python
)

:: 2. Try python on PATH
where python >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    set "PY_CMD=python"
    goto :found_python
)

:: 3. Try py launcher
where py >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    set "PY_CMD=py"
    goto :found_python
)

echo ===================================================
echo  [ERROR] Python was not found on your system!
echo ===================================================
echo  Please install Python from https://www.python.org/
echo  Make sure to check "Add Python to PATH" during setup.
echo.
pause
exit /b 1

:found_python
"%PY_CMD%" download.py

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [Process ended with exit code %ERRORLEVEL%]
    pause
)
