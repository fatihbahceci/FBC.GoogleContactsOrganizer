@echo off
REM ============================================================
REM  Uninstall FBC.GoogleContactsOrganizer Windows Service
REM  Run this script as Administrator
REM ============================================================

set SERVICE_NAME=FBC.GoogleContactsOrganizer

echo Stopping %SERVICE_NAME%...
sc stop "%SERVICE_NAME%"
timeout /t 3 /nobreak >nul
echo Removing %SERVICE_NAME%...
sc delete "%SERVICE_NAME%"
echo.
echo Service removed.
pause
