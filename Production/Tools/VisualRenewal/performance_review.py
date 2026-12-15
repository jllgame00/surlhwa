"""Compact frame and working-set evidence from the existing final-camera profiler."""
from bisect import bisect_left
import csv
from datetime import datetime
import json
from pathlib import Path
import sys

from compare_campaign import lines, read, reference, sha, verify
from summarize_campaign_performance import CONTEXT, distribution, steady_seconds


rooms = ('room-0-memories-solo', 'room-1-memories-solo',
         'room-1-memories-paired', 'complete-seven-memory-room')


def utc(text):
    return datetime.fromisoformat(text.replace('Z', '+00:00')).timestamp()


def owner_log(folder, info):
    times, owned = [], []
    epoch = utc(info['startedUtc'])
    with (folder / 'foreground.csv').open(encoding='ascii') as source:
        for observation in csv.DictReader(source):
            times.append(utc(observation['utc']) - epoch)
            owned.append({'True': True, 'False': False}[observation['playerOwnsForeground']])
    assert any(owned) and all(a < b for a, b in zip(times, times[1:]))
    return times, owned


def between_positive_observations(row, times, owned):
    start = bisect_left(times, row['timeSeconds'] - row['frameMs'] / 1000) - 1
    end = bisect_left(times, row['timeSeconds'])
    return (start >= 0 and end < len(times) and all(owned[start:end+1])
            and all(times[i]-times[i-1] < 1 for i in range(start+1, end+1)))


def input_log_timing(folder, intervals, hitches):
    # The proof samples realtimeSinceStartup inside the probe's paired capture interval.
    # Intersect all 376 intervals. Allow 1 ms for Unity's text serialization of floats.
    stamps = (folder / 'capture-times.csv').read_text(encoding='utf-8-sig').splitlines()
    images = [w for w in intervals if not w['label'].startswith('archive-')]
    low, high = -float('inf'), float('inf')
    assert len(stamps) == 376
    for stamp, w in zip(stamps, images, strict=True):
        _, name, seconds = stamp.split(',')
        assert name == w['label'] and w['finished']
        low = max(low, float(seconds) - w['endSeconds'] - .001)
        high = min(high, float(seconds) - w['startSeconds'] + .001)
    assert low <= high
    commands = lines(folder / 'simulated-input.jsonl')
    times = [r['time'] for r in commands]
    assert times and times == sorted(times)
    for h in hitches:
        start = h['timeSeconds'] - h['frameMs'] / 1000
        i = bisect_left(times, start + low - .002)
        if i < len(times) and times[i] <= start + high + .002:
            h['nearInputLog'] = commands[i]['control']
            h['possibleStartDeltaMs'] = [round((times[i] - start - epoch) * 1000, 3) for epoch in (high, low)]
    return dict(entries=len(times), offsetSeconds=[low, high], nearFrameStart=sum('nearInputLog' in h for h in hitches),
                inputSha256=sha(folder / 'simulated-input.jsonl'))


