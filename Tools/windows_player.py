"""Exercise the shipped Windows player, without the Unity editor or a QA build."""

import ctypes as ct
from ctypes import wintypes as wt
import hashlib
import os
from pathlib import Path
import re
import shutil
import subprocess
import time
import urllib.request
from zipfile import ZipFile

from PIL import ImageGrab

# Pin both values. Never execute an unverified archive from a mutable latest URL.
VERSION = "3.1.1"
SHA256 = "86021a65e0f74fc0feaf8a7248110cd021d85bf27ff2699d64a434fbe2e96583"
USER = ct.WinDLL("user32", use_last_error=True)
USER.GetForegroundWindow.restype = wt.HWND
USER.GetWindowThreadProcessId.argtypes = [wt.HWND, ct.POINTER(wt.DWORD)]
USER.GetClientRect.argtypes = [wt.HWND, ct.POINTER(wt.RECT)]
USER.ClientToScreen.argtypes = [wt.HWND, ct.POINTER(wt.POINT)]


def fetch(folder):
    name = f"CampusRush_v{VERSION}_Windows_x64.zip"
    url = f"https://github.com/Zou-Zhongyuan/Campus-Rush/releases/download/v{VERSION}/{name}"
    archive = folder / name
    with urllib.request.urlopen(url, timeout=60) as src, archive.open("wb") as dest:
        shutil.copyfileobj(src, dest)
    with archive.open("rb") as f:
        digest = hashlib.file_digest(f, "sha256").hexdigest()
    if digest != SHA256:
        raise RuntimeError(f"Unexpected archive digest {digest}")
    print(name, digest)
    with ZipFile(archive) as z:
        z.extractall(folder)
    return folder / "Windows" / "CampusRush.exe"


def client(player):
    if player.poll() is not None:
        raise RuntimeError(f"Player exited early with code {player.returncode}")
    hwnd = USER.GetForegroundWindow()
    pid = wt.DWORD()
    USER.GetWindowThreadProcessId(hwnd, ct.byref(pid))
    if pid.value != player.pid:
        return None
    rect, point = wt.RECT(), wt.POINT()
    if USER.GetClientRect(hwnd, ct.byref(rect)) and USER.ClientToScreen(hwnd, ct.byref(point)):
        if rect.right > 400 and rect.bottom > 300:
            return point.x, point.y, rect.right, rect.bottom
    return None


def click(player, x, y):
    left, top, width, height = client(player)
    USER.SetCursorPos(left + round(x * width / 1280), top + round(y * height / 800))
    time.sleep(0.4)
    if not client(player):
        raise RuntimeError("Game lost focus")
    USER.mouse_event(2, 0, 0, 0, 0)
    time.sleep(0.25)
    USER.mouse_event(4, 0, 0, 0, 0)


def key(player, vk):
    if not client(player):
        raise RuntimeError("Game lost focus")
    scan = USER.MapVirtualKeyW(vk, 0)
    USER.keybd_event(vk, scan, 0, 0)
    time.sleep(0.25)
    USER.keybd_event(vk, scan, 2, 0)


def frame(player, evidence, label, box, expected):
    # Each screen has a distinctive button. Sample its background away from text.
    limit = time.monotonic() + 30
    last = None
    while time.monotonic() < limit:
        time.sleep(0.6)
        region = client(player)
        if not region:
            continue
        x, y, w, h = region
        last = ImageGrab.grab(bbox=(x, y, x + w, y + h))
        sample = last.resize((1280, 800)).crop(box).resize((1, 1)).getpixel((0, 0))
        if all(abs(c - e) <= 45 for c, e in zip(sample, expected)):
            last.save(evidence / f"{label}.png")
            print(f"PASS {label} ({w}x{h}, button RGB {sample})")
            return
    if last is not None:
        last.save(evidence / f"unexpected-{label}.png")
    raise RuntimeError(f"Did not reach {label}")


def exercise(player, evidence):
    gold, slate = (255, 184, 48), (43, 72, 67)
    title = (130, 385, 165, 415)
    frame(player, evidence, "01-title", title, gold)
    click(player, 284, 400)
    frame(player, evidence, "02-campaign", (180, 490, 210, 505), gold)
    click(player, 308, 499)
    frame(player, evidence, "03-briefing", (590, 524, 620, 545), gold)
    key(player, 0x20)  # Space
    frame(player, evidence, "04-shift", (828, 49, 841, 72), slate)
    key(player, 0xBF)  # Slash
    frame(player, evidence, "04a-guide", (260, 635, 290, 655), gold)
    key(player, 0xBF)
    frame(player, evidence, "04b-resume", (828, 49, 841, 72), slate)
    # The first shift waits for dispatch. An on-time D5 delivery fills
    # the first fifth of the Fever meter. This also exercises the game clock.
    meter = (644, 72, 656, 79)
    frame(player, evidence, "04c-empty-meter", meter, (39, 65, 58))
    key(player, ord("3"))
    time.sleep(0.4)
    key(player, 0x20)
    frame(player, evidence, "04d-delivered", meter, gold)
    key(player, 0x1B)  # Escape
    frame(player, evidence, "05-pause", (478, 297, 515, 317), gold)
    click(player, 640, 562)
    frame(player, evidence, "06-return", title, gold)
    click(player, 378, 679)  # Quit
    if player.wait(timeout=20) != 0:
        raise RuntimeError(f"Exit code {player.returncode}")
    print("PASS clean exit via Quit")


def main():
    if os.environ.get("HOST_TYPE") != "github-hosted":
        raise RuntimeError("Run only on a disposable GitHub-hosted Windows runner.")
    USER.SetProcessDPIAware()
    folder = Path(os.environ["RUNNER_TEMP"]) / "campus-player"
    evidence = folder / "evidence"
    evidence.mkdir(parents=True)
    exe = fetch(folder)
    log = evidence / "Player.log"
    args = [exe, "-force-d3d11", "-force-driver-type-warp", "-screen-fullscreen", "0",
            "-screen-width", "960", "-screen-height", "600", "-logFile", log]
    player = subprocess.Popen(args, cwd=exe.parent)
    print("Started", exe.name, "PID", player.pid)
    try:
        exercise(player, evidence)
    finally:
        if player.poll() is None:
            player.kill()
            player.wait(timeout=10)
        output = log.read_text(encoding="utf-8", errors="replace") if log.exists() else ""
        print(output[:4000])
    if "Campus UI font " not in output or "Input System module state changed to: Shutdown." not in output:
        raise RuntimeError("Missing UI initialization or clean Unity shutdown in Player.log.")
    for line in output.splitlines():
        # Hosted VMs may lack an audio endpoint. FMOD explicitly reports
        # whether its silent output backend took over successfully.
        if line.startswith("FMOD failed to initialize any audio devices, running on emulated software output with no sound."):
            print("::warning::No audio device. The runner used silent playback.")
            continue
        if re.search(r"Exception:|Crash!!!|Fatal error|Failed to initialize|shader is not supported", line, re.I):
            raise RuntimeError(f"Unity reported: {line}")


if __name__ == "__main__":
    main()
