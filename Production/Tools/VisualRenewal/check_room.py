"""Audit the final scene against the V0 handoff, including the two coplanar worktop joins."""
from pathlib import Path
import re
import struct
import subprocess

from PIL import Image

repo = Path(__file__).resolve().parents[3]
art = repo / 'Production/Unity/Assets/Surlhwa'
room = art / 'Renewal/Room'
scene = art / 'Scenes/Bar_Q1_Final.unity'
base = subprocess.check_output(['git', 'show', 'c952907:' + scene.relative_to(repo).as_posix()], cwd=repo)
before = base.decode().splitlines()
after = scene.read_text(encoding='utf8').splitlines()


def guid(path):
    return re.search(r'^guid: (\w+)', Path(str(path) + '.meta').read_text(), re.M)[1]


materials = {guid(path): path for path in room.glob('*.mat')}
planes = {}
for side, left, right in [('West', -2.6, .75), ('East', -.75, 2.6)]:
    original = art / 'Act1Assets/ProductionArt' / (side + '_winter_pineMesh.asset')
    plane = room / (side + 'Grove.asset')
    data = bytes.fromhex(re.search(r'_typelessdata: (\w+)', plane.read_text())[1])
    vertices = list(struct.iter_unpack('<8f', data))
    assert len(vertices) == 4
    for (x, y, z, nx, ny, nz, u, v), (s, t) in zip(vertices, [(0, 0), (0, 1), (1, 1), (1, 0)]):
        assert (z, nx, ny, nz, u, v) == (0, 0, 0, -1, s, t)
        assert abs(x - (right if s else left)) < 1e-5 and y == 2.625*t
    planes[guid(original)] = guid(plane)
changes = []
for old, new in zip(before, after, strict=True):
    if old == new:
        continue
    mesh = re.fullmatch(r'  m_Mesh: \{fileID: 4300000, guid: (\w+), type: 2\}', old)
    if mesh:
        assert old.replace(mesh[1], planes.pop(mesh[1])) == new
        continue
    match = re.fullmatch(r'  - \{fileID: 2100000, guid: (\w+), type: 2\}', new)
    assert match and match[1] in materials and re.sub('guid: [a-f0-9]+', 'guid: '+match[1], old) == new, (old, new)
    changes.append(match[1])
assert not planes and set(changes) == set(materials) and len(changes) == 116
assert len(materials) == len(list(room.glob('*.png')))
total = 0
for path in materials.values():
    mat = path.read_text()
    image = path.with_suffix('.png')
    settings = Path(str(image) + '.meta').read_text()
    assert mat.count('guid: ' + guid(image)) == 2 and '_ZWrite: 1' in mat
    for key, value in [('enableMipMap', 0), ('sRGBTexture', 1), ('isReadable', 0), ('filterMode', 0),
                       ('wrapU', 1), ('wrapV', 1), ('nPOTScale', 0), ('textureCompression', 0)]:
        assert set(re.findall(r'\b' + key + r': (\d+)', settings)) == {str(value)}, image
    with Image.open(image) as im:
        assert 1 < len(im.getcolors(256) or []) <= 256
        coverage = {c for n, c in im.convert('RGBA').getchannel('A').getcolors()}
        assert coverage == ({0, 255} if '_ALPHATEST_ON' in mat else {255}), path
        total += im.width * im.height * 4
top = Image.open(room / 'Walnut.png')
for side, x in [('CandleReturn', 0), ('PitcherReturn', 221)]:
    end = Image.open(room / (side + '.png'))
    assert end.crop((0, 95, 35, 118)).tobytes() == top.crop((x, 0, x + 35, 23)).tobytes()
print(f'{len(changes)} material slots, {len(materials)} colour maps, {total:,} base RGBA bytes. Both shared returns match.')
