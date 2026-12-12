#!/usr/bin/env python3
"""Pulse Controller Studio for Linux (evdev/uinput)."""
import colorsys
import json
import math
import os
import queue
import re
import shutil
import subprocess
import sys
import threading
import time
import tkinter as tk
from tkinter import colorchooser, messagebox, ttk
from pathlib import Path

try:
    from evdev import AbsInfo, InputDevice, UInput, ecodes, list_devices
except ImportError:
    AbsInfo = InputDevice = UInput = None


APP = "Pulse Controller Studio"
CONFIG_ROOT = Path(os.environ.get("XDG_CONFIG_HOME", Path.home() / ".config")).expanduser()
CONFIG = CONFIG_ROOT / "pulse-controller-studio" / "profiles.json"
SETTINGS_CONFIG = CONFIG.with_name("settings.json")
BUTTONS = {"A": "BTN_SOUTH", "B": "BTN_EAST", "X": "BTN_WEST", "Y": "BTN_NORTH",
           "LB": "BTN_TL", "RB": "BTN_TR", "Sol çubuk basışı": "BTN_THUMBL",
           "Sağ çubuk basışı": "BTN_THUMBR", "Görünüm": "BTN_SELECT", "Menü": "BTN_START"}
ACTIONS = ["A", "B", "X", "Y", "LB", "RB", "LT", "RT", "D-pad yukarı", "D-pad aşağı",
           "D-pad sol", "D-pad sağ", "Sol çubuk yukarı", "Sol çubuk aşağı", "Sol çubuk sol",
           "Sol çubuk sağ", "Sağ çubuk yukarı", "Sağ çubuk aşağı", "Sağ çubuk sol",
           "Sağ çubuk sağ", "Sol çubuk basışı", "Sağ çubuk basışı", "Görünüm", "Menü", "Devre dışı"]
CONTROLLER_CONTROLS = [action for action in ACTIONS if action != "Devre dışı"]
KEY_CHOICES = ["W", "A", "S", "D", "Space", "E", "Q", "R", "F", "G", "LeftShift", "LeftCtrl", "LeftAlt",
               "Tab", "Enter", "Up", "Down", "Left", "Right", "I", "J", "K", "L", "C", "V", "1", "2", "3", "4"]
MOUSE_CHOICES = ["Fare sol tık", "Fare sağ tık", "Fare orta tık", "Fare yan tuş 1", "Fare yan tuş 2",
                 "Fare tekerlek yukarı", "Fare tekerlek aşağı", "Fare hareketi sol", "Fare hareketi sağ",
                 "Fare hareketi yukarı", "Fare hareketi aşağı"]
DEVICE_TYPES = ["Klavye", "Klavye + Fare", "PlayStation", "Xbox"]
CONTROLLER_INPUTS = list(CONTROLLER_CONTROLS)
KEY_TO_EVDEV = {"Space": "KEY_SPACE", "Enter": "KEY_ENTER", "LeftShift": "KEY_LEFTSHIFT", "LeftCtrl": "KEY_LEFTCTRL",
                "LeftAlt": "KEY_LEFTALT", "RightShift": "KEY_RIGHTSHIFT", "RightCtrl": "KEY_RIGHTCTRL", "RightAlt": "KEY_RIGHTALT",
                "Up": "KEY_UP", "Down": "KEY_DOWN", "Left": "KEY_LEFT", "Right": "KEY_RIGHT"}
EVDEV_TO_KEY = {value: key for key, value in KEY_TO_EVDEV.items()}
DEFAULTS = {
    "W": "Sol çubuk yukarı", "S": "Sol çubuk aşağı", "A": "Sol çubuk sol", "D": "Sol çubuk sağ",
    "Up": "Sağ çubuk yukarı", "Down": "Sağ çubuk aşağı", "Left": "Sağ çubuk sol", "Right": "Sağ çubuk sağ",
    "Space": "A", "E": "B", "Q": "X", "R": "Y", "LeftShift": "LB", "LeftCtrl": "LT", "F": "RB", "G": "RT",
    "Tab": "Görünüm", "Enter": "Menü", "I": "D-pad yukarı", "K": "D-pad aşağı", "J": "D-pad sol", "L": "D-pad sağ",
    "C": "Sol çubuk basışı", "V": "Sağ çubuk basışı"
}
INPUT_TYPES = list(DEVICE_TYPES)
OUTPUT_TYPES = ["Klavye", "PlayStation", "Xbox"]
PS_NAMES = {"A": "Çarpı", "B": "Daire", "X": "Kare", "Y": "Üçgen", "LB": "L1", "RB": "R1", "LT": "L2", "RT": "R2",
            "Görünüm": "Create / Share", "Menü": "Options", "Sol çubuk basışı": "L3", "Sağ çubuk basışı": "R3"}
PS_CANONICAL = {value: key for key, value in PS_NAMES.items()}


def route_key(input_type, output_type):
    return f"{input_type}|{output_type}"


def canonical_control(device_type, control):
    return PS_CANONICAL.get(control, control) if device_type == "PlayStation" else control


def control_name(device_type, control):
    return PS_NAMES.get(control, control) if device_type == "PlayStation" else control


def keyboard_for_control(control):
    return {"Sol çubuk yukarı": "W", "Sol çubuk aşağı": "S", "Sol çubuk sol": "A", "Sol çubuk sağ": "D",
            "Sağ çubuk yukarı": "Up", "Sağ çubuk aşağı": "Down", "Sağ çubuk sol": "Left", "Sağ çubuk sağ": "Right",
            "A": "Space", "B": "E", "X": "Q", "Y": "R", "LB": "LeftShift", "LT": "LeftCtrl", "RB": "F", "RT": "G",
            "Görünüm": "Tab", "Menü": "Enter", "D-pad yukarı": "I", "D-pad aşağı": "K", "D-pad sol": "J", "D-pad sağ": "L",
            "Sol çubuk basışı": "C", "Sağ çubuk basışı": "V"}.get(control, "None")


def tk_key_name(keysym):
    names = {"space": "Space", "Return": "Enter", "Tab": "Tab", "Shift_L": "LeftShift",
             "Control_L": "LeftCtrl", "Alt_L": "LeftAlt", "Up": "Up", "Down": "Down", "Left": "Left", "Right": "Right"}
    key = names.get(keysym, keysym.upper())
    return key if key in KEY_CHOICES else None
CONTROLLER_BUTTONS = {}
if UInput:
    for control, code_name_value in {
        "A": "BTN_SOUTH", "B": "BTN_EAST", "X": "BTN_WEST", "Y": "BTN_NORTH",
        "LB": "BTN_TL", "RB": "BTN_TR", "LT": "BTN_TL2", "RT": "BTN_TR2",
        "Sol çubuk basışı": "BTN_THUMBL", "Sağ çubuk basışı": "BTN_THUMBR", "Görünüm": "BTN_SELECT", "Menü": "BTN_START",
        "D-pad yukarı": "BTN_DPAD_UP", "D-pad aşağı": "BTN_DPAD_DOWN",
        "D-pad sol": "BTN_DPAD_LEFT", "D-pad sağ": "BTN_DPAD_RIGHT",
    }.items():
        code = getattr(ecodes, code_name_value, None)
        if code is not None: CONTROLLER_BUTTONS[code] = control

MOUSE_BUTTONS = {}
if UInput:
    for code_name_value, source in {
        "BTN_LEFT": "Fare sol tık", "BTN_RIGHT": "Fare sağ tık", "BTN_MIDDLE": "Fare orta tık",
        "BTN_SIDE": "Fare yan tuş 1", "BTN_EXTRA": "Fare yan tuş 2",
    }.items():
        code = getattr(ecodes, code_name_value, None)
        if code is not None: MOUSE_BUTTONS[code] = source


def default_mappings(input_type="Klavye", output_type="Xbox"):
    if input_type in ("Klavye", "Klavye + Fare"):
        rows = [{"input_type": input_type, "input": key, "output_type": output_type,
                 "output": key if output_type == "Klavye" else control_name(output_type, action)}
                for key, action in DEFAULTS.items()]
        if input_type == "Klavye + Fare":
            mouse_defaults = {
                "Fare sol tık": "RT", "Fare sağ tık": "LT", "Fare orta tık": "RB",
                "Fare yan tuş 1": "LB", "Fare yan tuş 2": "A",
                "Fare tekerlek yukarı": "D-pad yukarı", "Fare tekerlek aşağı": "D-pad aşağı",
                "Fare hareketi sol": "Sağ çubuk sol", "Fare hareketi sağ": "Sağ çubuk sağ",
                "Fare hareketi yukarı": "Sağ çubuk yukarı", "Fare hareketi aşağı": "Sağ çubuk aşağı",
            }
            for source, action in mouse_defaults.items():
                target = keyboard_for_control(action) if output_type == "Klavye" else control_name(output_type, action)
                rows.append({"input_type": input_type, "input": source, "output_type": output_type, "output": target})
        return rows
    rows = []
    for control in CONTROLLER_CONTROLS:
        source = control_name(input_type, control)
        if output_type == "Klavye":
            target = keyboard_for_control(control)
        else:
            target = control_name(output_type, control)
        rows.append({"input_type": input_type, "input": source, "output_type": output_type, "output": target})
    return rows


