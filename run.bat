@echo off
if not exist "%~dp0dist\CrosshairStudio.exe" (
    call "%~dp0build.bat"
    if errorlevel 1 exit /b %errorlevel%
)
start "" "%~dp0dist\CrosshairStudio.exe"
