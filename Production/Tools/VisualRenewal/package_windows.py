"""Bind the private launcher and owner review to the verified Windows runtime."""
import hashlib
import json
from pathlib import Path
import re
import sys
import xml.etree.ElementTree as ET
from zipfile import ZIP_DEFLATED, ZIP_STORED, ZipFile

from compare_campaign import ROOT, lines, read, sha, verify
from verify_campaign_proof import inventory


validation = ROOT / 'Validation'
review = validation / 'VisualRenewal'
build = validation / 'Builds/VisualRenewal'
launcher = validation / 'Play-Visual-Renewal.cmd'
identity = review / 'Build.json'
regressions = review / 'Regression.json'
player = build / 'SurlhwaVisualRenewal.exe'
prefix = 'Validation/Builds/VisualRenewal/'


def alternate_finish(evidence):
    quiet = evidence / 'vr-quiet-b02-720-01'
    full = evidence / 'vr-route-b02-720-02'
    errors = verify(quiet, 7, True, True)
    assert not errors, errors
    result = read(quiet / 'player-result.json')
    assert result['odysseusMismatchObserved'] and result['visitedSlots'] == [43, 44, 45, 46]
    checks = result['checks']
    assert all(checks.count(f'visible service feedback Result {slot}') == 1 for slot in result['visitedSlots'])
    assert 'completed menu Continue preserves both published generations without another write' in checks
    start = read(quiet / 'origin/slot1/current.json')
    final = read(quiet / 'save/slot1/current.json')
    p, q = start['payload'], final['payload']
    assert p['phase'] == 'Brewing' and p['slotIndex'] == 43 and len(p['memories']) == 6
    assert len(p['completedOccurrences']) == 43 and len(p['services']) == 46
    assert p['memories'] == q['memories'][:6] and p['services'] == q['services'][:-4]
    other = read(full / 'save/slot1/current.json')['payload']
    assert q['memories'][0]['variant'] == 'star_unlit' and other['memories'][0]['variant'] == 'star_glowing'
    assert [r['variant'] for r in q['memories'][1:]] == [r['variant'] for r in other['memories'][1:]]
    endings = []
    for run in (quiet, full):
        rows = {r['label']: r for r in lines(run / 'captures.jsonl')}
        endings.append([(rows[label]['textId'], list(filter(bool, rows[label]['visibleText'])))
                        for label in [*(f'act7-ending-{i}' for i in range(9)), 'p12-completed-menu-continue']])
    assert endings[0] == endings[1]
    return dict(run=quiet.name, comparedWith=full.name, checks=len(checks), captures=result['captures'],
                input=result['tier'], slots=result['visitedSlots'], fromSequence=start['sequence'], toSequence=final['sequence'],
                known=result['known'], departures=result['departures'], memories=result['memories'],
                inheritedAttempts=len(p['services']), finalAttempts=result['services'],
                lastDrink=q['services'][-1]['outcome'], otherLastDrink=other['services'][-1]['outcome'],
                matchedEndingLines=9, completedContinue=True, retainedUnlitStar=True,
                sha256={f: sha(quiet / f) for f in ('captures.jsonl', 'player-result.json', 'checkpoints.jsonl',
                                                    'origin/slot1/current.json', 'save/slot1/current.json', 'inventory.json')})


