@echo off
REM Double-click wrapper: builds and starts the GeoLocation API in Docker Desktop.
REM Pass-through args, e.g.  install.bat -Down   or   install.bat -Reset
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" %*
pause
