"""Capture the opening of the installed RC with its own simulated-input observer."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import time

from PIL import Image


def capture(height):
    production = Path(__file__).resolve().parents[2]
    exe = production / "Validation/Builds/FinalProduction/SurlhwaFinal.exe"
    output = production / f"Validation/PixelCoreV0/Baseline/{height}"
    output.mkdir(parents=True, exist_ok=True)
    width = height * 16 // 9
    with tempfile.TemporaryDirectory(dir=production / "Temp", prefix="v0-opening-") as scratch:
        run = Path(scratch)
        args = [str(exe), "-force-d3d11", "-screen-fullscreen", "0", "-screen-width", str(width),
                "-screen-height", str(height), "-campaignEvidenceRoot", scratch, "-campaignSaveRoot",
                str(run / "save"), "-campaignHistoryRoot", str(run / "history"), "-campaignProof", "open",
                "-campaignFinalCandidate", "1", "-logFile", str(run / "player.log")]
        startup = subprocess.STARTUPINFO()
        startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        player = subprocess.Popen(args, startupinfo=startup)
        try:
            deadline = time.monotonic() + 180
            while not list(run.glob("*reaction-0.png")):
                if player.poll() is not None or time.monotonic() > deadline:
                    raise RuntimeError((run / "player.log").read_text(errors="replace")[-4000:])
                time.sleep(.25)
            keep = ("menu", "codex-initial", "act7-start", "p09-unknown-detail-0", "prepared-0-stir", "reaction-0")
            for name in keep:
                path, = run.glob("???-" + name + ".png")
                with Image.open(path) as im:
                    assert im.size == (width, height)
                    im.load()
                shutil.copyfile(path, output / (name + ".png"))
            identity = {name: hashlib.sha256(path.read_bytes()).hexdigest() for name, path in {
                "exe": exe, "presentation": exe.parent / "SurlhwaFinal_Data/Managed/Surlhwa.Presentation.dll"
            }.items()}
            (output / "run.json").write_text(json.dumps(dict(identity=identity, size=[width,height],
                captures=keep, tier="simulated InputSystem in installed Player; bounded stop after first reaction"), indent=2))
        finally:
            if player.poll() is None:
                player.terminate()
            player.wait(timeout=20)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("height", type=int, choices=(720, 1080))
    capture(parser.parse_args().height)
