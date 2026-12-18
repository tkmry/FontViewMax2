@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "SOURCES=src\App.cs src\Fonts.cs src\Drawing.cs"
if /i "%~1"=="test" goto test
if not "%~1"=="" (
    echo Usage: build.bat [test]
    exit /b 2
)
"%CSC%" /nologo /codepage:65001 /resource:LICENSE,LICENSE /target:winexe /win32icon:assets\FontViewMax.ico /platform:x64 /optimize+ /out:FontViewMax.exe %SOURCES%
exit /b %errorlevel%

:test
if not exist artifacts mkdir artifacts
"%CSC%" /nologo /codepage:65001 /resource:LICENSE,LICENSE /platform:x64 /out:artifacts\Test.exe /main:Test %SOURCES% tests\Test.cs
if errorlevel 1 exit /b 1
pushd artifacts || exit /b 1
Test.exe
set "RESULT=%errorlevel%"
popd
exit /b %RESULT%
