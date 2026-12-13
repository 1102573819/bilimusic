@echo off
setlocal
cd /d "%~dp0"
set "CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo .NET Framework 4.x x64 compiler not found.
    exit /b 1
)
if not exist "obj" mkdir "obj"
if not exist "DesktopUI.dll" (
    "%CSC%" /nologo /platform:x64 /out:obj\Interop.exe tools\Interop.cs
    if errorlevel 1 exit /b 1
    echo Generating DesktopUI.dll - type import details in obj\interop.log
    obj\Interop.exe > obj\interop.log
    if errorlevel 1 exit /b 1
)
if not exist "lib\Microsoft.Web.WebView2.Core.dll" goto restore
if not exist "lib\Microsoft.Web.WebView2.WinForms.dll" goto restore
if exist "lib\WebView2Loader.dll" goto compile
:restore
"%CSC%" /nologo /platform:x64 /out:obj\Restore.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll tools\Restore.cs
if errorlevel 1 exit /b 1
obj\Restore.exe
if errorlevel 1 exit /b 1
:compile
"%CSC%" /nologo /codepage:65001 /target:winexe /win32icon:assets\BiliMusic.ico /resource:assets\BiliMusic.png,logo /platform:x64 /optimize+ /r:DesktopUI.dll /out:BiliMusic.exe %* /r:lib\Microsoft.Web.WebView2.Core.dll /r:lib\Microsoft.Web.WebView2.WinForms.dll /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:panel.html,panel /resource:rules.js,rules /resource:panel.js,app /resource:player.js,player /r:Microsoft.CSharp.dll Main.cs Portable.cs Routes.cs Desktop.cs DesktopPlayer.cs ClientControl.cs SessionAudio.cs
exit /b %errorlevel%
