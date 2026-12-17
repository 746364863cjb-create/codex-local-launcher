@echo off
setlocal
cd /d "%~dp0"
if not exist bin mkdir bin
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /r:System.Web.Extensions.dll /out:bin\CodexLocalLauncher.exe Launcher.cs
exit /b %errorlevel%
