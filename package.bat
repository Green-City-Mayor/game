@echo off
rem Build the WebGL player and pack an itch.io zip under Build\. Does not upload.
rem Close the Unity editor first. The editor and this build cannot use the project at the same time.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\package-webgl.ps1"
if errorlevel 1 pause
