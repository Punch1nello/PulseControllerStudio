#!/usr/bin/env bash
set -euo pipefail

group_name="pulse-controller-studio"
show_error() {
  local message="$1"
  if command -v kdialog >/dev/null 2>&1; then
    kdialog --title 'Pulse Controller Studio' --error "$message"
  elif command -v zenity >/dev/null 2>&1; then
    zenity --title='Pulse Controller Studio' --error --text="$message"
  else
    printf '%s\n' "$message" >&2
  fi
}
show_info() {
  local message="$1"
  if command -v kdialog >/dev/null 2>&1; then
    kdialog --title 'Pulse Controller Studio' --msgbox "$message"
  elif command -v zenity >/dev/null 2>&1; then
    zenity --title='Pulse Controller Studio' --info --text="$message"
  else
    printf '%s\n' "$message"
  fi
}

if [[ "${1:-}" == "--root" ]]; then
  [[ $EUID -eq 0 ]] || { echo 'Yönetici aşaması root yetkisiyle başlatılmalı.' >&2; exit 1; }
  user_name="${2:-}"
  [[ "$user_name" =~ ^[a-z_][a-z0-9_-]*\$?$ ]] || { echo 'Kullanıcı adı geçersiz.' >&2; exit 1; }
  id "$user_name" >/dev/null
else
  [[ $EUID -ne 0 ]] || { echo 'Yardımcıyı normal kullanıcı hesabından başlat.' >&2; exit 1; }
  user_name="${SUDO_USER:-${USER:-}}"
  [[ -n "$user_name" ]] || { echo 'Etkin kullanıcı belirlenemedi.' >&2; exit 1; }
  auth_script="$(mktemp /tmp/pulse-controller-studio-setup.XXXXXX.sh)" || {
    show_error 'İzin kurulum dosyası geçici konuma kopyalanamadı.'
    exit 1
  }
  askpass_script=""
  trap 'rm -f -- "$auth_script" "$askpass_script"' EXIT
  if ! cp -- "$0" "$auth_script"; then
    show_error 'İzin kurulum dosyası geçici konuma kopyalanamadı.'
    exit 1
  fi

  if command -v pkexec >/dev/null 2>&1; then
    if pkexec /usr/bin/bash "$auth_script" --root "$user_name"; then
      show_info 'İzinler ayarlandı. Etkinleşmesi için oturumu kapatıp yeniden aç.'
      exit 0
    else
      pkexec_status=$?
    fi
    if [[ $pkexec_status -ne 126 && $pkexec_status -ne 127 ]]; then
      show_error 'İzin kurulumu tamamlanamadı veya yönetici onayı iptal edildi.'
      exit "$pkexec_status"
    fi
  fi
  if ! command -v sudo >/dev/null 2>&1; then
    show_error 'Grafiksel yönetici izni alınamadı. Bu bilgisayarda Polkit veya sudo yetkilendirmesi bulunamadı.'
    exit 1
  fi
  if [[ -t 0 ]]; then
    if sudo -- /usr/bin/bash "$auth_script" --root "$user_name"; then
      show_info 'İzinler ayarlandı. Etkinleşmesi için oturumu kapatıp yeniden aç.'
      exit 0
    else
      status=$?
      show_error 'İzin kurulumu tamamlanamadı veya iptal edildi.'
      exit "$status"
    fi
  fi

  askpass_script="$(mktemp /tmp/pulse-controller-studio-askpass.XXXXXX)" || {
    show_error 'Grafiksel parola penceresi başlatılamadı.'
    exit 1
  }
  cat >"$askpass_script" <<'ASKPASS'
#!/usr/bin/env bash
if command -v kdialog >/dev/null 2>&1; then
  exec kdialog --title 'Pulse Controller Studio' --password 'Yönetici parolası'
elif command -v zenity >/dev/null 2>&1; then
  exec zenity --title='Pulse Controller Studio' --password --text='Yönetici parolası'
fi
exit 1
ASKPASS
  chmod 0700 "$askpass_script"
  if SUDO_ASKPASS="$askpass_script" sudo -A -- /usr/bin/bash "$auth_script" --root "$user_name"; then
    show_info 'İzinler ayarlandı. Etkinleşmesi için oturumu kapatıp yeniden aç.'
    exit 0
  else
    status=$?
    show_error 'İzin kurulumu tamamlanamadı veya parola doğrulaması iptal edildi.'
    exit "$status"
  fi
fi

groupadd --force "$group_name"
usermod -aG "$group_name" "$user_name"
cat >/etc/udev/rules.d/70-pulse-controller-studio.rules <<EOF
KERNEL=="uinput", MODE="0660", GROUP="$group_name", OPTIONS+="static_node=uinput"
SUBSYSTEM=="input", KERNEL=="event*", ENV{ID_INPUT_KEYBOARD}=="1", MODE="0660", GROUP="$group_name"
SUBSYSTEM=="input", KERNEL=="event*", ENV{ID_INPUT_JOYSTICK}=="1", MODE="0660", GROUP="$group_name"
SUBSYSTEM=="leds", KERNEL=="*054C*:*", RUN+="/usr/bin/chgrp $group_name /sys%p/brightness", RUN+="/usr/bin/chmod 0664 /sys%p/brightness", RUN+="/usr/bin/chgrp $group_name /sys%p/multi_intensity", RUN+="/usr/bin/chmod 0664 /sys%p/multi_intensity"
EOF
echo uinput >/etc/modules-load.d/pulse-controller-studio.conf
modprobe uinput
udevadm control --reload-rules
udevadm trigger --subsystem-match=input
udevadm trigger --subsystem-match=misc
udevadm trigger --subsystem-match=leds
echo "İzinler ayarlandı ($user_name). Etkinleşmesi için oturumu kapatıp yeniden aç."
