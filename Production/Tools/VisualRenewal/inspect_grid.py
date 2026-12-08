"""Check two independent causes of temporal change in the accepted Q1 pose replay."""
import json
import math
from pathlib import Path
from statistics import median

from PIL import Image, ImageChops


def main():
    prod = Path(__file__).resolve().parents[2]
    run = prod / "Validation/Evidence/q1-final-ordinary-04"
    poses = json.loads((run / "result.json").read_text(encoding="utf-8-sig"))["motion"]
    frames = sorted((run / "Q1_Ordinary_motion_1280").glob("*.png"))
    assert len(frames) == len(poses)
    # This rear shelf patch stays clear of both actors throughout the approach.
    box = (490, 146, 595, 188)
    shelf, offsets = [], []
    last_patch = None
    for frame, pose in zip(frames, poses):
        if pose["phase"] != "Arriving":
            break
        with Image.open(frame) as im:
            assert im.size == (1280, 720)
            patch = im.convert("RGB").crop(box)
        if last_patch is not None:
            diff = ImageChops.difference(last_patch, patch)
            shelf.append(sum(pixel != (0, 0, 0) for pixel in diff.getdata()))
        x, z = pose["position"]["x"], pose["position"]["z"]
        yaw = math.radians(-28)
        # Orthographic screen-right projection in output pixels relative to the world origin.
        offsets.append((x * math.cos(yaw) - z * math.sin(yaw)) * 720 / (2 * 4.85))
        last_patch = patch
    delta = [abs(b - a) for a, b in zip(offsets, offsets[1:])]
    assert len(delta) > 5
    evidence = dict(source=run.name, frames=len(offsets), size=[1280,720], fixed_rear_shelf_xyxy=box,
                    max_changed_shelf_pixels=max(shelf), median_changed_shelf_pixels=median(shelf),
                    horizontal_steps=len(delta),
                    steps_over_one_tenth_pixel_from_integer=sum(abs(d-round(d)) > .1 for d in delta),
                    projected_texel_at_720={"bartender": 720/9.7*1.12/52, "guest": 720/9.7*1.12/70},
                    limitation="Archived pose replay, fixed camera; no focus transition or new character gait.")
    out = prod / "Validation/PixelCoreV0/Baseline/motion-grid.json"
    out.write_text(json.dumps(evidence, indent=2))


if __name__ == "__main__":
    main()