def regression_report():
    evidence = validation / 'Evidence'
    source = evidence / 'vr-editor-b02.xml'
    suite = ET.parse(source).getroot()
    tests = list(suite.iter('test-case'))
    passed = {c.get('fullname') for c in tests if c.get('result') == 'Passed'}
    assert suite.get('result') == 'Passed' and len(tests) == len(passed) == int(suite.get('total')) == 940
    assemblies = {a.get('name'): int(a.get('passed')) for a in suite.iter('test-suite')
                  if a.get('type') == 'Assembly'}
    assert sum(assemblies.values()) == len(passed) and assemblies['Surlhwa.Prototype.Tests.dll'] == 33
    failures = {}
    for name in ('v1-walk-before', 'v3-journal-03', 'v3-journal-04', 'v4-contact-red',
                 'v5-depth-red', 'v5-cues-red', 'pair-result-before'):
        original = evidence / f'vr-{name}.xml'
        failed = sorted(c.get('fullname') for c in ET.parse(original).iter('test-case') if c.get('result') == 'Failed')
        assert failed and set(failed) <= passed
        failures[original.name] = dict(sha256=sha(original), failedThenPassed=failed)
    resolved = len(set().union(*(entry['failedThenPassed'] for entry in failures.values())))
    assert resolved == 31
    editor_log = source.with_suffix('.log')
    test = 'Surlhwa.Tests.ActSevenContentTests.ActualRouteKeepsFourRecommendationsReachableAndFinalFailureStillLeavesMemory'
    assert all(f'{test}({quiet})' in passed for quiet in (False, True))
    fits = re.findall(r'^ACT7 actual-route slot (\d+) known/supplied fits: ([a-z0-9_,]+)$',
                      editor_log.read_text(encoding='utf-8-sig'), re.MULTILINE)
    counts = [(int(slot), len(set(ids.split(',')))) for slot, ids in fits]
    assert counts == [(43, 4), (44, 4), (45, 6), (46, 6)] * 2
    log = evidence / 'vr-tools-v6-archive.log'
    result = log.read_text(encoding='utf-8-sig')
    assert re.search(r'^Ran 184 tests in [\d.]+s\n\nOK$', result, flags=re.MULTILINE)
    return dict(editor=dict(file=source.name, sha256=sha(source), passed=len(passed), byAssembly=assemblies),
                tooling=dict(file=log.name, sha256=sha(log), passed=184), distinctPreviouslyFailing=resolved,
                method='Each failed test name below occurs with a passing result in the integrated Editor report. '
                       'These cases are included in the total. Raw XML and logs remain in the checkout.',
                recommendations=dict(test=test, histories=2, known=9, supplied=22, logSha256=sha(editor_log),
                                     fittingCounts={str(slot): n for slot, n in counts[:4]}),
                earlierReports=failures, alternateFinish=alternate_finish(evidence))


def manifest():
    info = read(validation / 'Manifests/build-visual-renewal.json')
    assert info['result'] == 'Succeeded' and info['warnings'] == info['errors'] == 0
    assert Path(info.pop('output')) == player and info['scene'] == 'Assets/Surlhwa/Scenes/Bar_Q1_Final.unity'
    source = validation / 'Evidence/vr-passage-b02-720-01'
    assert read(source / 'player-result.json')['status'] == 'PASS'
    meta = read(validation / 'Evidence/vr-route-b02-1080-02/performance-metadata.json')
    assert meta['finalized'] and meta['developmentBuild'] and meta['unityVersion'] == info['unity']
    files = read(source / 'inventory.json')['files']
    assert files == inventory(7, True, True), 'Build or project changed since the verified passage'
    runtime = {k[len(prefix):]: v for k, v in files.items()
               if k.startswith(prefix) and '_DoNotShip/' not in k and not k.endswith('.pdb')}
    assert runtime[player.name] == sha(player) and 'Noto-OFL.txt' in runtime
    data = 'SurlhwaVisualRenewal_Data/'
    assert data + 'level0' in runtime and data + 'level1' not in runtime
    edits = [k for k in files if k.endswith(('/ServiceEvaluation.cs', '/SliceInputAdapter.cs'))]
    assert len(edits) == 2
    return dict(build=info, buildGuid=meta['buildGuid'], development=meta['developmentBuild'],
                inputRun=source.name, inventorySha256=sha(source / 'inventory.json'),
                sceneSha256=files['Unity/' + info['scene']], localSourceSha256={k: files[k] for k in edits},
                launcherSha256=sha(launcher), runtimeBytes=sum((build / k).stat().st_size for k in runtime),
                omitted='Burst DoNotShip folder and debug symbols', runtimeSha256=runtime)


