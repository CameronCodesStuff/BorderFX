@echo off
setlocal
cd /d "%~dp0"

echo ============================================
echo  BorderFX - Build + Native Installer
echo  (no Inno Setup required)
echo ============================================

echo.
echo [1/3] Publishing BorderFX...
dotnet publish src\BorderFX.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
if errorlevel 1 (
    echo.
    echo BUILD FAILED
    pause
    exit /b 1
)

echo.
echo [2/3] Embedding payload...
if not exist setup\payload mkdir setup\payload
copy /y "src\bin\Release\net10.0-windows\win-x64\publish\BorderFX.exe" "setup\payload\BorderFX.exe" >nul
if errorlevel 1 (
    echo Could not copy published EXE into setup\payload
    pause
    exit /b 1
)

echo.
echo [3/3] Building installer...
dotnet publish setup\BorderFXSetup.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
if errorlevel 1 (
    echo.
    echo INSTALLER BUILD FAILED
    pause
    exit /b 1
)

if not exist dist mkdir dist
copy /y "setup\bin\Release\net10.0-windows\win-x64\publish\BorderFX-Setup.exe" "dist\BorderFX-Setup.exe" >nul

echo.
echo ============================================
echo  Done: dist\BorderFX-Setup.exe
echo ============================================
pause
