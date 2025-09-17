@echo off
echo YouTu PiP Debug Information
echo ==========================
echo.

echo 1. Checking Windows App Status...
tasklist | findstr YouTuPiP
if %errorlevel% neq 0 (
    echo ERROR: YouTuPiP.exe is not running!
    echo Please run: .\restart-youtupip.bat
    goto :end
)

echo.
echo 2. Checking Native Messaging Registration...
reg query "HKEY_CURRENT_USER\Software\Google\Chrome\NativeMessagingHosts\com.youtu.pip" 2>nul
if %errorlevel% neq 0 (
    echo ERROR: Native messaging not registered!
    echo Please run: .\setup-proxy.bat
    goto :end
)

echo.
echo 3. Checking Manifest File...
if exist "native-messaging-manifest.json" (
    echo Manifest file exists
    type native-messaging-manifest.json
) else (
    echo ERROR: Manifest file missing!
)

echo.
echo 4. Checking Proxy Executable...
if exist "YouTuPiP.Proxy\bin\Debug\net9.0-windows\win-x64\YouTuPiP.Proxy.exe" (
    echo Proxy executable exists
) else (
    echo ERROR: Proxy executable missing!
    echo Please run: dotnet build YouTuPiP.Proxy\YouTuPiP.Proxy.csproj
)

echo.
echo 5. Extension ID Check...
echo To get your extension ID:
echo 1. Go to chrome://extensions/
echo 2. Find "YouTu - YouTube Windows PiP"
echo 3. Copy the ID shown under the extension name
echo 4. The ID should start with letters/numbers (not mmhpkloajoohbnjpdbbpmneldidhmapi)

:end
echo.
echo Debug check complete!
pause