def default_profile_mappings():
    return [row for input_type in DEVICE_TYPES for output_type in OUTPUT_TYPES
            for row in default_mappings(input_type, output_type)]


def normalize_key_name(value):
    value = str(value or "")
    if value.startswith("KEY_"):
        return EVDEV_TO_KEY.get(value, value.removeprefix("KEY_").title() if len(value) > 4 else value)
    return value


def normalize_action(value):
    aliases = {"View": "Görünüm", "Menu": "Menü", "L3": "Sol çubuk basışı", "R3": "Sağ çubuk basışı"}
    return aliases.get(str(value), str(value))


def normalize_profiles(data):
    if not isinstance(data, dict) or not data:
        return {"Standart": default_profile_mappings()}
    profiles = {}
    for name, entries in data.items():
        rows = []
        if isinstance(entries, dict):
            for key, action in entries.items():
                source = normalize_key_name(key)
                rows.append({"input_type": "Klavye", "input": source, "output_type": "Xbox", "output": normalize_action(action)})
        elif isinstance(entries, list):
            for row in entries:
                if not isinstance(row, dict): continue
                input_type = row.get("input_type", "Klavye")
                if input_type == "Kontrolcü": input_type = "Xbox"
                if input_type not in DEVICE_TYPES: input_type = "Xbox" if input_type else "Klavye"
                source = row.get("input", "")
                if input_type in ("Klavye", "Klavye + Fare") and source:
                    source = normalize_key_name(source)
                elif input_type in ("PlayStation", "Xbox") and source:
                    source = str(source)
                    if source.startswith("K") and ":" in source and source[1:source.index(":")].isdigit(): source = source.split(":", 1)[1]
                    source = control_name(input_type, canonical_control(input_type, normalize_action(source)))
                output = row.get("output", "A")
                output_type = row.get("output_type", "Kontrolcü")
                if output_type == "Kontrolcü": output_type = "Xbox"
                if output_type not in OUTPUT_TYPES: output_type = "Xbox"
                if output_type == "Klavye" and output:
                    output = normalize_key_name(output)
                else:
                    output = control_name(output_type, canonical_control(output_type, normalize_action(output)))
                rows.append({"input_type": input_type, "input": source,
                             "output_type": output_type, "output": output})
        profiles[name] = rows or default_profile_mappings()
    return profiles


def code_name(code):
    names = ecodes.keys.get(code, ["KEY_UNKNOWN"])
    value = names[0] if isinstance(names, list) else names
    return normalize_key_name(value) if value.startswith("KEY_") else value


def controller_device_type(dev):
    name = (getattr(dev, "name", "") or "").casefold()
    vendor = getattr(getattr(dev, "info", None), "vendor", 0)
    if vendor == 0x054C or any(word in name for word in ("playstation", "dualshock", "dualsense", "sony")):
        return "PlayStation"
    return "Xbox"


def sony_lightbar_groups():
    """Return Linux kernel LED interfaces exposed by supported Sony pads."""
    groups = {}
    root = Path("/sys/class/leds")
    try:
        entries = list(root.iterdir())
    except OSError:
        return groups
    for entry in entries:
        name = entry.name
        match = re.search(r"(000[35]:054C:[0-9A-Fa-f]{4}[.]\d+)(?::(.*))?$", name)
        if not match:
            continue
        key, channel = match.group(1), (match.group(2) or "").casefold()
        resolved = entry
        channels = groups.setdefault(key, {})
        channels[channel] = resolved
    return groups


def desktop_exec(path):
    value = str(path).replace("\\", "\\\\").replace('"', '\\"').replace("$", "\\$").replace("`", "\\`")
    return '"' + value + '"'


def desktop_directory():
    config = Path.home() / ".config" / "user-dirs.dirs"
    try:
        for line in config.read_text(encoding="utf-8").splitlines():
            if line.startswith("XDG_DESKTOP_DIR="):
                value = line.split("=", 1)[1].strip().strip('"')
                value = value.replace("$HOME", str(Path.home()))
                return Path(os.path.expandvars(value)).expanduser()
    except OSError:
        pass
    for candidate in (Path.home() / "Desktop", Path.home() / "Masaüstü"):
        if candidate.is_dir():
            return candidate
    return Path.home() / "Desktop"


class Pad:
    def __init__(self, output_type="Xbox"):
        self.pressed = set()
        self.keyboard_pressed = set()
        self.lock = threading.Lock()
        self.device = None
        if output_type != "Klavye":
            buttons = [getattr(ecodes, name) for name in BUTTONS.values()]
            buttons.extend(getattr(ecodes, name) for name in ("BTN_TL2", "BTN_TR2", "BTN_DPAD_UP", "BTN_DPAD_DOWN", "BTN_DPAD_LEFT", "BTN_DPAD_RIGHT"))
            self.device = UInput({
                ecodes.EV_KEY: buttons,
                ecodes.EV_ABS: [
                    (ecodes.ABS_X, AbsInfo(0, -32768, 32767, 0, 0, 0)),
                    (ecodes.ABS_Y, AbsInfo(0, -32768, 32767, 0, 0, 0)),
                    (ecodes.ABS_RX, AbsInfo(0, -32768, 32767, 0, 0, 0)),
                    (ecodes.ABS_RY, AbsInfo(0, -32768, 32767, 0, 0, 0)),
                    (ecodes.ABS_Z, AbsInfo(0, 0, 255, 0, 0, 0)),
                    (ecodes.ABS_RZ, AbsInfo(0, 0, 255, 0, 0, 0)),
                    (ecodes.ABS_HAT0X, AbsInfo(0, -1, 1, 0, 0, 0)),
                    (ecodes.ABS_HAT0Y, AbsInfo(0, -1, 1, 0, 0, 0)),
                ],
            }, name=f"Pulse Controller Studio Virtual {output_type}",
               vendor=0x054C if output_type == "PlayStation" else 0x045E,
               product=0x05C4 if output_type == "PlayStation" else 0x028E,
               version=1, bustype=ecodes.BUS_USB)
        self.keyboard = UInput({ecodes.EV_KEY: list(ecodes.keys)},
                               name="Pulse Controller Studio Virtual Keyboard")

    def sync_controller_actions(self, actions):
        if self.device is None: return
        with self.lock:
            self.pressed = set(actions)
            for name, button in BUTTONS.items():
                self.device.write(ecodes.EV_KEY, getattr(ecodes, button), int(name in self.pressed))
            axes = {
                ecodes.ABS_X: (-32767 if "Sol çubuk sol" in self.pressed else 32767 if "Sol çubuk sağ" in self.pressed else 0),
                ecodes.ABS_Y: (-32767 if "Sol çubuk yukarı" in self.pressed else 32767 if "Sol çubuk aşağı" in self.pressed else 0),
                ecodes.ABS_RX: (-32767 if "Sağ çubuk sol" in self.pressed else 32767 if "Sağ çubuk sağ" in self.pressed else 0),
                ecodes.ABS_RY: (-32767 if "Sağ çubuk yukarı" in self.pressed else 32767 if "Sağ çubuk aşağı" in self.pressed else 0),
                ecodes.ABS_Z: (255 if "LT" in self.pressed else 0), ecodes.ABS_RZ: (255 if "RT" in self.pressed else 0),
                ecodes.ABS_HAT0X: (-1 if "D-pad sol" in self.pressed else 1 if "D-pad sağ" in self.pressed else 0),
                ecodes.ABS_HAT0Y: (-1 if "D-pad yukarı" in self.pressed else 1 if "D-pad aşağı" in self.pressed else 0),
            }
            for axis, value in axes.items(): self.device.write(ecodes.EV_ABS, axis, value)
            self.device.syn()

    def forward_controller_event(self, event):
        if self.device is None: return
        try:
            with self.lock:
                self.device.write(event.type, event.code, event.value); self.device.syn()
        except (OSError, ValueError):
            pass

    def forward_keyboard_event(self, event):
        try:
            with self.lock:
                self.keyboard.write(event.type, event.code, event.value); self.keyboard.syn()
        except (OSError, ValueError):
            pass

    def sync_keyboard_outputs(self, keys):
        try:
            with self.lock:
                for key in self.keyboard_pressed - keys:
                    code = getattr(ecodes, KEY_TO_EVDEV.get(key, "KEY_" + key.upper()), None)
                    if code is not None: self.keyboard.write(ecodes.EV_KEY, code, 0)
                for key in keys - self.keyboard_pressed:
                    code = getattr(ecodes, KEY_TO_EVDEV.get(key, "KEY_" + key.upper()), None)
                    if code is not None: self.keyboard.write(ecodes.EV_KEY, code, 1)
                if self.keyboard_pressed != keys: self.keyboard.syn()
                self.keyboard_pressed = set(keys)
        except (OSError, ValueError):
            pass

    def close(self):
        if self.device is not None: self.device.close()
        self.keyboard.close()


