"""Build the native-pixel A review sheets from the Unity pair and PixelCore capture."""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[4]
evidence = root / "Production/Validation/PixelCoreV0/Environment"
paper = "#1e2530"
text = "#ead9bb"
font = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 16)


def write_comparison(width):
    scale = width / 1280
    regions = [
        ("Niche and bottle shelf", (621, 125, 909, 289)),
        ("Bartender and countertop", (500, 246, 788, 410)),
        ("Guest, stool and floor", (371, 367, 659, 531)),
    ]
    images = [Image.open(evidence / f"unity-{kind}-{width}.png").convert("RGB")
              for kind in ("before", "after")]
    assert images[0].size == images[1].size == (width, width * 9 // 16)
    assert ImageChops.difference(*images).getbbox() is not None
    w, h = round(288 * scale), round(164 * scale)
    sheet = Image.new("RGB", (3*w+32, 2*h+86), paper)
    draw = ImageDraw.Draw(sheet)
    for row, (im, title) in enumerate(zip(images, ["Current Q1", "V0 on existing meshes"])):
        y = 35 + row * (h + 28)
        draw.text((8, y-23), title, fill=text, font=font)
        for col, (_, native_box) in enumerate(regions):
            box = tuple(round(v*scale) for v in native_box)
            crop = im.crop(box)
            assert crop.size == (w,h)
            sheet.paste(crop, (8+col*(w+8), y))
    for col,(name,_) in enumerate(regions):
        draw.text((8+col*(w+8), 2*h+61), name, fill=text, font=font)
    sheet.save(evidence / f"unity-detail-{width}.png")


if __name__ == "__main__":
    for width in (1280,1920):
        write_comparison(width)
    native = Image.open(evidence / "pixelcore-native.png").convert("RGB")
    assert native.size == (640,360)
    def sha(path):
        return hashlib.sha256(path.read_bytes()).hexdigest()
    report = {
        "native_dimensions": native.size,
        "native_rgb_colors": len(native.getcolors(native.width*native.height)),
        "native_sha256": sha(evidence/"pixelcore-native.png"),
        "display_scales": [2,3]
    }
    assert report["native_rgb_colors"] <= 256
    if len(sys.argv) > 1:
        report["independent_render_sha256"] = sha(Path(sys.argv[1]))
        assert report["independent_render_sha256"] == report["native_sha256"], "Render differs at the same seed and time"
    for zoom in (2,3):
        resized = native.resize((640*zoom,360*zoom), Image.Resampling.NEAREST)
        assert ImageChops.difference(native, resized.resize(native.size, Image.Resampling.NEAREST)).getbbox() is None
        resized.save(evidence / f"pixelcore-{640*zoom}.png")
    areas = [
        ("Shelf and niche", (306,65,405,138)),
        ("Guest at the rail", (216,180,315,253)),
        ("Snow and branches", (507,167,606,240)),
    ]
    sheet = Image.new("RGB",(3*198+32,73+146+70),paper)
    draw = ImageDraw.Draw(sheet)
    for col,(name,box) in enumerate(areas):
        crop=native.crop(box)
        x=8+206*col
        draw.text((x,5),name,fill=text,font=font)
        sheet.paste(crop,(x,33))
        sheet.paste(crop.resize((198,146),Image.Resampling.NEAREST),(x,132))
    draw.text((8,108),"Same native crops enlarged 2× below",fill=text,font=font)
    sheet.save(evidence/"pixelcore-detail.png")
    for width in (1280,1920):
        old,new = [Image.open(evidence/f"unity-{v}-{width}.png").convert("RGB") for v in ("before","after")]
        diff=ImageChops.difference(old,new)
        report[str(width)] = {
            "unity_changed_fraction": sum(c for c,rgb in diff.getcolors(diff.width*diff.height) if rgb!=(0,0,0))/(diff.width*diff.height),
            "unity_changed_bounds": diff.getbbox()
        }
    (evidence/"checks.json").write_text(json.dumps(report,indent=2)+"\n",encoding="utf-8")
