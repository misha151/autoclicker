@echo off
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist out mkdir out
"%CSC%" /nologo /optimize+ /target:winexe /platform:anycpu /win32icon:assets\icon.ico /out:out\AutoClicker.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\*.cs
if errorlevel 1 exit /b 1
echo OK: out\AutoClicker.exe
