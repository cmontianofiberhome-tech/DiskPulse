@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo .NET Framework x64 compiler missing. & exit /b 1)
if not exist "dist" mkdir "dist"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:"dist\DiskPulse.exe" /win32icon:"assets\DiskPulse.ico" /win32manifest:"DiskPulse.manifest" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" /r:"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" src\Core.cs src\View.cs src\NativeShell.cs src\Chip.cs src\Controls.cs src\Appearance.cs src\App.cs src\Tests.cs
exit /b %errorlevel%
