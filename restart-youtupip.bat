@echo off
REM YouTu PiP - Kill existing instances and start fresh
echo YouTu PiP - Restart Application
echo =============================

echo Killing existing YouTuPiP instances...
taskkill /F /IM YouTuPiP.exe 2>NUL

if %errorlevel% equ 0 (
    echo ✓ Existing instances killed
) else (
    echo No existing instances found
)

echo.
echo Starting YouTu PiP...
start "" "bin\Debug\net9.0-windows\win-x64\YouTuPiP.exe"

echo.
echo Application started! Check the system tray for the YouTu PiP icon.
echo.
pause
