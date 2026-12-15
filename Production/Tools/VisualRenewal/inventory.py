"""Read the imported Production project. Resolve the final scene and art set by GUID."""
import csv
from collections import Counter
from pathlib import Path
import re
import sys

from PIL import Image

production = Path(__file__).resolve().parents[2]
project = production / 'Unity'
assets = project / 'Assets'
scene = assets / 'Surlhwa/Scenes/Bar_Q1_Final.unity'
art = assets / 'Surlhwa/FinalArt'
guid_pattern = re.compile(rb'guid: ([a-f0-9]{32})')


def references(path):
    return Counter(x.decode() for x in guid_pattern.findall(path.read_bytes()))


def inventory():
    paths = {}
    for meta in assets.rglob('*.meta'):
        with meta.open('rb') as src:
            key = guid_pattern.search(src.read(180))
        if key:
            guid = key[1].decode()
            assert guid not in paths, (paths.get(guid), meta)
            paths[guid] = meta.with_suffix('')
    # Check the same URP/TMP files Unity compiled, independent of package cache hashes.
    for package, file in [('ugui', 'Runtime/TMP/TMP_FontAsset.cs'),
                          ('render-pipelines.universal', 'Shaders/Unlit.shader'),
                          ('render-pipelines.universal', 'Runtime/UniversalAdditionalCameraData.cs'),
                          ('render-pipelines.universal', 'Editor/AssetVersion.cs')]:
        for meta in (project / 'Library/PackageCache').glob(f'com.unity.{package}@*/{file}.meta'):
            key = guid_pattern.search(meta.read_bytes())[1].decode()
            paths[key] = meta.with_suffix('')
    scene_refs, art_refs = references(scene), Counter()
    family = {g for g, path in paths.items() if art in path.parents and path.is_file()}
    for g in family:
        if paths[g].suffix in ('.asset', '.mat'):
            art_refs.update(references(paths[g]))
    pending = set(scene_refs) | family | {guid_pattern.search(scene.with_suffix('.unity.meta').read_bytes())[1].decode()}
    used = set()
    rows = []
    while pending:
        guid = pending.pop()
        if guid in used:
            continue
        used.add(guid)
        if guid.startswith('0000000000000000'):
            rows.append([guid, 'Unity built-in', scene_refs[guid], art_refs[guid], '', ''])
            continue
        path = paths.get(guid)
        assert path and path.is_file(), ('missing asset', guid, path)
        name = re.sub(r'^Library/PackageCache/([^@]+)@[^/]+/', r'Packages/\1/', path.relative_to(project).as_posix())
        assert '/VisualRenewalV0/' not in name and '/BartendingPrototype/' not in name, name
        dimensions = ''
        if path.suffix in ('.asset', '.mat', '.prefab'):
            pending.update(references(path))
        if path.suffix == '.png':
            with Image.open(path) as im:
                dimensions = '%dx%d' % im.size
        rows.append([guid, name, scene_refs[guid], art_refs[guid], 'yes' if guid in family else '', dimensions])
    return sorted(rows, key=lambda r: (r[1], r[0]))


if __name__ == '__main__':
    data = inventory()
    with Path(sys.argv[1]).open('w', newline='', encoding='utf-8') as dst:
        writer = csv.writer(dst, lineterminator='\n')
        writer.writerow(['guid', 'path', 'scene_references', 'final_art_references', 'in_final_art', 'pixels'])
        writer.writerows(data)
    print(len(data), 'unique IDs,', sum(x[2] > 0 for x in data), 'direct scene IDs,',
          sum(x[3] > 0 for x in data), 'direct art IDs,', sum(bool(x[4]) for x in data), 'FinalArt files.')
