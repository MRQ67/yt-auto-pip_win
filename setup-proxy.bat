@echo off
REM YouTu PiP - Test Proxy Setup
echo YouTu PiP - Testing Proxy Setup
echo ===============================

echo Building proxy executable...
dotnet build YouTuPiP.Proxy/YouTuPiP.Proxy.csproj

if %errorlevel% neq 0 (
    echo Proxy build failed!
    pause
    exit /b 1
)

echo.
echo Updating native messaging manifest...
set "PROXY_PATH=%CD%\YouTuPiP.Proxy\bin\Debug\net9.0-windows\win-x64\YouTuPiP.Proxy.exe"

echo {
echo   "name": "com.youtu.pip",
echo   "description": "YouTu PiP Native Messaging Host",
echo   "path": "%PROXY_PATH%",
echo   "type": "stdio",
echo   "allowed_origins": [
echo     "chrome-extension://mmhpkloajoohbnjpdbbpmneldidhmapi/"
echo   ]
echo } > native-messaging-manifest.json

echo.
echo Registering native messaging host...
reg add "HKCU\Software\Google\Chrome\NativeMessagingHosts\com.youtu.pip" /ve /d "%CD%\native-messaging-manifest.json" /f

if %errorlevel% equ 0 (
    echo.
    echo ✓ Proxy setup completed successfully!
    echo.
    echo Next steps:
    echo 1. Start the main YouTu PiP application (YouTuPiP.exe)
    echo 2. Restart Chrome browser
    echo 3. Test the extension
    echo.
    echo The proxy will handle Chrome native messaging and forward
    echo messages to the main Windows service application.
) else (
    echo.
    echo Registration failed. Please check the error messages above.
)

echo.
pause
