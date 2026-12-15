import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

from package_direct_q1 import package, EXE, SCENE


class DirectPackageTests(unittest.TestCase):
    def test_release_only_no_profiles_or_overwrites(self):
        with TemporaryDirectory() as tmp:
            root = Path(tmp)
            name = 'DirectQ1-test'
            player = root / "Validation/Builds" / name
            data = player / "Surlhwa_Data"
            manifest = root / f"Validation/Manifests/{name}.json"
            manifest.parent.mkdir(parents=True)
            manifest.write_text(json.dumps(dict(result="Succeeded", errors=0, unity="test", scene=SCENE, output=str(player / EXE))))
            for path in [EXE, "UnityPlayer.dll", "UnityCrashHandler64.exe", "Noto-OFL.txt",
                         "MonoBleedingEdge/core", "D3D12/core", "Surlhwa_Data/level0",
                         "Surlhwa_Data/Managed/Surlhwa.Presentation.dll", "debug_DoNotShip/secret"]:
                (player / path).parent.mkdir(parents=True, exist_ok=True)
                (player / path).write_bytes(b"sample")
            (data / "app.info").write_text("Surlhwa Direct Q1")
            config = data / "boot.config"
            config.write_text("player-connection-mode=Listen")
            with self.assertRaises(ValueError):
                package(root, name, root)
            config.write_text("build-guid=" + "a"*32)
            result = package(root, name, root)
            with ZipFile(root / "Builds" / result["package"]) as z:
                self.assertIn(name + "/Surlhwa.exe", z.namelist())
                self.assertNotIn("secret", str(z.namelist()))
                self.assertNotIn(b"campaign", z.read(name + "/Play-720.cmd"))
            with self.assertRaises(FileExistsError):
                package(root, name, root)
            (player / "Profile").mkdir()
            with self.assertRaises(ValueError):
                package(root, name, root)
