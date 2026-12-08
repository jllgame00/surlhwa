"""Check review evidence, authored texture imports and the isolated scene's dependencies."""
import hashlib
import json
from pathlib import Path
import re

from PIL import Image, ImageChops


production = Path(__file__).resolve().parents[2]
assets = production / "Unity/Assets"
study = assets / "Surlhwa/VisualRenewalV0"
evidence = production / "Validation/PixelCoreV0"


def sampled_frame(path, dimensions):
    with Image.open(path) as source:
        assert source.size == dimensions, path
        rgb = source.convert("RGB")
        assert len(set(rgb.resize((96, 54)).getdata())) >= 40, f"Blank or degenerate frame: {path}"
        if "A" in source.getbands():
            assert source.getchannel("A").getextrema()[1] != 0, f"Invisible frame: {path}"
        return rgb


def check_player(width, height):
    folder = evidence / "Workbench" / str(height)
    shots = {name: sampled_frame(folder / (name + ".png"), (width, height))
             for name in ("dialogue", "codex", "recipe", "workbench-before", "workbench-after", "pour-after",
                          "settled-before", "settled-after")}
    assert len({hashlib.sha256(im.tobytes()).digest() for im in shots.values()}) == len(shots), "Identical UI states"
    assert ImageChops.difference(shots["workbench-before"], shots["workbench-after"]).getbbox()
    receipt = json.loads((folder / "checks.json").read_text(encoding="utf-8-sig"))
    assert receipt["ingredient"] == "rye_whiskey" and receipt["contactMl"] == 0 and receipt["acceptedMl"] > 0
    assert receipt["mouseOpenedBook"] and receipt["keyboardOpenedRecipe"] and receipt["releaseStable"]
    for name in ("menu", "act7-start", "prepared-0-stir", "reaction-0"):
        sampled_frame(evidence / f"Baseline/{height}/{name}.png", (width, height))
    return receipt


def check_assets():
    guids = {}
    for meta in assets.rglob("*.meta"):
        with meta.open(encoding="utf-8-sig", errors="replace") as stream:
            first = stream.read(256)
        guid = re.search(r"^guid: ([0-9a-f]{32})$", first, re.M)
        if guid:
            guids.setdefault(guid[1], []).append(meta)
    scene = study / "Interface/WorkbenchStudy.unity"
    dependencies = []
    for guid in sorted(set(re.findall(r"guid: ([0-9a-f]{32})", scene.read_text(encoding="utf-8-sig")))):
        if guid.startswith("0000000000000000"):
            continue  # Unity built-in RenderSettings and camera resources.
        assert len(guids.get(guid, [])) == 1, (scene, guid)
        path = guids[guid][0].with_suffix("")
        assert path.is_file(), path
        dependencies.append(str(path.relative_to(assets)).replace("\\", "/"))
    imports = {}
    for texture in sorted(study.rglob("*.png")):
        meta = texture.with_suffix(".png.meta").read_text(encoding="utf-8-sig")
        assert re.search(r"^\s*filterMode: 0$", meta, re.M), texture
        assert re.search(r"^\s*enableMipMap: 0$", meta, re.M), texture
        assert re.search(r"^\s*nPOTScale: 0$", meta, re.M), texture
        with Image.open(texture) as im:
            imports[texture.relative_to(study).as_posix()] = [*im.size, texture.stat().st_size]
    return dict(sceneDependencies=dependencies, imports=imports)


if __name__ == "__main__":
    result = {str(h): check_player(w,h) for w,h in ((1280,720),(1920,1080))}
    result.update(check_assets())
    (evidence / "asset-checks.json").write_text(json.dumps(result, indent=2) + "\n")
    print(f"Verified both live captures, {len(result['imports'])} imports and {len(result['sceneDependencies'])} scene references.")
