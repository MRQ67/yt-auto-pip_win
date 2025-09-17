@echo off
echo Testing YouTu PiP Proxy Communication
echo =====================================
echo.

echo Testing proxy executable...
echo {"action":"test","message":"Hello from test"} | "YouTuPiP.Proxy\bin\Debug\net9.0-windows\win-x64\YouTuPiP.Proxy.exe"

echo.
echo If you see any error messages above, there might be an issue with the proxy.
echo If no errors, the proxy is working correctly.
echo.
pause




