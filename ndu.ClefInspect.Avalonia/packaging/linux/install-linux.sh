#!/usr/bin/env bash
# User-level install of the ClefInspect desktop entry + .clef file association.
#
# Usage:  ./install-linux.sh [path-to-install-dir]
#
# path-to-install-dir is the folder that contains the extracted ClefInspect
# executable (defaults to the directory this script lives in, i.e. an extracted
# self-contained build that includes the packaging files).
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
APP_DIR="${1:-$SCRIPT_DIR}"
EXE="$APP_DIR/ClefInspect"

if [[ ! -x "$EXE" ]]; then
  echo "error: ClefInspect executable not found at: $EXE" >&2
  echo "       pass the install directory as the first argument." >&2
  exit 1
fi

DATA_HOME="${XDG_DATA_HOME:-$HOME/.local/share}"
APPS_DIR="$DATA_HOME/applications"
MIME_DIR="$DATA_HOME/mime"
ICON_DIR="$DATA_HOME/icons/hicolor/scalable/apps"

mkdir -p "$APPS_DIR" "$MIME_DIR/packages" "$ICON_DIR"

# Desktop entry with an absolute Exec so it works regardless of PATH.
sed "s|^Exec=ClefInspect|Exec=\"$EXE\"|" "$SCRIPT_DIR/clefinspect.desktop" \
  > "$APPS_DIR/clefinspect.desktop"

# MIME type for *.clef.
cp "$SCRIPT_DIR/clefinspect.xml" "$MIME_DIR/packages/clefinspect.xml"

# Optional icon (ship clefinspect.svg next to this script to use it).
if [[ -f "$SCRIPT_DIR/clefinspect.svg" ]]; then
  cp "$SCRIPT_DIR/clefinspect.svg" "$ICON_DIR/clefinspect.svg"
fi

# Refresh the desktop/MIME caches (best-effort; not all tools are always present).
command -v update-mime-database     >/dev/null 2>&1 && update-mime-database "$MIME_DIR" || true
command -v update-desktop-database  >/dev/null 2>&1 && update-desktop-database "$APPS_DIR" || true
command -v gtk-update-icon-cache    >/dev/null 2>&1 && gtk-update-icon-cache "$DATA_HOME/icons/hicolor" || true

# Make ClefInspect the default handler for .clef files.
command -v xdg-mime >/dev/null 2>&1 && xdg-mime default clefinspect.desktop application/x-clef || true

echo "Installed:"
echo "  $APPS_DIR/clefinspect.desktop"
echo "  $MIME_DIR/packages/clefinspect.xml"
echo "ClefInspect is now in your app launcher and set as the default for *.clef files."
echo "Use 'Open With' to associate *.json if desired."
