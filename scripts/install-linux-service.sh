#!/bin/bash
# ============================================================
#  Install FBC.GoogleContactsOrganizer as a Linux systemd service
#  Run this script as root or with sudo
# ============================================================

SERVICE_NAME="fbc-google-contacts-organizer"
INSTALL_DIR="$(cd "$(dirname "$0")/.." && pwd)"
EXE_PATH="$INSTALL_DIR/FBC.GoogleContactsOrganizer"
SERVICE_USER="${1:-www-data}"

echo "Installing $SERVICE_NAME..."
echo "Install directory: $INSTALL_DIR"
echo "Service user: $SERVICE_USER"

# Make executable
chmod +x "$EXE_PATH"

# Create systemd service file
cat > /etc/systemd/system/${SERVICE_NAME}.service <<EOF
[Unit]
Description=FBC Google Contacts Organizer
After=network.target

[Service]
Type=notify
WorkingDirectory=$INSTALL_DIR
ExecStart=$EXE_PATH
Restart=always
RestartSec=10
User=$SERVICE_USER
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://0.0.0.0:5062

[Install]
WantedBy=multi-user.target
EOF

systemctl daemon-reload
systemctl enable ${SERVICE_NAME}
systemctl start ${SERVICE_NAME}

echo ""
echo "Service installed and started."
echo "URL: http://localhost:5062"
echo ""
echo "Commands:"
echo "  sudo systemctl status ${SERVICE_NAME}"
echo "  sudo systemctl stop ${SERVICE_NAME}"
echo "  sudo systemctl restart ${SERVICE_NAME}"
echo "  sudo journalctl -u ${SERVICE_NAME} -f"
