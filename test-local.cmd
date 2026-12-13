@echo off
setlocal
cd /d "%~dp0"
call build.cmd /define:LOCAL_TEST /out:LocalTest.exe /resource:fixture.html,fixture /resource:fixture.js,fixtureJS
if errorlevel 1 exit /b 1
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /platform:x64 /out:obj\PortableTests.exe /r:Microsoft.CSharp.dll Portable.cs tools\PortableTests.cs
if errorlevel 1 exit /b 1
obj\PortableTests.exe
if errorlevel 1 exit /b 1
copy /y "BiliMusic.exe.config" "LocalTest.exe.config" >nul
if errorlevel 1 exit /b 1
start "" /wait LocalTest.exe
echo Results: "%LOCALAPPDATA%\BiliMusicDesk\fixture\test.txt"
