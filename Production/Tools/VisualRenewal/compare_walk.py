"""Measure repeated native texels in a held pose, independently of the static scenery."""
import csv
import json
from pathlib import Path
import sys

import numpy as np
from PIL import Image


def measure(run, height):
    with (run / 'samples.csv').open(encoding='utf-8-sig') as stream:
        rows = [r for r in csv.DictReader(stream) if int(r['height']) == height]
    assert [int(r['frame']) for r in rows] == list(range(1, 63))
    art = np.array([[float(r['artX']), float(r['artY'])] for r in rows])
    feet = np.array([[float(r['footX']), float(r['footY'])] for r in rows])
    previous = None
    changes = {}
    for r in rows:
        name = f"{height}-{int(r['frame']):03}"
        pixels = np.asarray(Image.open(run / (name + '.png')))
        back = np.asarray(Image.open(run / (name + '-back.png')))
        mask = np.any(pixels != back, axis=2)
        assert mask.sum() > 800, name
        if previous is not None and previous[0] == r['mesh']:
            # Both samples must show the guest, excluding changed depth occlusion at stools and snow.
            shared = mask & previous[1]
            assert shared.sum() > 750
            changed = np.max(np.abs(pixels.astype(int) - previous[2]), axis=2) > 2
            changes[int(r['frame'])] = float(changed[shared].mean())
        previous = (r['mesh'], mask, pixels)
    worst = max(changes, key=changes.get)
    return feet, dict(frames=len(rows), held_pairs=len(changes),
                      max_fractional_error_px=round(float(abs(art - np.rint(art)).max()), 5),
                      max_axis_offset_px=round(float(abs(art - feet).max()), 5),
                      median_changed_percent=round(float(np.median(list(changes.values())) * 100), 4),
                      worst_changed_percent=round(changes[worst] * 100, 4),
                      worst_pair=[worst-1, worst] if changes[worst] else None)


def compare(before, after):
    result = {}
    for height in (720, 1080):
        feet, original = measure(before, height)
        track, revised = measure(after, height)
        assert np.array_equal(feet, track), height
        assert revised['max_fractional_error_px'] <= .002 and revised['max_axis_offset_px'] <= .502
        assert revised['median_changed_percent'] < original['median_changed_percent'] * .1
        result[height] = dict(before=original, after=revised, identical_foot_track=True)
    return result


if __name__ == '__main__':
    print(json.dumps(compare(*map(Path, sys.argv[1:])), indent=2))
