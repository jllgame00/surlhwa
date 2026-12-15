"""Verify the V6 art inputs in place. Only the requested CSV is written."""
import csv
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

tools = Path(__file__).resolve().parent
production = tools.parents[2]
unity = production / 'Unity'
validation = production / 'Validation'
art = unity / 'Assets/Surlhwa'
renewal = art / 'Renewal'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def validate():
    with (validation / 'VisualRenewal/final-guids.csv').open(encoding='utf-8') as src:
        identities = {unity / r['path']: r for r in csv.DictReader(src) if r['path'].startswith('Assets/')}
    generated = {}
    for script in ('walnut', 'shelves', 'winter', 'firs', 'reading', 'bottles', 'vessels'):
        output = subprocess.check_output(['node', tools / (script + '.mjs'), '--check'], text=True)
        for line in output.splitlines():
            name, size, colors, length = line.split()
            path = renewal / name
            assert path not in generated and path.stat().st_size == int(length), name
            assert identities[path]['pixels'] == size and 1 < int(colors) <= 256, name
            generated[path] = (script + '.mjs', colors)
    pngs = set(renewal.rglob('*.png'))
    assert len(generated) == 88 and set(generated) == pngs
    assert {p for p in renewal.rglob('*') if p.is_file() and p.suffix != '.meta'} == {
        p for p in identities if renewal in p.parents}
    assert art / 'Q1Polish/PrinceSideQuarter.png' in identities

    audio = json.loads((production / 'SourceArt/FinalProduction/Audio/manifest.json').read_text('utf-8'))
    rows = []
    for path, entry in identities.items():
        new = renewal in path.parents
        if not new and path.suffix not in ('.png', '.wav', '.ttf'):
            continue
        settings = Path(str(path) + '.meta').read_text('utf-8-sig')
        assert re.search(r'^guid: (\w+)$', settings, re.M)[1] == entry['guid'], path
        origin, colors = 'c952907', ''
        if path in generated:
            origin, colors = generated[path]
            ui = path.parent.name == 'Reading'
            for key, value in dict(enableMipMap=0, sRGBTexture=1, isReadable=0, filterMode=0,
                                   wrapU=1, wrapV=1, nPOTScale=0, textureCompression=0,
                                   spriteMode=int(ui), textureType=8 if ui else 0).items():
                assert set(re.findall(r'\b' + key + r': (\d+)', settings)) == {str(value)}, (path, key)
        elif new:
            origin = {'.asset': 'Q1 grove quad', '.shader': 'MeasuredDrink', '.mat': path.stem + '.png'}[path.suffix]
        else:
            assert subprocess.check_output(['git', 'show', 'c952907:' + path.relative_to(production.parent).as_posix()],
                                           cwd=production.parent) == path.read_bytes(), path
            if path.parent == art / 'FinalArt/Audio':
                assert audio['assets'][path.stem]['sha256'] == sha(path), path
        rows.append([entry['path'], entry['guid'], origin, entry['pixels'], colors, path.stat().st_size, sha(path)])
    assert sha(art / 'SliceAssets/Noto-OFL.txt') == sha(validation / 'Builds/VisualRenewal/Noto-OFL.txt')
    return sorted(rows)


if __name__ == '__main__':
    verified = validate()
    with Path(sys.argv[1]).open('w', newline='', encoding='utf-8') as dst:
        report = csv.writer(dst, lineterminator='\n')
        report.writerow(['path', 'guid', 'source', 'pixels', 'rgba_colors', 'file_bytes', 'sha256'])
        report.writerows(verified)
    print(len(verified), 'verified bindings and retained media, 88 reproduced maps, packaged Noto OFL matched.')
