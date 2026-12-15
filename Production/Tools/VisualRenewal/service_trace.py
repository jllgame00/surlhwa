"""Check the liquid and method evidence independently of frame-by-frame gesture equality."""
from collections import Counter
from decimal import Decimal
import json
from pathlib import Path
import sys

from compare_campaign import ROOT, read, reference, sha, verify


def amounts(row):
    return {k: Decimal(str(v)) for k, v in row.items()}


def service(record, recipe, tuning):
    snap = record['snapshot']
    final = amounts(snap['amounts'])
    expected = {a['ingredientId']: Decimal(str(a['ml'])) for a in recipe['amounts']}
    assert final.keys() == expected.keys()
    error = max(abs(final[k] - expected[k]) for k in final)
    assert error <= Decimal(str(tuning['recognition']['ingredientMl'])), (recipe['id'], error)
    actions = []
    sources, served = Counter(), Counter()
    for i, event in enumerate(snap['trace'], 1):
        parts = amounts(event['components'])
        assert i == event['sequence'] and event['spilledMl'] == 0
        assert sum(parts.values()) == Decimal(str(event['acceptedMl']))
        kind, source, target = event['kind'], event['source'], event['target']
        if kind in ('Pour', 'Splash', 'Dash'):
            assert list(parts) == [source]
            sources.update(parts)
        if target == 'Serving':
            served.update(parts)
        # A held pour may be divided into consecutive measured portions.
        action = kind, source, target
        if kind not in ('Pour', 'Splash') or not actions or actions[-1] != action:
            actions.append(action)
    assert dict(sources) == dict(served) == final, (recipe['id'], sources, served, final)
    shake = snap['shake']
    method = recipe['method']
    assert bool(shake) == (method == 'shake')
    if shake:
        t = tuning['shake']
        n, stable = shake['reversals'], shake['stableReversals']
        assert shake['revision'] == t['revision'] and t['qualityReversals'] <= n and 0 <= stable <= n
        assert stable / n >= t['stableFraction'] and shake['howGood'] and shake['qualityGood']
        assert amounts(shake['amounts']) == {k: v for k, v in final.items() if k != recipe['lateIngredient']}
    if method == 'stir':
        t = tuning['technique']
        assert snap['stirDegrees'] >= t['qualityDegrees'] and t['stableFraction'] <= snap['stableFraction'] <= 1
        assert snap['stirHowGood'] and snap['stirQualityGood']
    if method == 'float':
        assert snap['floatRevision'] == tuning['float']['revision']
        assert all(layer['lowerBoundaryGood'] for layer in snap['layers'])
        assert [amounts(layer['amounts']) for layer in snap['layers']] == [{k: final[k]} for k in recipe['layerOrder']]
    return actions, float(error), [n, stable] if shake else None


def audit(folder):
    failures = verify(folder, 7, True, True)
    if failures:
        raise SystemExit('\n'.join(failures))
    config = read(ROOT / 'Content/Campaign/act7.json')
    recipes = {r['id']: r for r in config['recipes']}
    target = 'save/slot1/current.json'
    old = read(reference / target)['payload']['services']
    new = read(folder / target)['payload']['services']
    assert len(new) == 47
    variants, worst, commands = [], 0, 0
    for slot, (a, b) in enumerate(zip(old, new, strict=True)):
        assert a['outcome'] == b['outcome'] and a['discovered'] == b['discovered'], slot
        recipe = recipes[a['outcome']['recipeId']]
        actions, _, gestures = service(a, recipe, config['tuning'])
        observed, deviation, measured = service(b, recipe, config['tuning'])
        assert observed == actions, slot
        commands += len(observed)
        worst = max(worst, deviation)
        if gestures != measured:
            variants.append(dict(slot=slot, recipe=recipe['id'], archive=gestures, measured=measured))
    return dict(run=folder.name, reference=reference.name, services=len(new),
                traceEvents=sum(len(s['snapshot']['trace']) for s in new),
                orderedActions=commands, worstIngredientErrorMl=worst, spillageMl=0,
                matched='Each input and serving component equals its published amount. Ordered actions coalesce '
                        'adjacent portions of the same pour or splash. Recognition, preparation, quality, fit and discoveries match.',
                shakeCounters='[reversals, stable reversals]. Counts are preserved separately from the outcome.',
                shakeTuning=config['tuning']['shake'], differentShakeCounters=variants, saveSha256=sha(folder / target))


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without -O for evidence assertions')
    result = audit(Path(sys.argv[1]).resolve())
    Path(sys.argv[2]).write_text(json.dumps(result, indent=2) + '\n', encoding='utf-8')
    print(result['run'], result['traceEvents'], 'events, counter differences', result['differentShakeCounters'])
