@echo off
echo YouTu PiP Player - Build and Run Script
echo ======================================

echo.
echo Checking .NET installation...
dotnet --version
if %errorlevel% neq 0 (
    echo ERROR: .NET SDK not found. Please install .NET 6 SDK or later.
    pause
    exit /b 1
)

echo.
echo Restoring NuGet packages...
dotnet restore
if %errorlevel% neq 0 (
    echo ERROR: Failed to restore packages.
    pause
    exit /b 1
)

echo.
echo Building the application...
dotnet build -c Release
if %errorlevel% neq 0 (
    echo ERROR: Build failed.
    pause
    exit /b 1
)

echo.
echo Build successful! 
echo.
echo Choose an option:
echo 1. Run the application
echo 2. Publish as single executable
echo 3. Exit
echo.
set /p choice="Enter your choice (1-3): "

if "%choice%"=="1" (
    echo.
    echo Starting YouTu PiP Player...
    dotnet run
) else if "%choice%"=="2" (
    echo.
    echo Publishing as single executable...
    dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ./publish
    echo.
    echo Published to ./publish folder
    echo You can find YouTuPiP.exe in the publish folder
) else if "%choice%"=="3" (
    echo Goodbye!
    exit /b 0
) else (
    echo Invalid choice. Exiting...
)

echo.
pause
