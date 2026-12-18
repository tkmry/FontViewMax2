@echo off
setlocal
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:FontViewMax.ico /platform:x64 /optimize+ /out:FontViewMax.exe App.cs Fonts.cs Drawing.cs
exit /b %errorlevel%
