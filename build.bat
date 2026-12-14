@echo off
rem Rebuild the Windows player (Build\Windows\GreenCityMayor.exe) and start it.
rem Close the Unity editor first. The editor and this build cannot use the project at the same time.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\build-windows.ps1" -Launch
if errorlevel 1 pause
