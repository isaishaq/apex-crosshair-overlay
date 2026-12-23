@echo off
if not exist "%~dp0dist\ApexCrosshair.exe" (
    call "%~dp0build.bat"
    if errorlevel 1 exit /b %errorlevel%
)
start "" "%~dp0dist\ApexCrosshair.exe"
