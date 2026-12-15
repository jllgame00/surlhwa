"""Audit the private B02 Windows pointer observations and both Continue pairs."""
from itertools import groupby
import json
from pathlib import Path

from compare_campaign import ROOT, lines, read, reference, sha
from verify_campaign_proof import player_path


player = player_path(7, True, True)
data = player.parent / (player.stem + '_Data')
assembly = data / 'Managed/Surlhwa.Presentation.dll'
runs = ROOT / 'Temp/VisualRenewalFinal/Runs'
states = 'phase sequence modal ingredient target jigger mixing serving shaker'.split()


def audit(name, profile, checkpoint):
    folder = runs / name
    result = read(folder / 'result.json')
    args = result['args']
    assert Path(args[0]) == player and result['exeSha256'] == sha(player)
    assert result['level'] == sha(data / 'level0') and result['presentation'] == sha(assembly)
    assert result['native'] and result['exitCode'] == 0 and not (folder / 'errors.log').exists()
    assert '-campaignProof' not in args and not (folder / 'simulated-input.jsonl').exists()
    assert '-force-d3d11' in args and args[args.index('-screen-width')+1] == '1280'
    assert args[args.index('-screen-height')+1] == '720'
    assert Path(args[args.index('-campaignEvidenceRoot')+1]) == folder
    save = runs / profile / 'save'
    assert Path(args[args.index('-campaignSaveRoot')+1]) == save
    assert Path(args[args.index('-campaignHistoryRoot')+1]) == save.parent / 'history'
    origin = read(save.parent / 'origin.json')
    source = reference / 'checkpoints' / checkpoint
    assert ROOT / 'Validation/Evidence' / origin['origin'] == source
    assert set(origin['files']) == {'current.json', 'previous.json'}
    for file, digest in origin['files'].items():
        assert sha(source / 'slot1' / file) == digest
    generations = {n: sha(save / 'slot1' / n) for n in origin['files']}
    final = read(folder / 'observation.json')
    rows = lines(folder / 'watch.jsonl')
    keys = folder / 'input-observed.jsonl'
    for record in lines(folder / 'transitions.jsonl') + [final]:
        assert record['processId'] == result['pid'] and record['scene'] == 'Bar_Q1_Final'
        assert not record['overflowText'] and not record['invalidRenderers'] and not record['saveError']
        assert record['eventSystems'] == record['audioListeners'] == 1
    assert all(a['observedUtc'] < b['observedUtc'] for a, b in zip(rows, rows[1:]))
    assert all(r['owned'] and r['focused'] for r in rows if r['phase'] != 'menu')
    armed = [r for r in rows if r['nativeOwnershipEstablished']]
    missed = sum(not r['owned'] for r in armed)
    assert armed and final['nativeOwnershipEstablished'] and final['focused'] and not final['saving']
    assert final['foregroundProcessId'] == result['pid']
    # Keep the title focus interruption visible. That run is supplemental only.
    assert final['nativeInterrupted'] == (name == 'vr-native-result-03') == (missed > 0)
    assert final['guestIds'] == ['guest_chunhyang', 'guest_mongryong'] and final['encounter'] == 24
    trace = [[*state, sum(1 for _ in group)] for state, group in
             groupby(rows, key=lambda r: tuple(r[k] for k in states)) if state[0] != 'menu']
    out = dict(name=name, source=origin, sha256AtCheck=generations,
               watchSha256=sha(folder / 'watch.jsonl'), observationSha256=sha(folder / 'observation.json'),
               samples=len(rows), foregroundSinceArmed=len(armed)-missed, missedSinceArmed=missed,
               preArmTitleSamples=len(rows)-len(armed), interrupted=final['nativeInterrupted'],
               keyObservations=[k['key'] for k in lines(keys) if k['owned']] if keys.exists() else [],
               states=trace)
    if checkpoint == 'before-service-24':
        assert generations == origin['files'] and final['sequence'] == 266 and final['services'] == 24
        assert all(r[:3] == ['Brewing', 266, ''] for r in trace)
    else:
        assert final['phase'] == 'Result' and final['sequence'] == 268 and final['services'] == 25
        assert final['recipe'] == 'recipe_dry_martini' and generations['previous.json'] == origin['files']['current.json']
        assert '69.84 ml' in ' '.join(final['visibleText']) and abs(final['visibleServingMl'] - 69.8382) < .0001
        settings = read(save / 'settings.json')
        assert settings['largeText'] and settings['highContrast']
        out.update(reading={'largeText': True, 'highContrast': True}, visibleMl=final['visibleServingMl'],
                   display='69.84 ml', servingProfile=final['servingProfile'])
    return out


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without -O for evidence assertions')
    records = [audit(name, 'vr-native-service-04', 'before-service-24')
               for name in ('vr-native-service-04', 'vr-native-reload-05')]
    records += [audit(name, 'vr-native-result-03', 'after-service-24')
                for name in ('vr-native-result-03', 'vr-native-result-reload-06')]
    dest = ROOT / 'Validation/VisualRenewal'
    for height, pair in ((720, records[:2]), (1080, records[2:])):
        live = read(dest / f'live-{height}.json')
        assert pair[0]['sha256AtCheck'] == pair[1]['sha256AtCheck'] == live['generationsSha256']
    pours, reload, result, restored = [r['states'] for r in records]
    assert [v[5:7] for v in pours] == [[0,0],[.49995,0],[.9999,0],[.9999,0],[.33322,.66668],[0,.9999],[0,.9999],[0,1.49985]]
    assert pours[-1][3:5] == ['dry_vermouth', 'Mixing']
    assert len(reload) == 1 and reload[0][3:9] == ['whiskey', 'Jigger', 0, 0, 0, 0]
    assert result[0][:2] == ['Reaction', 267] and {v[2] for v in result} == {'', 'settings', 'codex'}
    assert len(restored) == 1 and restored[0][:-1] == result[-1][:-1]
    report = dict(scene='Bar_Q1_Final', presentationSha256=sha(assembly), records=records,
                  input='Windows pointer via Computer Use, 1280 by 720, D3D11. Separate Player processes with private save roots. No in-game simulation. State polling near 10 Hz. Armed once both Unity and OS focus are present.',
                  caveat='03 lost ownership at the title and is supplemental only. Continue restores the published snapshot. In-progress tool contents and selected glass profile are transient. Empty key observations give no physical keyboard certification.',
                  stateOrder=states[:5] + [name+'Ml' for name in states[5:]] + ['observations'])
    (dest / 'native.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    for r in records:
        print(r['name'], r['samples'], r['foregroundSinceArmed'], r['missedSinceArmed'], r['keyObservations'])
