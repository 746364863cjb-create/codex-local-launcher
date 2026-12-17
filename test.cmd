@echo off
setlocal
cd /d "%~dp0"
if not exist bin mkdir bin
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /main:Tests /r:System.Web.Extensions.dll /out:bin\Tests.exe Launcher.cs Tests.cs
if errorlevel 1 exit /b 1
bin\Tests.exe
exit /b %errorlevel%
