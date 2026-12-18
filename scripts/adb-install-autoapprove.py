"""Install an APK over ADB and auto-approve the Huawei/EMUI "install via ADB" prompts.

EMUI shows two screens for every `adb install`, and uiautomator cannot read them:
  1. "Peringatan / Warning" dialog  -> tap CONTINUE (right button of the dialog)
  2. Security-scan result screen    -> tap INSTALL (bottom full-width button)
This script detects each screen by sampling pixels of a raw screencap, and taps
the button positions scaled to the device resolution (measured on 1920x1200).
On devices with no such prompt, the install simply completes on its own.

Usage: python scripts/adb-install-autoapprove.py <apk> [adb_path]
"""
import subprocess
import sys
import threading
import time

apk = sys.argv[1]
adb = sys.argv[2] if len(sys.argv) > 2 else "adb"


def sh(*args, binary=False):
    out = subprocess.run([adb, *args], capture_output=True)
    return out.stdout if binary else out.stdout.decode("utf-8", "ignore")


def screen():
    raw = sh("exec-out", "screencap", binary=True)
    if len(raw) < 16:
        return None
    w = int.from_bytes(raw[0:4], "little")
    h = int.from_bytes(raw[4:8], "little")
    header = len(raw) - w * h * 4
    return w, h, raw, header


def px(s, x, y):
    w, h, raw, header = s
    x, y = int(x * w / 1920), int(y * h / 1200)
    i = header + (y * w + x) * 4
    return raw[i], raw[i + 1], raw[i + 2]


def tap(s, x, y):
    w, h, _, _ = s
    sh("shell", "input", "tap", str(int(x * w / 1920)), str(int(y * h / 1200)))


def is_blueish(c):
    r, g, b = c
    return b > 180 and b > r + 60 and b > g + 30


def area_blue(s, x, y):
    return any(is_blueish(px(s, x + dx, y + dy)) for dx in range(-60, 61, 4) for dy in range(-14, 15, 2))


result = {}


def run_install():
    p = subprocess.run([adb, "install", "-r", "-g", apk], capture_output=True, text=True)
    result["out"] = (p.stdout + p.stderr).strip()
    result["code"] = p.returncode


sh("shell", "input", "keyevent", "KEYCODE_WAKEUP")
t = threading.Thread(target=run_install, daemon=True)
t.start()

deadline = time.time() + 300
tapped_continue = tapped_install = False
while t.is_alive() and time.time() < deadline:
    time.sleep(2)
    s = screen()
    if s is None:
        continue
    # Screen 1: centered warning dialog, blue CONTINUE label right of the divider.
    if not tapped_continue and area_blue(s, 1117, 740) and area_blue(s, 800, 740):
        print("auto-approve: CONTINUE")
        tap(s, 1117, 740)
        tapped_continue = True
        continue
    # Screen 2: blue shield icon of the security notice, INSTALL button at the bottom.
    if not tapped_install and area_blue(s, 390, 395):
        print("auto-approve: INSTALL")
        tap(s, 960, 1124)
        tapped_install = True

t.join(timeout=max(0, deadline - time.time()))
print(result.get("out", "install timed out"))
sys.exit(result.get("code", 1))
