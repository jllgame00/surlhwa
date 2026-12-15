"""Compare a complete renewed Windows passage with the archived final performance passage."""
from collections import Counter
import json
from pathlib import Path
import re
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from verify_campaign_proof import ROOT, lines, read, sha, verify


reference = ROOT / 'Validation/Evidence/rc-performance-1080-20261121-01'
volume = re.compile(r'(.* → .*   \|   지거 0   혼합 0   셰이커 0   서빙 )(\d+(?:\.\d{1,2})?) ml')


def captures(folder, services):
    rows = lines(folder / 'captures.jsonl')
    prepared = []
    rounding = []
    for r in rows:
        # Unity enumerates renderers in different orders. Preserve each actor and its binding together.
        r['actors'] = sorted(zip(r.pop('visibleActors'), r.pop('actorBindingIds'), strict=True))
        text = r['visibleText'] = [line for line in r['visibleText'] if line != '']
        if r['label'].startswith('prepared-'):
            slot = r['slot']
            prepared.append(slot)
            [(i, match)] = [(i, m) for i, line in enumerate(text) if (m := volume.fullmatch(line))]
            amount = sum(services[slot]['snapshot']['amounts'].values())
            rounding.append(abs(amount - float(match[2])))
            assert rounding[-1] <= .005001, (r['label'], amount, match[2])
            text[i] = match[1] + '{measured} ml'
    assert prepared == list(range(47)) and len(rows) == 376
    return rows, max(rounding)


def passage(folder):
    save = read(folder / 'save/slot1/current.json')
    save.pop('payloadSha256')
    run = save.pop('runId')
    save = json.loads(json.dumps(save).replace(run, '{run}'))
    payload = save['payload']
    rows, error = captures(folder, payload['services'])
    amounts = []
    for service in payload['services']:
        snap = service['snapshot']
        amounts.append(snap['amounts'])
        # Frame integration changes quantities and gesture samples. Compare identities and outcomes.
        for key in ('attemptId', 'trace', 'stirDegrees', 'stableFraction'):
            del snap[key]
        for vessel in [snap, *snap['layers'], *([snap['shake']] if snap['shake'] else [])]:
            vessel['amounts'] = sorted(vessel['amounts'])
    checkpoints = lines(folder / 'checkpoints.jsonl')
    for point in checkpoints:
        for name in ('currentHash', 'previousHash'):
            point[name] = bool(point[name])
    return save, rows, checkpoints, amounts, error


def compare(folder):
    old, before, original, control, _ = passage(reference)
    new, after, published, amounts, error = passage(folder)
    for a, b in zip(before, after, strict=True):
        assert a == b, (a['label'], [key for key in a if a[key] != b[key]])
    assert published == original and len(published) == 279
    # This comparison is intentionally strict, even for the integer Shake counters.
    # service_trace.py checks actual ordered transfers and the authored quality bounds independently.
    for slot, (a, b) in enumerate(zip(old['payload']['services'], new['payload']['services'], strict=True)):
        assert a == b, (slot, [k for k in a if a[k] != b[k]], a['snapshot']['shake'], b['snapshot']['shake'])
    for key in new['payload']:
        assert old['payload'][key] == new['payload'][key], key
    assert old == new
    p = new['payload']
    nights = {e['id']: e['night'] for e in read(ROOT / 'Content/Campaign/act7.json')['encounters']}
    route = Counter(nights[e] for e in p['selectedEncounters'])
    assert len(route) == 20 and len(p['consumedLines']) == 325 and p['phase'] == 'Complete'
    deltas = [abs(a[k] - b[k]) for a, b in zip(amounts, control, strict=True) for k in a]
    report = read(folder / 'player-result.json')
    feedback = [f"visible service feedback Result {i}" for i in range(47)]
    feedback.extend(f"visible service feedback Discovery {i}" for i, s in enumerate(p['services']) if s['discovered'])
    assert all(report['checks'].count(label) == 1 for label in feedback)
    return dict(run=folder.name, reference=reference.name, input=report['tier'],
                height=read(folder / 'expected-run.json')['height'], checks=len(report['checks']),
                captures=len(after), nonemptyTextFields=sum(len(r['visibleText']) for r in after),
                preparedReadouts=len(amounts), serviceFeedbackChecks=len(feedback), maxReadoutRoundingMl=round(error, 8),
                maxSingleIngredientDeltaFromReferenceMl=round(max(deltas), 8),
                passagesByNight=route, consumedLines=len(p['consumedLines']),
                knowledgeReceipts=len(p['knownReceipts']), memories=[m['id'] for m in p['memories']],
                services=Counter(s['outcome']['recipeId'] for s in p['services']),
                methods=Counter(r['label'].split('-')[-1] for r in after if r['label'].startswith('prepared-')),
                departures=len(p['completedOccurrences']), saveSequence=new['sequence'],
                checkpoints=len(published), checkpointGenerations=sum(1 + r['previousHash'] for r in published),
                matching='Capture fields, paired actor bindings, nonempty text in order, checkpoints, route, '
                         'facts, receipts, outcomes and preparation identities. Serving ml checked against each save.',
                sha256={f: sha(folder / f) for f in ('captures.jsonl', 'player-result.json', 'checkpoints.jsonl',
                                                    'save/slot1/current.json', 'inventory.json')})


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without -O for evidence assertions')
    path = Path(sys.argv[1]).resolve()
    failures = verify(path, 7, True, True)
    if failures:
        raise SystemExit('\n'.join(failures))
    evidence = compare(path)
    Path(sys.argv[2]).write_text(json.dumps(evidence, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(path.name, evidence['captures'], 'matched captures,', evidence['nonemptyTextFields'], 'nonempty fields.')
