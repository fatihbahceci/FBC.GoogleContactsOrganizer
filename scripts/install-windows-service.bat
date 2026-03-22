@echo off
REM ============================================================
REM  Install FBC.GoogleContactsOrganizer as a Windows Service
REM  Run this script as Administrator
REM ============================================================

set SERVICE_NAME=FBC.GoogleContactsOrganizer
set DISPLAY_NAME=FBC Google Contacts Organizer
set EXE_PATH=%~dp0..\FBC.GoogleContactsOrganizer.exe

echo Installing %SERVICE_NAME%...
sc create "%SERVICE_NAME%" binPath="%EXE_PATH%" start=auto DisplayName="%DISPLAY_NAME%"
sc description "%SERVICE_NAME%" "Google Contacts management and organization tool"
sc start "%SERVICE_NAME%"
echo.
echo Service installed and started.
echo URL: http://localhost:5062
pause
