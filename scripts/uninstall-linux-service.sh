#!/bin/bash
# ============================================================
#  Uninstall FBC.GoogleContactsOrganizer Linux systemd service
#  Run this script as root or with sudo
# ============================================================

SERVICE_NAME="fbc-google-contacts-organizer"

echo "Stopping $SERVICE_NAME..."
systemctl stop ${SERVICE_NAME} 2>/dev/null
systemctl disable ${SERVICE_NAME} 2>/dev/null

echo "Removing service file..."
rm -f /etc/systemd/system/${SERVICE_NAME}.service
systemctl daemon-reload

echo ""
echo "Service removed."
