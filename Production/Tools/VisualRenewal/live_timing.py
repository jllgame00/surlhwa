"""Summarize the additional paired-visit timings without the click-writing proof driver."""
from collections import Counter
from pathlib import Path
import json
import sys

from compare_campaign import lines, read, reference, sha
from performance_review import between_positive_observations, distribution, owner_log
from verify_campaign_proof import inventory, player_path


def inspect(folder):
    expected = read(folder / 'expected-run.json')
    process = read(folder / 'process.json')
    assert process['exitCode'] == 0 and not process['timedOut']
    assert expected['visualRenewal'] and expected['fixture'] == 'live-timing' and expected['act'] == 7
    assert expected['executableSha256'].lower() == sha(player_path(7, True, True))
    assert '-campaignProof' not in expected['arguments'] and not (folder / 'simulated-input.jsonl').exists()
    assert read(folder / 'inventory.json')['files'] == inventory(7, True, True)
    assert not (folder / 'errors.log').exists()
    assert not any(word in (folder / 'Player.log').read_text(encoding='utf-8-sig')
                   for word in ('Exception', 'Assertion failed', 'Error:'))
    data = read(folder / 'performance-summary.json')
    info = read(folder / 'performance-metadata.json')
    assert info == data['metadata'] and info['finalized'] and data['status'] == 'MEASUREMENTS_RECORDED'
    assert not data['issues'] and not info['evidenceProbeEnabledAtStart'] and not info['droppedSamples']
    assert info['height'] == expected['height'] in (720, 1080)
    assert info['width'] == expected['width'] == info['height'] * 16 // 9
    assert info['graphicsApi'].startswith('Direct3D 11') and info['vSyncCount'] == 0
    assert info['inputTier'] == 'unclassified external/human input' and info['scene'] == 'Bar_Q1_Final'
    assert not info['batchMode'] and not info['continuousCapture'] and data['captureIntervals'] == []
    assert info['targetFrameRate'] == 60 and info['renderPath'] == 'normal camera'
    times, owned = owner_log(folder, info)
    frames = lines(folder / 'performance-frames.jsonl')
    eligible = [r for r in frames if not r['warmup'] and r['focused']]
    assert distribution([r['frameMs'] for r in eligible], True) == data['foregroundMetrics']['frameMs']
    covered = [r for r in eligible if between_positive_observations(r, times, owned)]
    visit = [r for r in covered if r['slot'] == 24 and r['paired']]
    assert visit and visit[-1]['timeSeconds'] - visit[0]['timeSeconds'] >= 60
    assert len(visit) == visit[-1]['frame'] - visit[0]['frame'] + 1
    assert visit[0] == next(r for r in frames if r['paired'])
    assert all(r['focused'] for r in frames if visit[0]['frame'] <= r['frame'] <= visit[-1]['frame'])
    assert all(active for t, active in zip(times, owned) if visit[0]['timeSeconds'] <= t <= visit[-1]['timeSeconds'])
    assert {'codex', 'settings', ''} <= {r['modal'] for r in visit}
    assert {(False, False), (True, True)} <= {(r['largeText'], r['highContrast']) for r in visit}
    settings = read(folder / 'save/settings.json')
    assert settings['largeText'] and settings['highContrast']
    origin = read(folder / 'checkpoint-origin.json')
    source = Path(origin['source'])
    assert source.parent == reference / 'checkpoints' and origin['kind'] == 'Checkpoint'
    assert set(origin['files']) == {'current.json', 'previous.json'}
    for file, digest in origin['files'].items():
        assert sha(folder / 'origin/slot1' / file) == sha(source / 'slot1' / file) == digest
    saves = {name: sha(folder / 'save/slot1' / name) for name in origin['files']}
    current = read(folder / 'save/slot1/current.json')
    assert current['payload']['slotIndex'] == 24
    if source.name == 'before-service-24':
        assert saves == origin['files'] and current['sequence'] == 266
        assert all(r['phase'] == 'Brewing' for r in visit)
        assert any(r['tool'] == 'pour' for r in visit) and any(r['modal'] == 'guide' for r in visit)
    else:
        assert source.name == 'after-service-24' and saves['previous.json'] == origin['files']['current.json']
        assert current['sequence'] == 268 and current['payload']['phase'] == 'Result'
        assert visit[0]['phase'] == 'Reaction' and visit[-1]['phase'] == 'Result'
        assert current['payload']['services'] == read(source / 'slot1/current.json')['payload']['services']
    hitches = [{k: r[k] for k in ('frame', 'frameMs', 'phase', 'modal', 'tool', 'saving')}
               for r in eligible if r['frameMs'] > 50]
    return dict(run=folder.name, build=info['buildGuid'], height=info['height'],
                source=source.name, sequence=current['sequence'], generationsSha256=saves,
                firstPairedFrame=visit[0]['frame'], lastPairedFrame=visit[-1]['frame'],
                inventorySha256=sha(folder / 'inventory.json'),
                summarySha256=sha(folder / 'performance-summary.json'), phases=Counter(r['phase'] for r in visit),
                panels=Counter(r['modal'] or 'room' for r in visit), tools=Counter(r['tool'] for r in visit if r['tool']),
                unityFocused=data['foregroundMetrics']['frameMs'], hitchesAbove50ms=hitches,
                windowsPairedSeconds=round(sum(r['frameMs'] for r in visit)/1000, 3),
                windowsPaired=distribution([r['frameMs'] for r in visit], True),
                windowsPairedAbove33_34ms=sum(r['frameMs'] > 33.34 for r in visit),
                maxTextureBytes=info['maxTextureBytes'], peakWorkingSetBytes=process['maxWorkingSetBytes'])


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without -O for evidence assertions')
    report = inspect(Path(sys.argv[1]).resolve())
    Path(sys.argv[2]).write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(report['run'], report['windowsPairedSeconds'], report['windowsPaired'])
