"""Package only the release Player from a clean Production export. Never include a profile."""
from hashlib import sha256
import json
from pathlib import Path
import re
import sys
from zipfile import ZIP_DEFLATED, ZipFile

VALIDATION = Path(__file__).resolve().parents[1] / "Validation"
SCENE = "Assets/Surlhwa/Scenes/Bar_Q1_Final.unity"
EXE = "Surlhwa.exe"


def files(root):
    include = {"D3D12", "MonoBleedingEdge", "Surlhwa_Data", EXE, "UnityCrashHandler64.exe",
               "UnityPlayer.dll", "Noto-OFL.txt"}
    for item in root.iterdir():
        if item.is_dir() and item.name.endswith("_DoNotShip"):
            continue
        if item.name not in include or item.is_symlink() or item.is_junction():
            raise ValueError(f"Unexpected build entry {item}")
        include.remove(item.name)
        for p in sorted(item.rglob("*")) if item.is_dir() else [item]:
            if p.is_symlink() or p.is_junction() or not p.resolve().is_relative_to(root.resolve()):
                raise ValueError(p)
            if p.is_file():
                if p.suffix.lower() in {".pdb", ".log"} or "prototype" in p.name.lower():
                    raise ValueError(f"Private build file {p}")
                yield p
    if include:
        raise ValueError(f"Incomplete Windows build {include}")


def package(export, name, target=VALIDATION):
    if not re.fullmatch(r"DirectQ1-[A-Za-z0-9-]+", name):
        raise ValueError("Use the DirectQ1 build name")
    root = export / "Validation/Builds" / name
    build = json.loads((export / f"Validation/Manifests/{name}.json").read_text(encoding="utf-8-sig"))
    if (build["result"] != "Succeeded" or build["errors"] or build["scene"] != SCENE
            or Path(build["output"]).resolve() != (root / EXE).resolve()):
        raise ValueError("Wrong or unsuccessful build")
    data = root / "Surlhwa_Data"
    boot = (data / "boot.config").read_text()
    if ("player-connection-" in boot or (data / "app.info").read_text().splitlines()[-1] != "Surlhwa Direct Q1"
            or not (data / "level0").is_file() or not (data / "Managed/Surlhwa.Presentation.dll").is_file()):
        raise ValueError("Expected the portable release Player")
    guid = re.search(r"^build-guid=([a-f0-9]{32})$", boot, re.M)[1]
    entries = {p.relative_to(root).as_posix(): p for p in files(root)}
    commands = {f"Play-{h}.cmd": (
        f'@echo off\r\nstart "" /D "%~dp0" "%~dp0Surlhwa.exe" -screen-fullscreen 0 '
        f'-screen-width {h*16//9} -screen-height {h}\r\n').encode("ascii") for h in (720, 1080)}
    entries.update(commands)
    archive = target / f"Builds/SURLHWA-{name}-Windows.zip"
    archive.parent.mkdir(exist_ok=True, parents=True)
    hashes = {}
    with ZipFile(archive, "x", compression=ZIP_DEFLATED) as z:
        for key, source in sorted(entries.items()):
            content = source if isinstance(source, bytes) else source.read_bytes()
            z.writestr(f"{name}/{key}", content)
            hashes[key] = sha256(content).hexdigest()
    with ZipFile(archive) as z:
        if len(z.infolist()) != len(hashes) or any(
                sha256(z.read(f"{name}/{k}")).hexdigest() != digest for k, digest in hashes.items()):
            raise ValueError("Archive differs from the built Player")
    return dict(scene=SCENE, unity=build["unity"], guid=guid, package=archive.name,
                sha256=sha256(archive.read_bytes()).hexdigest(), bytes=archive.stat().st_size, files=hashes)


if __name__ == "__main__":
    print(json.dumps(package(Path(sys.argv[1]), sys.argv[2]), indent=2))
