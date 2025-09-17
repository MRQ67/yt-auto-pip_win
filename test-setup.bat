@echo off
echo ========================================
echo YouTu PiP Testing Script
echo ========================================
echo.

echo Step 1: Building Windows Application...
dotnet build YouTuPiP.csproj
if %errorlevel% neq 0 (
    echo ERROR: Failed to build main application
    pause
    exit /b 1
)

echo Step 2: Building Proxy Executable...
dotnet build YouTuPiP.Proxy\YouTuPiP.Proxy.csproj
if %errorlevel% neq 0 (
    echo ERROR: Failed to build proxy executable
    pause
    exit /b 1
)

echo Step 3: Setting up Native Messaging...
call setup-proxy.bat
if %errorlevel% neq 0 (
    echo ERROR: Failed to setup native messaging
    pause
    exit /b 1
)

echo Step 4: Verifying Native Messaging Setup...
call verify-native-messaging.bat
if %errorlevel% neq 0 (
    echo WARNING: Native messaging verification failed
    echo Please run as Administrator and try again
)

echo Step 5: Starting Windows Application...
echo Starting YouTu PiP in background...
start /min "" "bin\Debug\net9.0-windows\win-x64\YouTuPiP.exe"

echo.
echo ========================================
echo Setup Complete!
echo ========================================
echo.
echo Next Steps:
echo 1. Load the Chrome extension from: yt-auto-pip_extension
echo 2. Open Chrome DevTools (F12) and go to Console tab
echo 3. Navigate to a YouTube video
echo 4. Look for connection messages in console
echo 5. Switch tabs to test PiP window creation
echo.
echo Check the system tray for "YouTu PiP Player" icon
echo.
echo Press any key to continue...
pause >nul