def review(folder):
    data = read(folder / 'performance-summary.json')
    info = read(folder / 'performance-metadata.json')
    assert info == data['metadata'] and data['status'] != 'INCOMPLETE', data['issues']
    process = read(folder / 'process.json')
    assert process['exitCode'] == 0 and not process['timedOut']
    settings = {k: info[k] for k in ('cpu', 'gpuName', 'graphicsApi', 'unityVersion', 'scene', 'renderPath',
                                     'vSyncCount', 'targetFrameRate', 'inputTier', 'captureGuardFrames',
                                     'sampleBufferManagedBytes')}
    settings['driver'] = next(v['DriverVersion'] for v in data['host']['gpu'] if v['Name'] == settings['gpuName'])
    assert info['finalized'] and not info['continuousCapture'] and not info['batchMode']
    assert info['renderPath'] == 'normal camera' and info['targetFrameRate'] == 60
    excluded = {i for t in data['captureIntervals'] for i in range(t['startFrame'] - 1,
                t['endFrame'] + info['captureGuardFrames'] + 1)}
    owned = []
    times = []
    if folder != reference:
        errors = verify(folder, 7, True, True)
        assert not errors, errors
        times, owned = owner_log(folder, info)
        assert info['textureSamples'] > 0 and 0 < info['minTextureBytes'] <= info['maxTextureBytes']
    frames, bracketed, hitches = [], [], []
    owned_holds = {}
    owned_cycles = set()
    with (folder / 'performance-frames.jsonl').open(encoding='utf-8-sig') as source:
        for line in source:
            r = json.loads(line)
            if not r['focused'] or r['warmup'] or r['frame'] in excluded:
                continue
            frames.append(r['frameMs'])
            bracket = between_positive_observations(r, times, owned)
            if bracket:
                bracketed.append(r['frameMs'])
                if r['scenario'].startswith('codex-lifecycle-'):
                    owned_cycles.add(r['scenario'])
                else:
                    owned_holds.setdefault(tuple(r[field] for field in CONTEXT), []).append(
                        dict(frame=r['frame'], frameMs=r['frameMs']))
            if r['frameMs'] > 50:
                details = {k: r[k] for k in ('frame', 'timeSeconds', 'frameMs', 'mainThreadMs', 'slot',
                                              'phase', 'modal', 'scenario', 'method', 'tool', 'saving', 'gcAllocatedBytes')}
                details['windowsBracket'] = bracket if times else None
                hitches.append(details)
    recorded = data['foregroundMetrics']
    assert distribution(frames, True) == recorded['frameMs']
    windows = {}
    cycles = set()
    for w in data['workloads']:
        name = w['scenario']
        if not w['focused']:
            continue
        if name.startswith('codex-lifecycle-'):
            cycles.add(name)
        if name.startswith(('room-', 'prepared-')) or name in ('complete-seven-memory-room', 'large-korean-codex'):
            if w['steadySeconds'] > windows.get(name, {}).get('seconds', 0):
                windows[name] = dict(seconds=round(w['steadySeconds'], 4), frames=w['metrics']['frameMs'])
    assert len(cycles) == 20 and len(windows) == 9
    assert all(windows[key]['seconds'] >= 60 for key in rooms)
    for key, rows in owned_holds.items():
        name = key[0]
        if name in windows:
            period = steady_seconds(rows)
            window = windows[name]
            if period > window.get('windowsSeconds', 0):
                window.update(windowsSeconds=period, windowsFrames=distribution([r['frameMs'] for r in rows], True))
    return dict(run=folder.name, settings=settings, os=info['operatingSystem'], start=info['startedUtc'],
                width=info['width'], height=info['height'], seconds=round(info['durationSeconds'], 3),
                raw=data['rawSamples'], captureExcluded=data['excludedCaptureSamples'],
                warmupExcluded=data['excludedWarmupSamples'], eligible=data['eligibleSamples'],
                unityFocused=recorded['frameMs'], above33_34ms=sum(ms > 33.34 for ms in frames), hitchesAbove50ms=hitches,
                proofLogTiming=input_log_timing(folder, data['captureIntervals'], hitches),
                unavailable=data['foregroundUnavailableMetrics'], windowsCodexCycles=len(owned_cycles) if times else None,
                windowsOwnerPolls=len(times), windowsPlayerOwned=sum(owned),
                windowsFirstOwnedSeconds=times[owned.index(True)] if times else None,
                windowsFalseAfterFirstOwned=owned[owned.index(True):].count(False) if times else None,
                withAdjacentWindowsOwnerSamples=distribution(bracketed, True) if times else None,
                foreground={k: recorded[k] for k in ('gpuMs', 'timingMainMs', 'gcAllocatedBytes',
                                                      'totalUsedBytes', 'gfxUsedBytes', 'probeMs')},
                peakWorkingSetBytes=process['maxWorkingSetBytes'],
                texture={key: info[key] for key in ('textureSamples', 'minTextureBytes', 'maxTextureBytes',
                                                   'maxNonStreamingTextureBytes') if key in info} or None,
                longestWindows=windows, codexCycles=len(cycles),
                sourceSummarySha256=sha(folder / 'performance-summary.json'))


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without -O for evidence assertions')
    records = [review(path) for path in (reference, Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve())]
    assert [r['height'] for r in records] == [1080, 1080, 720]
    assert all(r['settings'] == records[0]['settings'] for r in records)
    for record in records[1:]:
        assert record['windowsCodexCycles'] == 20
        for key in rooms:
            assert record['longestWindows'][key]['windowsSeconds'] >= 60, (record['run'], key)
    evidence = dict(method='Final camera, instrumented Windows builds, simulated input. Nearest-rank frame times in ms. '
                           'Exclude warmup and capture guards. Separate Windows column estimates full frames between '
                           'positive 500 ms foreground polls, with no negative poll or gap of a second or more. '
                           'Aligned to probe UTC start. Unavailable for archive. '
                           'Process peak sampled externally every 500 ms. Texture.currentTextureMemory sampled at 1 Hz. '
                           '50 ms lists stalls for inspection and is not a hardware acceptance threshold.',
                    association='Compare the click log timestamp with the beginning of a long frame. Clock offset bounds '
                                'intersect the 376 paired capture intervals with 1 ms rounding allowance. A match means '
                                'the possible time range overlaps ±2 ms of frame start. Timing proximity does not '
                                'establish cause. No stall removed.',
                    hardwareAccepted=False, runs=records)
    Path(sys.argv[3]).write_text(json.dumps(evidence, indent=2) + '\n', encoding='utf-8')
    for record in records:
        print(record['run'], record['unityFocused'], 'over 50 ms:', len(record['hitchesAbove50ms']))
