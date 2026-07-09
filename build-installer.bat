@echo off
setlocal
cd /d "%~dp0"

echo ============================================
echo  BorderFX - Build + Inno Setup Installer
echo  (optional - build-setup.bat needs no Inno)
echo ============================================

dotnet publish src\BorderFX.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
if errorlevel 1 (
    echo.
    echo BUILD FAILED
    pause
    exit /b 1
)

set "ISCC="
if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"
if not defined ISCC for /f "delims=" %%i in ('where ISCC.exe 2^>nul') do set "ISCC=%%i"

if not defined ISCC (
    echo.
    echo Inno Setup 6 not found in Program Files, LocalAppData, or PATH.
    echo Either install it from https://jrsoftware.org/isdl.php
    echo or use build-setup.bat which needs no Inno at all.
    pause
    exit /b 1
)

echo Using: %ISCC%
"%ISCC%" installer\BorderFX.iss
if errorlevel 1 (
    echo.
    echo INSTALLER COMPILE FAILED
    pause
    exit /b 1
)

echo.
echo ============================================
echo  Done: installer\output\BorderFX-Setup-1.0.0.exe
echo ============================================
pause
