@echo off
setlocal
cd /d "%~dp0"
call build.cmd /define:LOCAL_TEST /out:LocalTest.exe /resource:fixture.html,fixture /resource:fixture.js,fixtureJS
if errorlevel 1 exit /b 1
start "" /wait LocalTest.exe
echo Results: "%LOCALAPPDATA%\BiliMusicDesk\fixture\test.txt"
