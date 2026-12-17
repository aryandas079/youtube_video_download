@echo off
setlocal enabledelayedexpansion
title Haze Media Downloader
cd /d "%~dp0"

:: 1. Prefer local .venv if available and SSL works
if exist ".venv\Scripts\python.exe" (
    ".venv\Scripts\python.exe" -c "import ssl" >nul 2>&1
    if !ERRORLEVEL! EQU 0 (
        set "PY_CMD=.venv\Scripts\python.exe"
        goto :found_python
    )
)

:: 2. Try python on PATH if SSL works
where python >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    python -c "import ssl" >nul 2>&1
    if !ERRORLEVEL! EQU 0 (
        set "PY_CMD=python"
        goto :found_python
    )
)

:: 3. Try py launcher versions that have working SSL
where py >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    for %%V in (-3.14 -3.13 -3.12 -3.11 -3.10 -3) do (
        py %%V -c "import ssl" >nul 2>&1
        if !ERRORLEVEL! EQU 0 (
            py %%V download.py
            goto :after_run
        )
    )
    :: Fallback: download.py will use standalone yt-dlp.exe if SSL is missing
    py download.py
    goto :after_run
)

where python >nul 2>&1
if %ERRORLEVEL% EQU 0 (
    set "PY_CMD=python"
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

:after_run
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [Process ended with exit code %ERRORLEVEL%]
    pause
)
