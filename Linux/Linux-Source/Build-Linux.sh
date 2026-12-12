#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
project_dir="$(cd -- "$script_dir/.." && pwd)"
linux_dir="$project_dir"
temp_dir="$(mktemp -d)"
trap 'rm -rf "$temp_dir"' EXIT
python_cmd="${PYTHON:-python3}"

if ! command -v "$python_cmd" >/dev/null 2>&1; then
  echo 'Python 3 bulunamadı.' >&2
  exit 1
fi
if ! "$python_cmd" -c 'import tkinter, tkinter.ttk, tkinter.simpledialog' >/dev/null 2>&1; then
  echo 'Python Tkinter/Tcl-Tk bulunamadı. CachyOS için python-tkinter paketini kur.' >&2
  exit 1
fi
for tool in curl sha256sum; do
  if ! command -v "$tool" >/dev/null 2>&1; then echo "Gerekli komut bulunamadı: $tool" >&2; exit 1; fi
done

"$python_cmd" -m venv "$temp_dir/venv"
"$temp_dir/venv/bin/python" -m pip install --upgrade pip
"$temp_dir/venv/bin/python" -m pip install -r "$script_dir/requirements.txt"
"$temp_dir/venv/bin/pyinstaller" --noconfirm --clean --onefile --windowed \
  --name PulseControllerStudio \
  --hidden-import tkinter.simpledialog \
  --collect-all evdev \
  --distpath "$temp_dir/dist" \
  --workpath "$temp_dir/work" \
  --specpath "$temp_dir" \
  "$script_dir/pulse_controller_linux.py"

appimagetool="$temp_dir/appimagetool-x86_64.AppImage"
appimagetool_url='https://github.com/AppImage/appimagetool/releases/download/1.9.1/appimagetool-x86_64.AppImage'
appimagetool_sha256='ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0'
curl --fail --location --retry 3 "$appimagetool_url" --output "$appimagetool"
echo "$appimagetool_sha256  $appimagetool" | sha256sum --check --status || {
  echo 'AppImage paketleme aracının SHA-256 doğrulaması başarısız oldu.' >&2
  exit 1
}
chmod 0755 "$appimagetool"

appdir="$temp_dir/PulseControllerStudio.AppDir"
mkdir -p "$appdir/usr/bin" "$appdir/usr/lib/pulse-controller-studio" "$appdir/usr/share/applications" "$appdir/usr/share/icons/hicolor/256x256/apps"
install -m 0755 "$temp_dir/dist/PulseControllerStudio" "$appdir/usr/bin/PulseControllerStudio"
install -m 0755 "$script_dir/Setup-Linux-Permissions.sh" "$appdir/usr/lib/pulse-controller-studio/Setup-Linux-Permissions.sh"
install -m 0644 "$script_dir/pulse-controller-studio.png" "$appdir/.DirIcon"
install -m 0644 "$script_dir/pulse-controller-studio.png" "$appdir/pulse-controller-studio.png"
install -m 0644 "$script_dir/pulse-controller-studio.png" "$appdir/usr/share/icons/hicolor/256x256/apps/pulse-controller-studio.png"
cat > "$appdir/AppRun" <<'APPRUN'
#!/usr/bin/env bash
set -euo pipefail
appdir="${APPDIR:-$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)}"
if [[ "${1:-}" == "--setup-uinput" ]]; then
  shift
  exec /usr/bin/bash "$appdir/usr/lib/pulse-controller-studio/Setup-Linux-Permissions.sh" "$@"
fi
exec "$appdir/usr/bin/PulseControllerStudio" "$@"
APPRUN
chmod 0755 "$appdir/AppRun"
cat > "$appdir/pulse-controller-studio.desktop" <<'DESKTOP'
[Desktop Entry]
Type=Application
Name=Pulse Controller Studio
Comment=Keyboard and controller input mapping
Exec=AppRun
Icon=pulse-controller-studio
Categories=Game;
Terminal=false
DESKTOP
install -m 0644 "$appdir/pulse-controller-studio.desktop" "$appdir/usr/share/applications/pulse-controller-studio.desktop"

rm -f "$linux_dir/PulseControllerStudio-Linux-Installer.run" "$linux_dir/PulseControllerStudio-Linux-x86_64.tar.gz"
rm -rf "$linux_dir/PulseControllerStudio-Linux"
image_tmp="$temp_dir/PulseControllerStudio-x86_64.AppImage"
ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$appimagetool" -n "$appdir" "$image_tmp"
chmod 0755 "$image_tmp"
mv -f "$image_tmp" "$linux_dir/PulseControllerStudio-x86_64.AppImage"
echo "Hazır: $linux_dir/PulseControllerStudio-x86_64.AppImage"
