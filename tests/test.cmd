@echo off
setlocal
pushd "%~dp0.." || exit /b 1
call build.cmd || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /utf8output /codepage:65001 /warnaserror+ /main:Duo.Checks /out:bin\DuoChecks.exe /reference:System.Web.Extensions.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll src\*.cs tests\*.cs || exit /b 1
bin\DuoChecks.exe %*
exit /b %errorlevel%
