@echo off
echo ==========================================
echo YouTu PiP Native Messaging Diagnostics
echo ==========================================
echo.

echo 1. CHECKING THORIUM INSTALLATION...
echo.
where thorium.exe 2>nul
if %errorlevel% equ 0 (
    echo Found Thorium executable
) else (
    echo Thorium executable not found in PATH
)

echo.
echo 2. CHECKING THORIUM REGISTRY PATHS...
echo.
reg query "HKEY_CURRENT_USER\Software\Thorium" 2>nul
if %errorlevel% equ 0 (
    echo Thorium registry key exists
    reg query "HKEY_CURRENT_USER\Software\Thorium\NativeMessagingHosts" 2>nul
    if %errorlevel% equ 0 (
        echo NativeMessagingHosts key exists
        reg query "HKEY_CURRENT_USER\Software\Thorium\NativeMessagingHosts\com.youtu.pip" 2>nul
        if %errorlevel% equ 0 (
            echo Our host is registered
        ) else (
            echo ERROR: Our host is NOT registered
        )
    ) else (
        echo ERROR: NativeMessagingHosts key missing
    )
) else (
    echo ERROR: Thorium registry key missing
)

echo.
echo 3. CHECKING CHROMIUM REGISTRY PATHS...
echo.
reg query "HKEY_CURRENT_USER\Software\Chromium\NativeMessagingHosts\com.youtu.pip" 2>nul
if %errorlevel% equ 0 (
    echo Chromium path registered
) else (
    echo Chromium path not registered - trying to add...
    reg add "HKEY_CURRENT_USER\Software\Chromium\NativeMessagingHosts\com.youtu.pip" /ve /d "D:\Youtube_autopip\yt-auto-pip_win\native-messaging-manifest.json" /f
)

echo.
echo 4. CHECKING FILE PATHS...
echo.
if exist "native-messaging-manifest.json" (
    echo Manifest exists: native-messaging-manifest.json
    echo Content:
    type native-messaging-manifest.json
    echo.
) else (
    echo ERROR: Manifest file missing!
)

if exist "YouTuPiP.Proxy\bin\Debug\net9.0-windows\win-x64\YouTuPiP.Proxy.exe" (
    echo Proxy exists: YouTuPiP.Proxy.exe
    echo File size:
    dir "YouTuPiP.Proxy\bin\Debug\net9.0-windows\win-x64\YouTuPiP.Proxy.exe" | findstr YouTuPiP.Proxy.exe
) else (
    echo ERROR: Proxy executable missing!
)

echo.
echo 5. CHECKING PROCESSES...
echo.
tasklist | findstr YouTuPiP
if %errorlevel% equ 0 (
    echo Processes are running
) else (
    echo ERROR: No YouTuPiP processes running!
)

echo.
echo 6. TESTING PROXY DIRECTLY...
echo.
echo Testing if proxy can start...
echo {"action":"test"} | "YouTuPiP.Proxy\bin\Debug\net9.0-windows\win-x64\YouTuPiP.Proxy.exe"

echo.
echo 7. CHECKING EXTENSION ID...
echo.
echo Your extension ID should be visible in thorium://extensions/
echo The manifest currently allows ANY extension ID with chrome-extension://*/
echo.

echo ==========================================
echo DIAGNOSTIC COMPLETE
echo ==========================================
echo.
echo If everything shows as working above, the issue might be:
echo 1. Thorium uses a different registry path than expected
echo 2. Extension needs to be reloaded after registration
echo 3. Thorium caches native messaging hosts
echo.
pause