def package(out, info):
    assert info == read(identity) and regression_report() == read(regressions)
    assembly = 'SurlhwaVisualRenewal_Data/Managed/Surlhwa.Presentation.dll'
    assert read(review / 'native.json')['presentationSha256'] == info['runtimeSha256'][assembly]
    media = read(review / 'Motion/sources.json')
    for film in media['films']:
        assert sha(review / 'Motion' / film['file']) == film['sha256']
    for name, sound in media['auditions'].items():
        assert sha(review / 'Motion' / f'FootMatched-{name}.wav') == sound['sha256']
    assert sha(review / media['standalone']['file']) == media['standalone']['sha256']
    screens = read(review / 'Windows.json')
    assert len(screens) == 98
    for name, record in screens.items():
        assert sha(review / name) == record['webpSha256']
        assert sha(validation / 'Evidence' / record['run'] / record['image']) == record['pngSha256']
    for run in read(review / 'performance.json')['runs'][1:]:
        origin = validation / 'Evidence' / run['run']
        route = read(review / f"passage-{run['height']}.json")
        drinks = read(review / f"services-{run['height']}.json")
        assert route['run'] == drinks['run'] == origin.name
        assert drinks['saveSha256'] == route['sha256']['save/slot1/current.json']
        assert all(sha(origin / name) == digest for name, digest in route['sha256'].items())
        assert sha(origin / 'performance-summary.json') == run['sourceSummarySha256']
        assert sha(origin / 'inventory.json') == info['inventorySha256']
        assert read(origin / 'performance-metadata.json')['buildGuid'] == info['buildGuid']
        live = read(review / f"live-{run['height']}.json")
        assert live['build'] == info['buildGuid'] and live['inventorySha256'] == info['inventorySha256']
        assert live['summarySha256'] == sha(validation / 'Evidence' / live['run'] / 'performance-summary.json')
        previous = read(review / f"reference-{run['height']}.json")
        assert previous['pairedWith'] == run['run'] and previous['currentEvidenceSha256'] == sha(review / 'performance.json')
        earlier = previous['earlierPlayer']
        assert earlier['sourceSummarySha256'] == sha(validation / 'Evidence' / earlier['run'] / 'performance-summary.json')
        assert previous['sourceInventorySha256'] == sha(validation / 'Evidence' / earlier['run'] / 'inventory.json')
    files = {build / name: digest for name, digest in info['runtimeSha256'].items()}
    for p in [launcher, validation / 'review-visual-renewal.html', *sorted(review.rglob('*'))]:
        if not p.is_file():
            continue
        assert not p.is_symlink() and p.suffix in {'.cmd', '.html', '.json', '.md', '.csv', '.png', '.webp', '.mp4', '.wav'}
        files[p] = sha(p)
    assert review / 'REVIEW.md' in files and review / 'Motion/sources.json' in files
    names = {p.relative_to(validation).as_posix(): value for p, value in files.items()}
    assert len({n.casefold() for n in names}) == len(files)
    assert all('Profile' not in n and 'DoNotShip' not in n for n in names)
    with ZipFile(out, 'x', compression=ZIP_DEFLATED) as archive:
        for name in names:
            mode = ZIP_STORED if name.endswith(('.webp', '.png', '.mp4')) else ZIP_DEFLATED
            archive.write(validation / name, name, compress_type=mode)
    with ZipFile(out) as archive:
        assert archive.namelist() == list(names)
        for name, digest in names.items():
            with archive.open(name) as stream:
                assert hashlib.file_digest(stream, 'sha256').hexdigest() == digest, name
    print(out.name, len(names), 'verified files, bytes', out.stat().st_size, 'SHA256', sha(out))


if __name__ == '__main__':
    if not __debug__ or len(sys.argv) != 2 or sys.argv[1] not in ('--identify', '--zip'):
        sys.exit('Use python -B package_windows.py --identify or --zip')
    checked = manifest()
    if sys.argv[1] == '--identify':
        regressions.write_text(json.dumps(regression_report(), indent=2) + '\n', encoding='utf-8', newline='\n')
        identity.write_text(json.dumps(checked, indent=2) + '\n', encoding='utf-8', newline='\n')
        print(len(checked['runtimeSha256']), 'runtime files, bytes', checked['runtimeBytes'])
    else:
        package(build.parent / 'SURLHWA-Visual-Renewal-Windows.zip', checked)
