@echo off
echo ========================================
echo YouTu PiP Message Validation Test
echo ========================================
echo.

echo Building message validation test...
dotnet build MessageValidationTest.cs -o temp_test

if %errorlevel% neq 0 (
    echo ERROR: Failed to build message validation test
    pause
    exit /b 1
)

echo Running message validation test...
dotnet run --project MessageValidationTest.cs

echo.
echo Message validation test completed!
echo Check the output above for any errors.
echo.
pause




