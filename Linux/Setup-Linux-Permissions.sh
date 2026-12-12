#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
appimage="$script_dir/PulseControllerStudio-x86_64.AppImage"

if [[ ! -f "$appimage" ]]; then
  printf 'AppImage bulunamadı veya çalıştırılabilir değil: %s\n' "$appimage" >&2
  exit 1
fi

chmod +x "$appimage"
exec env APPIMAGE_EXTRACT_AND_RUN=1 "$appimage" --setup-uinput
