@echo off
REM YouTu PiP Native Messaging Host Verification Script
REM This script verifies that the native messaging host is properly configured

echo YouTu PiP Native Messaging Host Verification
echo ===========================================

echo Checking registry entry...
reg query "HKCU\Software\Google\Chrome\NativeMessagingHosts\com.youtu.pip" /ve

if %errorlevel% equ 0 (
    echo ✓ Registry entry found
) else (
    echo ✗ Registry entry not found
    echo Please run register-native-messaging-manifest.bat first
    pause
    exit /b 1
)

echo.
echo Checking manifest file...
if exist "native-messaging-manifest.json" (
    echo ✓ Manifest file exists
    echo Content:
    type native-messaging-manifest.json
) else (
    echo ✗ Manifest file not found
    pause
    exit /b 1
)

echo.
echo Checking executable...
set "EXE_PATH="
if exist "YouTuPiP.exe" (
    set "EXE_PATH=YouTuPiP.exe"
) else if exist "bin\Debug\net9.0-windows\win-x64\YouTuPiP.exe" (
    set "EXE_PATH=bin\Debug\net9.0-windows\win-x64\YouTuPiP.exe"
) else if exist "bin\Release\net9.0-windows\win-x64\YouTuPiP.exe" (
    set "EXE_PATH=bin\Release\net9.0-windows\win-x64\YouTuPiP.exe"
)

if defined EXE_PATH (
    echo ✓ Executable found: %EXE_PATH%
) else (
    echo ✗ Executable not found
    echo Please build the project first
    pause
    exit /b 1
)

echo.
echo Checking if YouTuPiP is running...
tasklist /FI "IMAGENAME eq YouTuPiP.exe" 2>NUL | find /I /N "YouTuPiP.exe" >NUL
if %errorlevel% equ 0 (
    echo ✓ YouTuPiP.exe is running
) else (
    echo ⚠ YouTuPiP.exe is not running
    echo Please start the application first
)

echo.
echo ==========================================
echo Verification Summary:
echo ==========================================
echo Registry Entry: ✓ Found
echo Manifest File: ✓ Found
echo Executable: ✓ Found
echo Application Running: %if defined EXE_PATH%✓%else%✗%endif%
echo.
echo Next steps:
echo 1. Make sure YouTuPiP.exe is running (check system tray)
echo 2. Restart Chrome browser completely
echo 3. Test the extension on YouTube
echo 4. Check Chrome's native messaging logs if issues persist
echo.
pause