class App(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title(APP)
        self.geometry("1180x820")
        self.minsize(980, 700)
        self.configure(bg="#090c12")
        self.profiles = self.load_profiles()
        self.active = tk.StringVar(value=next(iter(self.profiles)))
        self.profile_settings = self.load_settings()
        self.settings = self.profile_settings.setdefault(self.active.get(), self.default_settings())
        self.seed_all_default_routes()
        self.ensure_current_route()
        self.status = tk.StringVar(value="Sanal kol kapalı")
        self.running = False
        self.stop_event = threading.Event()
        self.devices = []
        self.pad = None
        self.source_lock = threading.Lock()
        self.pressed_sources = set()
        self.active_mappings = []
        self.visible_mappings = []
        self.errors = queue.Queue()
        self.mapping_activity = queue.Queue()
        self.pulse_lock = threading.Lock()
        self.pulse_expirations = {}
        self.current_page = "Kontrol merkezi"
        self.lighting_tick_id = None
        self.lighting_phase = 0.0
        self.build()
        self.protocol("WM_DELETE_WINDOW", self.close)
        self.after(250, self.check_errors)
        self.after(500, self.run_first_launch_setup)

    def load_profiles(self):
        try:
            data = json.loads(CONFIG.read_text(encoding="utf-8"))
            return normalize_profiles(data)
        except (OSError, ValueError):
            return normalize_profiles(None)

    def save(self):
        CONFIG.parent.mkdir(parents=True, exist_ok=True)
        CONFIG.write_text(json.dumps(self.profiles, ensure_ascii=False, indent=2), encoding="utf-8")

    def load_settings(self):
        profiles = {}
        try:
            loaded = json.loads(SETTINGS_CONFIG.read_text(encoding="utf-8"))
            if isinstance(loaded, dict):
                for name, values in loaded.items():
                    if isinstance(values, dict):
                        profile_values = self.default_settings(); profile_values.update({key: value for key, value in values.items() if key in profile_values})
                        if any(key in values for key in profile_values): profiles[name] = profile_values
                if not profiles and any(key in loaded for key in self.default_settings()):
                    profile_values = self.default_settings(); profile_values.update({key: value for key, value in loaded.items() if key in profile_values})
                    profiles["Standart"] = profile_values
        except (OSError, ValueError):
            pass
        return profiles

    def default_settings(self):
        return {"sensitivity": 50, "dead_zone": 8, "rumble": 70, "trigger_resistance": 55,
                "trigger_point": 20, "trigger_mode": "Direnç", "led_color": "#758CFF", "lighting_scene": "Sabit",
                "mapping_input_type": "Klavye", "mapping_output_type": "Xbox", "configured_routes": []}

    def seed_all_default_routes(self):
        for name, rows in self.profiles.items():
            settings = self.profile_settings.setdefault(name, self.default_settings())
            routes = settings.setdefault("configured_routes", [])
            for input_type in DEVICE_TYPES:
                for output_type in OUTPUT_TYPES:
                    key = route_key(input_type, output_type)
                    exists = any(route_key(row["input_type"], row["output_type"]) == key for row in rows)
                    if key not in routes:
                        if not exists:
                            rows.extend(default_mappings(input_type, output_type))
                        routes.append(key)
                    elif not exists:
                        # Repair routes saved by older builds before mappings were populated.
                        rows.extend(default_mappings(input_type, output_type))
        self.save()
        self.save_settings()

    def install_appimage_copy(self, appimage):
        source = Path(appimage).expanduser().resolve()
        target = Path.home() / ".local" / "opt" / "pulse-controller-studio" / "PulseControllerStudio.AppImage"
        target.parent.mkdir(parents=True, exist_ok=True)
        if source != target.resolve():
            shutil.copy2(source, target)
            target.chmod(target.stat().st_mode | 0o111)
        return target

    def run_first_launch_setup(self):
        marker = CONFIG.parent / "first-run-complete"
        appimage = os.environ.get("APPIMAGE")
        if not appimage:
            candidate = Path(sys.argv[0]).expanduser()
            if candidate.suffix == ".AppImage":
                appimage = str(candidate.resolve())
            else:
                packaged = Path(__file__).resolve().parents[1] / "PulseControllerStudio-x86_64.AppImage"
                if packaged.is_file():
                    appimage = str(packaged)
        if marker.exists():
            if appimage:
                try:
                    installed = self.install_appimage_copy(appimage)
                    self.create_desktop_shortcuts(installed)
                except (OSError, shutil.Error):
                    pass
            return
        if not appimage:
            return
        answer = messagebox.askyesno(
            APP,
            "İlk kurulum\n\nUygulama ve Python bileşenleri bu AppImage dosyasının içindedir. Linux'ta bağlı kolları okuyup sanal kol oluşturmak için bir kez sistem izinleri ayarlanacak. Grafiksel yönetici onayı gerekir.\n\nKurulum bitince masaüstü kısayolu oluşturulur. Yeni izinlerin etkinleşmesi için oturumu kapatıp yeniden açmalısın. Başlayalım mı?",
            parent=self,
        )
        if not answer:
            return
        try:
            env = os.environ.copy()
            env["APPIMAGE_EXTRACT_AND_RUN"] = "1"
            result = subprocess.run([appimage, "--setup-uinput"], env=env, check=False)
            if result.returncode != 0:
                messagebox.showerror(APP, "İzin kurulumu tamamlanmadı. Bir sonraki açılışta yeniden deneyebilirsin.", parent=self)
                return
            marker.parent.mkdir(parents=True, exist_ok=True)
            marker.write_text("1\n", encoding="utf-8")
            installed = self.install_appimage_copy(appimage)
            self.create_desktop_shortcuts(installed)
            messagebox.showinfo(APP, "Kurulum tamamlandı. Başlatıcı masaüstüne ve uygulama menüsüne eklendi. Yeni izinlerin etkinleşmesi için oturumu kapatıp yeniden aç.", parent=self)
        except (OSError, subprocess.SubprocessError) as exc:
            messagebox.showerror(APP, f"İlk kurulum tamamlanamadı. Bir sonraki açılışta yeniden deneyebilirsin.\n\n{exc}", parent=self)

    def create_desktop_shortcuts(self, appimage):
        applications = Path(os.environ.get("XDG_DATA_HOME", Path.home() / ".local" / "share")) / "applications"
        applications.mkdir(parents=True, exist_ok=True)
        icon_name = "pulse-controller-studio"
        icon_source = None
        appdir = os.environ.get("APPDIR")
        if appdir:
            icon_source = Path(appdir) / "usr" / "share" / "icons" / "hicolor" / "256x256" / "apps" / "pulse-controller-studio.png"
        if icon_source is None or not icon_source.is_file():
            source_icon = Path(__file__).resolve().parent / "pulse-controller-studio.png"
            icon_source = source_icon if source_icon.is_file() else None
        if icon_source:
            icon_target = Path(os.environ.get("XDG_DATA_HOME", Path.home() / ".local" / "share")) / "icons" / "hicolor" / "256x256" / "apps" / "pulse-controller-studio.png"
            icon_target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(icon_source, icon_target)
        entry = "\n".join(("[Desktop Entry]", "Type=Application", "Name=Pulse Controller Studio", "Comment=Denetleyici tuş eşleme ve sanal kol", f"Exec={desktop_exec(appimage)}", f"Icon={icon_name}", "Categories=Game;Utility;", "Terminal=false", "StartupNotify=true", ""))
        launcher = applications / "pulse-controller-studio.desktop"
        launcher.write_text(entry, encoding="utf-8")
        launcher.chmod(0o755)
        desktop = desktop_directory()
        desktop.mkdir(parents=True, exist_ok=True)
        desktop_launcher = desktop / "Pulse Controller Studio.desktop"
        shutil.copy2(launcher, desktop_launcher)
        desktop_launcher.chmod(0o755)

    def ensure_current_route(self):
        if self.settings.get("mapping_input_type") not in DEVICE_TYPES: self.settings["mapping_input_type"] = "Klavye"
        if self.settings.get("mapping_output_type") not in OUTPUT_TYPES: self.settings["mapping_output_type"] = "Xbox"
        routes = self.settings.setdefault("configured_routes", [])
        rows = self.profiles[self.active.get()]
        key = route_key(self.settings["mapping_input_type"], self.settings["mapping_output_type"])
        if key not in routes:
            existing = [row for row in rows if route_key(row["input_type"], row["output_type"]) == key]
            if not existing: rows.extend(default_mappings(self.settings["mapping_input_type"], self.settings["mapping_output_type"]))
            routes.append(key)
        for row in rows:
            old_key = route_key(row["input_type"], row["output_type"])
            if old_key not in routes: routes.append(old_key)

    def current_route_rows(self):
        input_type = self.settings["mapping_input_type"]; output_type = self.settings["mapping_output_type"]
        return [row for row in self.profiles[self.active.get()] if row["input_type"] == input_type and row["output_type"] == output_type]

    def save_settings(self):
        SETTINGS_CONFIG.parent.mkdir(parents=True, exist_ok=True)
        SETTINGS_CONFIG.write_text(json.dumps(self.profile_settings, ensure_ascii=False, indent=2), encoding="utf-8")

    def build(self):
        style = ttk.Style(self)
        style.theme_use("clam")
        style.configure("Treeview", background="#10141d", foreground="#edf0f7", fieldbackground="#10141d", rowheight=34, borderwidth=0)
        style.configure("Treeview.Heading", background="#161b26", foreground="#b9c8e7", relief="flat", font=("Sans", 9, "bold"))
        style.map("Treeview", background=[("selected", "#2b3653")], foreground=[("selected", "white")])
        style.configure("TButton", background="#161b26", foreground="white", padding=(12, 8), borderwidth=0)
        style.map("TButton", background=[("active", "#34486b"), ("disabled", "#292d35")], foreground=[("disabled", "#717989")])
        style.configure("TCombobox", fieldbackground="#161b26", background="#161b26", foreground="white", arrowcolor="white", padding=6)
        style.map("TCombobox", fieldbackground=[("readonly", "#161b26")], foreground=[("readonly", "white")])
        style.configure("Nav.TButton", background="#0c0f16", foreground="#aeb6c7", anchor="w", padding=(16, 11), font=("Sans", 9, "bold"))
        style.configure("NavActive.TButton", background="#222b3d", foreground="white", anchor="w", padding=(16, 11), font=("Sans", 9, "bold"))

        shell = tk.Frame(self, bg="#090c12"); shell.pack(fill="both", expand=True)
        sidebar = tk.Frame(shell, bg="#0c0f16", width=228, padx=14, pady=14); sidebar.pack(side="left", fill="y"); sidebar.pack_propagate(False)
        brand = tk.Frame(sidebar, bg="#0c0f16", height=78); brand.pack(fill="x"); brand.pack_propagate(False)
        logo = tk.Canvas(brand, width=48, height=48, bg="#0c0f16", highlightthickness=0); logo.place(x=2, y=8)
        logo.create_rectangle(2, 2, 46, 46, fill="#202b40", outline="#536b9e", width=2)
        logo.create_line(7, 26, 13, 26, 17, 18, 21, 34, 26, 21, 30, 26, 41, 26, fill="#83d9ff", width=3, smooth=True)
        logo.create_oval(32, 12, 36, 16, fill="#aab8ff", outline=""); logo.create_oval(38, 17, 42, 21, fill="#aab8ff", outline="")
        tk.Label(brand, text="PULSE\nCONTROLLER STUDIO", bg="#0c0f16", fg="white", justify="left", font=("Sans", 10, "bold")).place(x=58, y=10)
        tk.Label(sidebar, text="ÇALIŞMA ALANI", bg="#0c0f16", fg="#697387", anchor="w", font=("Sans", 8, "bold")).pack(fill="x", pady=(8, 6))
        self.nav_buttons = {}
        for name in ("Kontrol merkezi", "Tuş atamaları", "Adaptif tetikler", "Işıklandırma", "Titreşim ve ses"):
            button = ttk.Button(sidebar, text="◈   " + name, style="Nav.TButton", command=lambda page=name: self.show_page(page))
            button.pack(fill="x", pady=2); self.nav_buttons[name] = button
        footer = tk.Frame(sidebar, bg="#10141d", padx=10, pady=10); footer.pack(side="bottom", fill="x")
        tk.Label(footer, text="●  Kol durumu kontrol merkezinde\n     Profiller bu bilgisayarda saklanır", bg="#10141d", fg="#8993a7", justify="left", font=("Sans", 8)).pack(anchor="w")

        right = tk.Frame(shell, bg="#090c12"); right.pack(side="left", fill="both", expand=True)
        header = tk.Frame(right, bg="#090c12", height=58, padx=25, pady=15); header.pack(fill="x"); header.pack_propagate(False)
        tk.Label(header, text="DENETLEYİCİ   /   YEREL PROFİL", bg="#090c12", fg="#8993a7", anchor="w", font=("Sans", 8, "bold")).pack(side="left")
        tk.Label(header, text="LINUX  ·  PULSE STUDIO", bg="#090c12", fg="#8993a7", anchor="e", font=("Sans", 8, "bold")).pack(side="right")
        self.page_area = tk.Frame(right, bg="#090c12"); self.page_area.pack(fill="both", expand=True)
        tk.Label(right, textvariable=self.status, anchor="w", bg="#10141d", fg="#c4ccdb", padx=28, pady=8).pack(fill="x", side="bottom")
        self.show_page("Kontrol merkezi")

    def show_page(self, name):
        self.current_page = name
        for page, button in self.nav_buttons.items(): button.configure(style="NavActive.TButton" if page == name else "Nav.TButton")
        for child in self.page_area.winfo_children(): child.destroy()
        title = tk.Label(self.page_area, text=name, bg="#090c12", fg="white", font=("Sans", 23, "bold"), anchor="w")
        title.pack(fill="x", padx=24, pady=(12, 0))
        description = "Düğme eşlemelerini düzenle; her profil kendi atamalarını saklar." if name == "Tuş atamaları" else "Denetleyici profillerini ve oyun çıkışını yapılandır."
        tk.Label(self.page_area, text=description, bg="#090c12", fg="#8993a7", anchor="w", font=("Sans", 9)).pack(fill="x", padx=26, pady=(1, 8))
        self.page_body = tk.Frame(self.page_area, bg="#090c12", padx=24, pady=8); self.page_body.pack(fill="both", expand=True)
        if name == "Tuş atamaları": self.build_mappings_page()
        elif name == "Adaptif tetikler": self.build_triggers_page()
        elif name == "Işıklandırma": self.build_lighting_page()
        elif name == "Titreşim ve ses": self.build_vibration_page()
        else: self.build_dashboard_page()

    def card(self, parent, title, expand=False):
        frame = tk.Frame(parent, bg="#10141d", highlightbackground="#262d3a", highlightthickness=1)
        frame.pack(fill="both" if expand else "x", expand=expand, pady=(0, 12))
        tk.Label(frame, text=title, bg="#10141d", fg="#e7ebf5", anchor="w", font=("Sans", 10, "bold")).pack(fill="x", padx=17, pady=(13, 8))
        body = tk.Frame(frame, bg="#10141d", padx=17, pady=0); body.pack(fill="both", expand=expand, pady=(0, 15))
        return frame, body

    def profile_controls(self, parent):
        _frame, body = self.card(parent, "PROFİLİN")
        row = tk.Frame(body, bg="#10141d"); row.pack(fill="x")
        tk.Label(row, text="Aktif profil", bg="#10141d", fg="#8993a7", font=("Sans", 9)).pack(side="left", padx=(0, 10))
        self.profile_box = ttk.Combobox(row, textvariable=self.active, values=list(self.profiles), state="readonly", width=24)
        self.profile_box.pack(side="left"); self.profile_box.bind("<<ComboboxSelected>>", self.select_profile)
        ttk.Button(row, text="+ Yeni profil", command=self.new_profile).pack(side="left", padx=(10, 4))
        ttk.Button(row, text="Kaydet", command=self.save_profile).pack(side="left", padx=4)
        ttk.Button(row, text="Sil", command=self.delete_profile).pack(side="left", padx=4)

    def save_profile(self):
        self.save(); self.save_settings(); self.status.set("Profil kaydedildi: " + self.active.get())

    def add_setting_slider(self, parent, title, key, maximum, disabled=False):
        row = tk.Frame(parent, bg="#10141d"); row.pack(fill="x", pady=(2, 8))
        value = tk.IntVar(value=int(self.settings.get(key, 0)))
        label = tk.Label(row, text=title, bg="#10141d", fg="#e2e7f1", anchor="w", font=("Sans", 9, "bold")); label.pack(fill="x")
        line = tk.Frame(row, bg="#10141d"); line.pack(fill="x", pady=(0, 1))
        number = tk.Label(line, text=f"{value.get()}%", bg="#10141d", fg="#b9c8e7", width=6, anchor="e"); number.pack(side="right")
        scale = tk.Scale(line, from_=0, to=maximum, orient="horizontal", variable=value, showvalue=False, resolution=1,
                         highlightthickness=0, bd=0, bg="#10141d", fg="white", troughcolor="#202b40", activebackground="#83d9ff",
                         state="disabled" if disabled else "normal", command=lambda amount: self.setting_changed(key, value, number))
        scale.pack(side="left", fill="x", expand=True)
        return scale

    def setting_changed(self, key, variable, label):
        self.settings[key] = int(float(variable.get())); label.configure(text=f"{variable.get()}%")
        self.save_settings()

    def build_dashboard_page(self):
        self.profile_controls(self.page_body)
        _frame, body = self.card(self.page_body, "BAĞLI KONTROLCÜ")
        row = tk.Frame(body, bg="#10141d"); row.pack(fill="x")
        self.device_status = tk.Label(row, text="Giriş aygıtları aranıyor…", bg="#10141d", fg="#70dca5", anchor="w", font=("Sans", 10, "bold")); self.device_status.pack(side="left", fill="x", expand=True)
        ttk.Button(row, text="Yenile", command=self.refresh_device_status).pack(side="right")
        self.refresh_device_status()
        _frame, body = self.card(self.page_body, "HIZLI AYARLAR")
        row = tk.Frame(body, bg="#10141d"); row.pack(fill="x")
        columns = ("sensitivity", "dead_zone", "rumble")
        titles = ("Çubuk hassasiyeti", "Ölü bölge", "Titreşim gücü")
        for col, title, key, maximum in zip(range(3), titles, columns, (100, 30, 100)):
            box = tk.Frame(row, bg="#10141d"); box.grid(row=0, column=col, sticky="ew", padx=(0, 16))
            self.add_setting_slider(box, title, key, maximum)
            row.grid_columnconfigure(col, weight=1)
        tk.Label(body, text="Işık rengi desteklenen PlayStation kollarına gönderilir. Titreşim profili kaydedilir.", bg="#10141d", fg="#8993a7", anchor="w", wraplength=850, justify="left").pack(fill="x", pady=(6, 0))

    def detect_devices(self):
        found = []
        if InputDevice is None: return found
        try: paths = list_devices()
        except OSError: return found
        for path in paths:
            try: dev = InputDevice(path)
            except OSError: continue
            try:
                if dev.name.startswith("Pulse Controller Studio Virtual"):
                    continue
                caps = dev.capabilities(absinfo=False); keys = caps.get(ecodes.EV_KEY, []); axes = caps.get(ecodes.EV_ABS, [])
                controller = any(code in CONTROLLER_BUTTONS for code in keys) or (ecodes.ABS_X in axes and ecodes.ABS_Y in axes)
                if controller: found.append((dev.name, controller_device_type(dev)))
            except OSError:
                pass
            finally: dev.close()
        return found

    def refresh_device_status(self):
        if not hasattr(self, "device_status") or not self.device_status.winfo_exists(): return
        devices = self.detect_devices()
        if devices:
            self.device_status.configure(text="   ·   ".join(f"{kind}: {name}" for name, kind in devices), fg="#70dca5")
        else:
            self.device_status.configure(text="Bağlı giriş aygıtı yok veya /dev/input erişimi yok", fg="#ecc070")

    def build_mappings_page(self):
        self.profile_controls(self.page_body)
        frame, body = self.card(self.page_body, "GİRİŞ → ÇIKIŞ EŞLEMELERİ", expand=True)
        tk.Label(body, text="Klavye + Fare, PlayStation ve Xbox girişleri standart eşlemelerle gelir. Fare düğmeleri, tekerlek ve hareket yönleri de özelleştirilebilir.", bg="#10141d", fg="#8993a7", anchor="w", justify="left", wraplength=900).pack(fill="x", pady=(0, 8))
        route = tk.Frame(body, bg="#10141d"); route.pack(fill="x", pady=(0, 8))
        tk.Label(route, text="GİRİŞ", bg="#10141d", fg="#b9c8e7", font=("Sans", 8, "bold")).pack(side="left")
        self.route_input = ttk.Combobox(route, values=INPUT_TYPES, state="readonly", width=18); self.route_input.set(self.settings["mapping_input_type"]); self.route_input.pack(side="left", padx=(8, 24))
        tk.Label(route, text="ÇIKIŞ", bg="#10141d", fg="#b9c8e7", font=("Sans", 8, "bold")).pack(side="left")
        self.route_output = ttk.Combobox(route, values=OUTPUT_TYPES, state="readonly", width=18); self.route_output.set(self.settings["mapping_output_type"]); self.route_output.pack(side="left", padx=8)
        self.route_input.bind("<<ComboboxSelected>>", self.change_mapping_route); self.route_output.bind("<<ComboboxSelected>>", self.change_mapping_route)
        self.map_status = tk.Label(body, text="Sanal aygıt kapalı", bg="#10141d", fg="#ecc070", anchor="w", font=("Sans", 9, "bold")); self.map_status.pack(fill="x", pady=(0, 8))
        table_frame = tk.Frame(body, bg="#10141d"); table_frame.pack(fill="both", expand=True)
        self.table = ttk.Treeview(table_frame, columns=("input", "output"), show="headings", selectmode="browse")
        for col, heading, width in (("input", "GİRİŞ TUŞU / DÜĞMESİ", 290), ("output", "ÇIKIŞ TUŞU / DÜĞMESİ", 300)):
            self.table.heading(col, text=heading); self.table.column(col, width=width, anchor="w", stretch=True)
        yscroll = ttk.Scrollbar(table_frame, orient="vertical", command=self.table.yview); self.table.configure(yscrollcommand=yscroll.set)
        self.table.pack(side="left", fill="both", expand=True); yscroll.pack(side="right", fill="y")
        controls = tk.Frame(body, bg="#10141d"); controls.pack(fill="x", pady=(10, 0))
        ttk.Button(controls, text="+ Özelleştirme ekle", command=lambda: self.edit_binding(-1)).pack(side="left")
        ttk.Button(controls, text="Seçileni düzenle", command=self.edit_selected_binding).pack(side="left", padx=6)
        ttk.Button(controls, text="Seçileni sil", command=self.remove_binding).pack(side="left", padx=6)
        ttk.Button(controls, text="Varsayılanlara sıfırla", command=self.reset_mappings).pack(side="left", padx=6)
        self.toggle = ttk.Button(controls, text="Eşlemeyi durdur" if self.running else "Eşlemeyi başlat", command=self.toggle_pad); self.toggle.pack(side="right")
        self.refresh()

    def change_mapping_route(self, _event=None):
        if self.running: self.toggle_pad()
        self.settings["mapping_input_type"] = self.route_input.get()
        self.settings["mapping_output_type"] = self.route_output.get()
        self.ensure_current_route(); self.save(); self.save_settings(); self.refresh_active_mappings()
        self.show_page("Tuş atamaları")

    def build_triggers_page(self):
        _frame, body = self.card(self.page_body, "ADAPTİF TETİKLER")
        self.add_setting_slider(body, "Tetik direnci", "trigger_resistance", 100, disabled=True)
        self.add_setting_slider(body, "Tetik noktası", "trigger_point", 100, disabled=True)
        row = tk.Frame(body, bg="#10141d"); row.pack(fill="x", pady=(2, 8))
        tk.Label(row, text="Tetik modu", bg="#10141d", fg="#e2e7f1", font=("Sans", 9, "bold")).pack(anchor="w")
        mode = ttk.Combobox(row, values=("Kapalı", "Direnç", "Hızlı tetik", "Silah", "Yay"), state="disabled", width=40)
        mode.set(self.settings.get("trigger_mode", "Direnç")); mode.pack(anchor="w", pady=(5, 0))
        self.unsupported_note(body, "Linux sanal kontrolcüsü standart uinput aygıtı kullanır. Adaptif tetikler Linux sürümünde uygulanamaz.")

    def build_lighting_page(self):
        _frame, body = self.card(self.page_body, "IŞIKLANDIRMA")
        row = tk.Frame(body, bg="#10141d"); row.pack(fill="x", pady=(4, 12))
        tk.Label(row, text="LED rengi", bg="#10141d", fg="#e2e7f1", font=("Sans", 9, "bold")).pack(side="left")
        self.led_color_button = tk.Button(row, text="Renk seç…", command=self.choose_led_color,
                                          bg=self.settings.get("led_color", "#758CFF"), fg="white", width=16)
        self.led_color_button.pack(side="left", padx=14)
        tk.Label(body, text="Işık sahnesi", bg="#10141d", fg="#e2e7f1", font=("Sans", 9, "bold")).pack(anchor="w")
        self.led_scene = ttk.Combobox(body, values=("Sabit", "Nefes", "Renk döngüsü", "Kapalı"), state="readonly", width=40)
        self.led_scene.set(self.settings.get("lighting_scene", "Sabit"))
        self.led_scene.pack(anchor="w", pady=(5, 10))
        self.led_scene.bind("<<ComboboxSelected>>", self.change_lighting_scene)
        self.led_status = tk.Label(body, text="PlayStation DualShock 4 / DualSense ışık çubuğu desteklenir. Xbox ışığı renk denetimi sunmaz.",
                                   bg="#10141d", fg="#8993a7", justify="left", anchor="w", wraplength=850)
        self.led_status.pack(fill="x", pady=(2, 8))
        self.apply_lighting()

    def choose_led_color(self):
        selected = colorchooser.askcolor(color=self.settings.get("led_color", "#758CFF"), parent=self, title="LED rengi seç")
        if not selected or not selected[1]:
            return
        self.settings["led_color"] = selected[1].upper()
        self.led_color_button.configure(bg=selected[1])
        self.save_settings()
        self.apply_lighting()

    def change_lighting_scene(self, _event=None):
        self.settings["lighting_scene"] = self.led_scene.get()
        self.save_settings()
        self.lighting_phase = 0.0
        self.apply_lighting()

    def apply_lighting(self, color=None):
        scene = self.settings.get("lighting_scene", "Sabit")
        base = color or self.settings.get("led_color", "#758CFF")
        try:
            red = int(base[1:3], 16); green = int(base[3:5], 16); blue = int(base[5:7], 16)
        except (TypeError, ValueError, IndexError):
            red, green, blue = 117, 140, 255
        if scene == "Renk döngüsü":
            red, green, blue = (int(component * 255) for component in colorsys.hsv_to_rgb(self.lighting_phase % 1.0, 1, 1))
        elif scene == "Nefes":
            factor = 0.12 + 0.88 * (0.5 + 0.5 * math.sin(self.lighting_phase * 2 * math.pi))
            red, green, blue = (int(channel * factor) for channel in (red, green, blue))
        if scene == "Kapalı":
            red = green = blue = 0
        groups = sony_lightbar_groups()
        applied = 0
        errors = []
        for channels in groups.values():
            try:
                multicolor = next((path for path in channels.values() if (path / "multi_intensity").is_file()), None)
                if multicolor:
                    (multicolor / "multi_intensity").write_text(f"{red} {green} {blue}\n", encoding="ascii")
                    brightness = multicolor / "brightness"
                    if brightness.exists():
                        maximum = (multicolor / "max_brightness").read_text(encoding="ascii").strip()
                        brightness.write_text(("0" if scene == "Kapalı" else maximum) + "\n", encoding="ascii")
                else:
                    for channel, value in (("red", red), ("green", green), ("blue", blue)):
                        led = channels.get(channel)
                        if led:
                            (led / "brightness").write_text(f"{value}\n", encoding="ascii")
                    global_led = channels.get("global")
                    if global_led:
                        (global_led / "brightness").write_text("0\n" if scene == "Kapalı" else "1\n", encoding="ascii")
                applied += 1
            except OSError as exc:
                errors.append(str(exc))
        if hasattr(self, "led_status") and self.led_status.winfo_exists():
            if applied:
                self.led_status.configure(text=f"LED rengi {applied} bağlı PlayStation koluna uygulandı.", fg="#70dca5")
            elif errors:
                self.led_status.configure(text="Işık izni yok. İlk kurulum izinlerini açıp oturumu yeniden başlat; ardından kolu çıkarıp tekrar bağla.", fg="#ecc070")
            else:
                self.led_status.configure(text="PlayStation DualShock 4 / DualSense ışık çubuğu bulunamadı. Xbox kollarında renk değişimi desteklenmez.", fg="#8993a7")
        if scene in ("Nefes", "Renk döngüsü") and self.current_page == "Işıklandırma":
            self.lighting_phase = (self.lighting_phase + 0.035) % 1.0
            if self.lighting_tick_id:
                try: self.after_cancel(self.lighting_tick_id)
                except tk.TclError: pass
            self.lighting_tick_id = self.after(120, self.apply_lighting)

    def build_vibration_page(self):
        _frame, body = self.card(self.page_body, "TİTREŞİM VE SES")
        self.add_setting_slider(body, "Çubuk hassasiyeti", "sensitivity", 100, disabled=True)
        self.add_setting_slider(body, "Ölü bölge", "dead_zone", 30, disabled=True)
        self.add_setting_slider(body, "Titreşim gücü", "rumble", 100, disabled=True)
        self.unsupported_note(body, "Bu ayarlar profil şemasında görünür; Linux sanal kontrolcüsü fiziksel titreşim motoruna veya ses çıkışına erişmez.")

    def unsupported_note(self, parent, message):
        box = tk.Frame(parent, bg="#201d17", highlightbackground="#655132", highlightthickness=1, padx=12, pady=10)
        box.pack(fill="x", pady=(10, 0))
        tk.Label(box, text=message, bg="#201d17", fg="#ecc070", justify="left", anchor="w", wraplength=850).pack(fill="x")

    def refresh(self):
        if not hasattr(self, "table") or not self.table.winfo_exists(): return
        self.table.delete(*self.table.get_children())
        self.visible_mappings = self.current_route_rows()
        for index, row in enumerate(self.visible_mappings):
            self.table.insert("", "end", iid=str(index), values=(row["input"], row["output"]))

    def new_profile(self):
        name = tk.simpledialog.askstring("Yeni profil", "Profil adı:", parent=self)
        if name and name.strip() and name.strip() not in self.profiles:
            name = name.strip()
            self.profiles[name] = default_profile_mappings(); self.profile_settings[name] = self.default_settings()
            self.profile_settings[name]["configured_routes"] = [route_key(source, target) for source in DEVICE_TYPES for target in OUTPUT_TYPES]
            self.active.set(name)
            self.settings = self.profile_settings[name]
            self.save(); self.save_settings(); self.refresh_active_mappings(); self.show_page(self.current_page)

    def delete_profile(self):
        name = self.active.get()
        if len(self.profiles) < 2:
            messagebox.showinfo(APP, "En az bir profil kalmalı."); return
        if messagebox.askyesno(APP, f"'{name}' profili silinsin mi?"):
            del self.profiles[name]; self.profile_settings.pop(name, None); self.active.set(next(iter(self.profiles)))
            self.settings = self.profile_settings.setdefault(self.active.get(), self.default_settings())
            self.save(); self.save_settings(); self.refresh_active_mappings(); self.show_page(self.current_page)

    def edit_selected_binding(self):
        selected = self.table.selection() if hasattr(self, "table") and self.table.winfo_exists() else ()
        self.edit_binding(int(selected[0]) if selected else -1)

    def edit_binding(self, index=-1):
        rows = self.profiles[self.active.get()]
        visible = self.current_route_rows(); input_type = self.settings["mapping_input_type"]; output_type = self.settings["mapping_output_type"]
        old = visible[index] if 0 <= index < len(visible) else None
        old = old or {"input_type": input_type, "input": "W" if input_type in ("Klavye", "Klavye + Fare") else control_name(input_type, "A"),
                      "output_type": output_type, "output": "Space" if output_type == "Klavye" else control_name(output_type, "A")}
        dlg = tk.Toplevel(self); dlg.title("Giriş / çıkış eşlemesi"); dlg.transient(self); dlg.grab_set(); dlg.resizable(False, False); dlg.configure(bg="#121a29")
        source = tk.StringVar(value=old["input"]); output = tk.StringVar(value=old["output"])
        def field(label, variable, values, y):
            tk.Label(dlg, text=label, bg="#121a29", fg="#b9c8e7", font=("Sans", 9, "bold")).place(x=20, y=y)
            box = ttk.Combobox(dlg, textvariable=variable, values=values, width=42)
            box.place(x=20, y=y + 22); return box
        source_choices = KEY_CHOICES if input_type == "Klavye" else KEY_CHOICES + MOUSE_CHOICES if input_type == "Klavye + Fare" else [control_name(input_type, control) for control in CONTROLLER_CONTROLS]
        output_choices = KEY_CHOICES if output_type == "Klavye" else [control_name(output_type, control) for control in CONTROLLER_CONTROLS] + ["Devre dışı"]
        source_box = field(f"GİRİŞ / {input_type.upper()} TUŞU", source, source_choices, 28)
        out_box = field(f"ÇIKIŞ / {output_type.upper()} TUŞU", output, output_choices, 116)
        source_box.configure(state="normal" if input_type in ("Klavye", "Klavye + Fare") else "readonly"); out_box.configure(state="readonly")
        if source.get() not in source_choices: source.set(source_choices[0])
        if output.get() not in output_choices: output.set(output_choices[0])
        def capture_key(event):
            if input_type not in ("Klavye", "Klavye + Fare"): return
            key = tk_key_name(event.keysym)
            if key: source.set(key.removeprefix("KEY_")); return "break"
        source_box.bind("<KeyPress>", capture_key)
        def save_binding():
            input_name = source.get().strip()
            output_name = output.get().strip()
            if not input_name or not output_name: messagebox.showerror(APP, "Giriş ve çıkış seçmelisin.", parent=dlg); return
            if input_name not in source_choices or output_name not in output_choices: messagebox.showerror(APP, "Giriş ve çıkış seçili cihaz türüne uygun olmalı.", parent=dlg); return
            row = {"input_type": input_type, "input": input_name, "output_type": output_type, "output": output_name}
            if old in rows: rows[rows.index(old)] = row
            else: rows.append(row)
            route = route_key(input_type, output_type); routes = self.settings.setdefault("configured_routes", [])
            if route not in routes: routes.append(route)
            self.save(); self.refresh(); self.refresh_active_mappings(); dlg.destroy()
        ttk.Button(dlg, text="Kaydet", command=save_binding).place(x=20, y=210)
        dlg.geometry("400x260")

    def remove_binding(self):
        selected = self.table.selection() if hasattr(self, "table") and self.table.winfo_exists() else ()
        if selected:
            self.profiles[self.active.get()].remove(self.visible_mappings[int(selected[0])]); self.save(); self.refresh(); self.refresh_active_mappings()

    def reset_mappings(self):
        if messagebox.askyesno(APP, "Bu eşlemenin özelleştirmeleri standart tuşlarla değiştirilsin mi?"):
            input_type = self.settings["mapping_input_type"]; output_type = self.settings["mapping_output_type"]
            rows = self.profiles[self.active.get()]; rows[:] = [row for row in rows if route_key(row["input_type"], row["output_type"]) != route_key(input_type, output_type)]
            rows.extend(default_mappings(input_type, output_type)); self.save(); self.refresh(); self.refresh_active_mappings()

    def select_profile(self, _event=None):
        if self.running: self.toggle_pad()
        name = self.active.get()
        self.settings = self.profile_settings.setdefault(name, self.default_settings())
        self.refresh_active_mappings(); self.show_page(self.current_page)

    def refresh_active_mappings(self):
        self.ensure_current_route()
        self.active_mappings = list(self.current_route_rows())
        self.sync_outputs()

    def toggle_pad(self):
        if self.running:
            self.stop_event.set()
            with self.pulse_lock: self.pulse_expirations.clear()
            for dev in self.devices:
                try: dev.ungrab()
                except OSError: pass
                try: dev.close()
                except OSError: pass
            self.devices.clear()
            if self.pad:
                self.pressed_sources.clear(); self.pad.sync_controller_actions(set()); self.pad.sync_keyboard_outputs(set())
                self.pad.close(); self.pad = None
            self.running = False
            if hasattr(self, "toggle") and self.toggle.winfo_exists(): self.toggle.configure(text="Eşlemeyi başlat")
            self.status.set("Sanal kol kapalı")
            if hasattr(self, "map_status") and self.map_status.winfo_exists(): self.map_status.configure(text="Sanal kol kapalı", fg="#ecc070")
            return
        if UInput is None:
            messagebox.showerror(APP, "python-evdev bulunamadı. requirements.txt içindeki bağımlılığı kur."); return
        try:
            if not Path("/dev/uinput").exists() or not os.access("/dev/uinput", os.W_OK):
                raise RuntimeError("/dev/uinput yok veya yazma izni kapalı. İzinleri düzeltmek için AppImage'i --setup-uinput seçeneğiyle çalıştır, ardından oturumu kapatıp yeniden aç.")
            input_type = self.settings["mapping_input_type"]; output_type = self.settings["mapping_output_type"]
            if not Path("/dev/input").is_dir() or not os.access("/dev/input", os.R_OK | os.X_OK):
                raise RuntimeError("/dev/input erişilemiyor. AppImage'i --setup-uinput seçeneğiyle çalıştırıp oturumu kapatıp yeniden aç.")
            self.pad = Pad(output_type); self.stop_event.clear(); found = 0
            self.refresh_active_mappings(); self.pressed_sources.clear()
            for path in list_devices():
                try: dev = InputDevice(path)
                except OSError: continue
                if dev.name.startswith("Pulse Controller Studio Virtual"):
                    dev.close(); continue
                capabilities = dev.capabilities(absinfo=False)
                keys = capabilities.get(ecodes.EV_KEY, [])
                is_keyboard = all(getattr(ecodes, name, -1) in keys for name in ("KEY_A", "KEY_SPACE"))
                relative = capabilities.get(ecodes.EV_REL, [])
                is_mouse = (ecodes.REL_X in relative or ecodes.REL_Y in relative) and any(code in MOUSE_BUTTONS for code in keys)
                axes = capabilities.get(ecodes.EV_ABS, [])
                is_controller = any(code in CONTROLLER_BUTTONS for code in keys) or (ecodes.ABS_X in axes and ecodes.ABS_Y in axes)
                device_type = controller_device_type(dev) if is_controller else ""
                if input_type == "Klavye" and not is_keyboard:
                    dev.close(); continue
                if input_type == "Klavye + Fare" and not (is_keyboard or is_mouse):
                    dev.close(); continue
                if input_type in ("PlayStation", "Xbox") and (not is_controller or device_type != input_type):
                    dev.close(); continue
                grabbed = not is_mouse and not (is_controller and output_type == "Klavye")
                if grabbed: dev.grab()
                self.devices.append(dev); found += 1
                threading.Thread(target=self.read_device, args=(dev, is_keyboard, is_controller, device_type, is_mouse, input_type, grabbed), daemon=True).start()
            if not found: raise RuntimeError(f"Seçili giriş türünde ({input_type}) aygıt bulunamadı veya aygıt okuma izni yok.")
            self.running = True
            threading.Thread(target=self.pulse_loop, daemon=True).start()
            if hasattr(self, "toggle") and self.toggle.winfo_exists(): self.toggle.configure(text="Eşlemeyi durdur")
            status = f"Eşlemeler etkin · {found} fiziksel giriş aygıtı yakalandı · eşlenmemiş girdiler aktarılır"
            self.status.set(status)
            if hasattr(self, "map_status") and self.map_status.winfo_exists(): self.map_status.configure(text=status, fg="#70dca5")
        except Exception as exc:
            self.stop_event.set()
            for dev in self.devices:
                try: dev.ungrab()
                except OSError: pass
                try: dev.close()
                except OSError: pass
            self.devices.clear()
            if self.pad:
                try: self.pad.close()
                except OSError: pass
                self.pad = None
            messagebox.showerror(APP, f"Eşlemeler başlatılamadı. Linux sanal aygıtı için /dev/uinput, fiziksel tuş/kol için /dev/input izni gerekir. İzin yardımcısı grafiksel yönetici onayı açar; onaydan sonra oturumu kapatıp yeniden aç.\n\n{exc}")

    def source_is_mapped(self, input_type, source):
        return any(row["input_type"] == input_type and row["input"] == source for row in self.active_mappings)

    def set_source(self, input_type, source, down, device_id=""):
        token = (input_type, source, device_id)
        with self.source_lock:
            was_down = token in self.pressed_sources
            if down: self.pressed_sources.add(token)
            else: self.pressed_sources.discard(token)
        if down and not was_down and self.source_is_mapped(input_type, source):
            self.mapping_activity.put((input_type, source))
        self.sync_outputs()

    def sync_outputs(self):
        if self.pad is None: return
        with self.source_lock: pressed = set(self.pressed_sources)
        controllers, keys = set(), set()
        for row in self.active_mappings:
            if not any(token[0] == row["input_type"] and token[1] == row["input"] for token in pressed): continue
            if row["output_type"] in ("PlayStation", "Xbox") and row["output"] != "Devre dışı": controllers.add(canonical_control(row["output_type"], row["output"]))
            elif row["output_type"] == "Klavye": keys.add(row["output"])
        self.pad.sync_controller_actions(controllers)
        self.pad.sync_keyboard_outputs(keys)

    def controller_state(self, axes, buttons):
        controls = set(buttons)
        def axis(name): return axes.get(getattr(ecodes, name), 0)
        if axis("ABS_X") < -12000: controls.add("Sol çubuk sol")
        if axis("ABS_X") > 12000: controls.add("Sol çubuk sağ")
        if axis("ABS_Y") < -12000: controls.add("Sol çubuk yukarı")
        if axis("ABS_Y") > 12000: controls.add("Sol çubuk aşağı")
        if axis("ABS_RX") < -12000: controls.add("Sağ çubuk sol")
        if axis("ABS_RX") > 12000: controls.add("Sağ çubuk sağ")
        if axis("ABS_RY") < -12000: controls.add("Sağ çubuk yukarı")
        if axis("ABS_RY") > 12000: controls.add("Sağ çubuk aşağı")
        if axis("ABS_Z") > 128: controls.add("LT")
        if axis("ABS_RZ") > 128: controls.add("RT")
        if axis("ABS_HAT0X") < 0: controls.add("D-pad sol")
        if axis("ABS_HAT0X") > 0: controls.add("D-pad sağ")
        if axis("ABS_HAT0Y") < 0: controls.add("D-pad yukarı")
        if axis("ABS_HAT0Y") > 0: controls.add("D-pad aşağı")
        return controls

    def axis_controls(self, code):
        mapping = {
            ecodes.ABS_X: ("Sol çubuk sol", "Sol çubuk sağ"), ecodes.ABS_Y: ("Sol çubuk yukarı", "Sol çubuk aşağı"),
            ecodes.ABS_RX: ("Sağ çubuk sol", "Sağ çubuk sağ"), ecodes.ABS_RY: ("Sağ çubuk yukarı", "Sağ çubuk aşağı"),
            ecodes.ABS_Z: ("LT",), ecodes.ABS_RZ: ("RT",), ecodes.ABS_HAT0X: ("D-pad sol", "D-pad sağ"),
            ecodes.ABS_HAT0Y: ("D-pad yukarı", "D-pad aşağı")}
        return mapping.get(code, ())

    def pulse_source(self, input_type, source, device_id, duration):
        token = (input_type, source, device_id)
        opposite = {"Fare hareketi sol": "Fare hareketi sağ", "Fare hareketi sağ": "Fare hareketi sol",
                    "Fare hareketi yukarı": "Fare hareketi aşağı", "Fare hareketi aşağı": "Fare hareketi yukarı",
                    "Fare tekerlek yukarı": "Fare tekerlek aşağı", "Fare tekerlek aşağı": "Fare tekerlek yukarı"}.get(source)
        if opposite:
            with self.pulse_lock: self.pulse_expirations.pop((input_type, opposite, device_id), None)
            self.set_source(input_type, opposite, False, device_id)
        self.set_source(input_type, source, True, device_id)
        with self.pulse_lock: self.pulse_expirations[token] = time.monotonic() + duration

    def pulse_loop(self):
        while not self.stop_event.wait(0.008):
            now = time.monotonic()
            with self.pulse_lock:
                expired = [token for token, deadline in self.pulse_expirations.items() if deadline <= now]
                for token in expired: self.pulse_expirations.pop(token, None)
            for input_type, source, device_id in expired: self.set_source(input_type, source, False, device_id)

    def read_device(self, dev, is_keyboard, is_controller, device_type="Xbox", is_mouse=False,
                    mapping_input_type="Klavye", grabbed_device=True):
        axes, buttons, controls, keyboard_down, mouse_down = {}, set(), set(), set(), set()
        keyboard_type = mapping_input_type if mapping_input_type == "Klavye + Fare" else "Klavye"
        try:
            for event in dev.read_loop():
                if self.stop_event.is_set(): break
                if event.type == ecodes.EV_KEY and is_keyboard and event.code < ecodes.BTN_MISC:
                    source = code_name(event.code)
                    if self.source_is_mapped(keyboard_type, source):
                        if event.value != 2:
                            self.set_source(keyboard_type, source, event.value == 1, dev.path)
                            if event.value == 1: keyboard_down.add(source)
                            else: keyboard_down.discard(source)
                    elif grabbed_device: self.pad.forward_keyboard_event(event)
                if is_mouse and mapping_input_type == "Klavye + Fare":
                    if event.type == ecodes.EV_KEY and event.code in MOUSE_BUTTONS:
                        source = MOUSE_BUTTONS[event.code]
                        if self.source_is_mapped(mapping_input_type, source) and event.value != 2:
                            self.set_source(mapping_input_type, source, event.value == 1, dev.path)
                            if event.value == 1: mouse_down.add(source)
                            else: mouse_down.discard(source)
                    elif event.type == ecodes.EV_REL:
                        source = None
                        if event.code == ecodes.REL_X: source = "Fare hareketi sağ" if event.value > 0 else "Fare hareketi sol"
                        elif event.code == ecodes.REL_Y: source = "Fare hareketi aşağı" if event.value > 0 else "Fare hareketi yukarı"
                        elif event.code == ecodes.REL_WHEEL: source = "Fare tekerlek yukarı" if event.value > 0 else "Fare tekerlek aşağı"
                        if source and event.value and self.source_is_mapped(mapping_input_type, source):
                            duration = min(0.12, 0.025 + abs(event.value) * (0.002 if event.code in (ecodes.REL_X, ecodes.REL_Y) else 0.01))
                            self.pulse_source(mapping_input_type, source, dev.path, duration)
                if not is_controller: continue
                old_controls = set(controls)
                if event.type == ecodes.EV_KEY and event.code in CONTROLLER_BUTTONS:
                    if event.value == 1: buttons.add(CONTROLLER_BUTTONS[event.code])
                    elif event.value == 0: buttons.discard(CONTROLLER_BUTTONS[event.code])
                elif event.type == ecodes.EV_ABS:
                    axes[event.code] = event.value
                controls = self.controller_state(axes, buttons)
                changed = old_controls ^ controls
                for control in changed: self.set_source(device_type, control_name(device_type, control), control in controls, dev.path)
                if event.type in (ecodes.EV_KEY, ecodes.EV_ABS):
                    related = {CONTROLLER_BUTTONS[event.code]} if event.type == ecodes.EV_KEY and event.code in CONTROLLER_BUTTONS else set(self.axis_controls(event.code)) if event.type == ecodes.EV_ABS else set()
                    active_related = related if event.type == ecodes.EV_KEY else changed | (controls & related)
                    mapped_sources = {control_name(device_type, item) for item in active_related}
                    if grabbed_device and not any(self.source_is_mapped(device_type, item) for item in mapped_sources): self.pad.forward_controller_event(event)
        except (OSError, AttributeError) as exc:
            if not self.stop_event.is_set(): self.errors.put(str(exc))
        finally:
            if not self.stop_event.is_set() and self.pad is not None:
                for source in keyboard_down: self.set_source(keyboard_type, source, False, dev.path)
                for source in mouse_down: self.set_source("Klavye + Fare", source, False, dev.path)
                for control in controls: self.set_source(device_type, control_name(device_type, control), False, dev.path)

    def check_errors(self):
        try:
            error = self.errors.get_nowait()
            self.status.set("Giriş aygıtı bağlantısı kesildi: " + error)
        except queue.Empty:
            pass
        latest = None
        try:
            while True: latest = self.mapping_activity.get_nowait()
        except queue.Empty:
            pass
        if latest:
            input_type, source = latest
            route = next((row for row in self.active_mappings if row["input_type"] == input_type and row["input"] == source), None)
            if route:
                status = f"Girdi alındı: {input_type} / {source} → {route['output_type']} / {route['output']}"
                self.status.set(status)
                if hasattr(self, "map_status") and self.map_status.winfo_exists():
                    self.map_status.configure(text=status, fg="#70dca5")
        self.after(250, self.check_errors)

    def close(self):
        if self.running: self.toggle_pad()
        self.save(); self.save_settings(); self.destroy()


if __name__ == "__main__":
    import tkinter.simpledialog
    if UInput is None:
        root = tk.Tk(); root.withdraw()
        messagebox.showerror(APP, "Uygulama paketi evdev bileşenini içermiyor. AppImage dosyasını yeniden indir.")
        raise SystemExit(1)
    App().mainloop()
