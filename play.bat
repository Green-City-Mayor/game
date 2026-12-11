@echo off
rem Play the last local Windows build. Double-click this, or run it from the repo root.
rem To rebuild first, use build.bat.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\launch-windows.ps1"
if errorlevel 1 pause
