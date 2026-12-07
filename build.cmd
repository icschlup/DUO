@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Instale o .NET Framework 4.8 com o compilador C#.
  exit /b 1
)
if not exist bin mkdir bin
"%CSC%" /nologo /utf8output /codepage:65001 /optimize+ /warnaserror+ /target:winexe /platform:anycpu /win32icon:art\duo.ico /out:bin\DUO.exe /reference:System.Web.Extensions.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll src\*.cs
exit /b %errorlevel%
