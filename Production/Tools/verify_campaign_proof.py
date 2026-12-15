"""Current cumulative-campaign evidence validation; no native-input claim."""
import argparse
import re
import json
from pathlib import Path
import struct

from verify_act2_proof import read, lines, sha, validate_authored_text, validate_completed_continue

ROOT=Path(__file__).resolve().parents[1]
PROFILES={
    'through_act_02':dict(act=2,slots=25,known=7,memories=2,prefix='act2',scene='Bar_Q1_Act2'),
    'through_act_03':dict(act=3,slots=29,known=7,memories=3,prefix='act3',scene='Bar_Q1_Act3'),
    'through_act_04':dict(act=4,slots=33,known=8,memories=4,prefix='act4',scene='Bar_Q1_Act4'),
    'through_act_05':dict(act=5,slots=37,known=8,memories=5,prefix='act5',scene='Bar_Q1_Act5'),
    'through_act_06':dict(act=6,slots=43,known=9,memories=6,prefix='act6',scene='Bar_Q1_Act6'),
    'through_act_07':dict(act=7,slots=47,known=9,memories=7,prefix='act7',scene='Bar_Q1_Act7')}
ENDING_PHASES=('EndingReady','EndingEntered','EndingReading','Complete')
FINAL_RECIPES=('recipe_test_stir','recipe_manhattan','recipe_dry_martini','recipe_negroni','recipe_gin_fizz','recipe_manwol','recipe_hanky_panky','recipe_french_75','recipe_last_word')


def profile_for_act(act):
    return PROFILES[f'through_act_{act:02}']


def final_known_card(recipe,content):
    """Project shipped recipe truth into the selected Known page's text contract."""
    names={i['id']:i['label'] for i in content['ingredients']}
    name=next(c['name'] for c in content['cocktails'] if c['id']==recipe['cocktailId'])
    card=[name,'만들어 본 기록    ·    '+recipe['method'].capitalize(),'재료와 양']
    for amount in recipe['amounts']:
        card.extend((names[amount['ingredientId']],format(amount['ml'],'.2f').rstrip('0').rstrip('.')+' ml'+(' · Dash' if amount['ingredientId']==recipe['dashIngredient'] else '')))
    method=recipe['method'];late=recipe['lateIngredient']
    if method=='stir':preparation='혼합 잔에 얼음 · 재료를 담은 뒤 원을 그리며 젓기\n서빙 잔에 거르기'
    elif method=='build':preparation='서빙 잔에 얼음과 재료 · 가볍게 젓기'
    elif method=='float':preparation=' → '.join(names[i] for i in recipe['layerOrder'])+'\n각 재료를 낮게, 천천히 층으로 쌓기'
    elif not late:preparation='재료와 얼음을 셰이커에\n뚜껑을 닫고 흔들기 · 열어서 U로 거르기'
    else:
        preparation=names[late]+' 제외 · 나머지 재료와 얼음을 셰이커에\n뚜껑을 닫고 흔들기 · '
        preparation+=('열어서 U로 거르기\n'+names[late]+' · 마지막에 양을 재어 따르고 G로 가볍게 젓기' if 'late_measured_pour' in recipe['preparation'] else '열어 잔에 옮기기\n'+names[late]+' · 마지막에 Splash')
    glass={'old_fashioned':'올드 패션드 잔','cocktail':'칵테일 잔','tumbler':'텀블러 잔','flute':'플루트 잔'}[recipe['glassware']]
    if recipe['requiredGarnish']:
        garnish={'cherry':'체리','orange_slice':'오렌지 슬라이스','orange_zest':'오렌지 제스트'}[recipe['requiredGarnish']]+' · '+('잔 안' if recipe['garnishPosition']=='in_glass' else '잔 가장자리')
    else:garnish='가니시 생략 가능' if recipe['optionalGarnish'] else '가니시 없음'
    return card+['준비',preparation,'마무리 · '+glass+' · '+('서빙 얼음' if method=='build' else '서빙 얼음 없음')+'\n'+garnish]


def validate_final_reading(report,captures,known_before_services=None,content=None):
    errors=[];by_label={}
    content=content if content is not None else read(ROOT/'Content/Campaign/act7.json')
    known_cards={r['id']:final_known_card(r,content) for r in content['recipes']}
    for capture in captures:by_label.setdefault(capture['label'],[]).append(capture)
    def preferences(c,setting):
        return c.get('largeText') is bool(setting&1) and c.get('highContrast') is bool(setting&2)
    for setting in range(4):
        labels=[f'p09-{kind}-{setting}' for kind in ('settings','guide','coda')]+[f'p09-known-{setting}-{recipe}' for recipe in FINAL_RECIPES]
        for label in labels:
            rows=by_label.get(label,[])
            if len(rows)!=1:errors.append('Missing or duplicate final reading capture: '+label)
            elif rows[0].get('phase')!='Complete' or rows[0].get('known')!=9 or not preferences(rows[0],setting):
                errors.append('Invalid final reading state: '+label)
            if len(rows)==1 and label.startswith('p09-known-') and rows[0].get('recipeCardText')!=known_cards.get(label.split('-',3)[3]):
                errors.append('Wrong final Known recipe detail: '+label)
    def detail(prefix,slot,phase,card):
        for setting in range(4):
            label=prefix+'-'+str(setting);rows=by_label.get(label,[])
            if len(rows)!=1 or card is None or rows[0].get('slot')!=slot or rows[0].get('phase')!=phase or not preferences(rows[0],setting) or rows[0].get('recipeCardText')!=card:
                errors.append('Missing or invalid final detail capture: '+label)
    def empty_card(method):
        return ['이름을 기다리는 한 잔','대화 속에서 들은 단서    ·    '+method,'재료와 양','아직 적어 둔 재료가 없습니다.','준비','준비 순서는 아직 듣지 못했습니다.']
    if report.get('startSlot')==0 and report.get('startDepartures')==0 and not report.get('fixture','').startswith('continue'):
        detail('p09-unknown-detail',0,'Welcome',empty_card('제조법 미상'))
    visited=report.get('visitedSlots',[])
    # The published Brewing checkpoint has already consumed Request. A Continue
    # from it serves slot 0 but cannot revisit its earlier method-only reading.
    if 0 in visited and (report.get('startSlot'),report.get('startPhase'))!=(0,'Brewing'):
        detail('p09-method-only-clue',0,'Request',empty_card('Stir'))
    for slot,recipe,prefix,base,title,glass in (
        (29,'recipe_french_75','p09-french-partial','codex-french-clues','프렌치 75','플루트 잔'),
        (40,'recipe_last_word','p09-last-word-partial','codex-last-word-clues','라스트 워드','칵테일 잔')):
        if slot not in visited or recipe in (known_before_services or {}).get(slot,{}):continue
        rows=by_label.get(base,[]);c=rows[0] if len(rows)==1 else {};card=c.get('recipeCardText',[])
        valid=c.get('slot')==slot and c.get('phase')=='Brewing' and card[:2]==[title,'대화 속에서 들은 단서    ·    Shake'] and {'재료와 양','준비'}<=set(card) and not any(glass in line for line in card)
        detail(prefix,slot,'Brewing',card if valid else None)
    return errors


def validate_records(report,captures,checkpoints,expected_supply=None,known_before_services=None,content=None):
    errors=[]
    def require(condition,message):
        if not condition: errors.append(message)
    profile=PROFILES.get(report.get('scope'))
    if profile is None: return ['Unsupported campaign evidence scope']
    total=profile['slots'];prefix=profile['prefix']
    require(report.get('status')=='PASS' and not report.get('errors'),'Player did not pass')
    final_candidate=report.get('finalCandidate',False)
    require(not final_candidate or profile['act']==7,'Final presentation requires complete ACT7 scope')
    require(report.get('scene')==('Bar_Q1_Final' if final_candidate else profile['scene']),'Wrong campaign scene')
    require('Simulated production InputSystem' in report.get('tier','') and 'NOT native OS input' in report.get('tier',''),'Evidence tier must exclude native OS input')
    require(report.get('departures')==total and report.get('known')==profile['known'] and report.get('memories')==profile['memories'],'Campaign completion counts are incomplete')
    require(report.get('services')==report.get('expectedServices') and report.get('services',0)>=total,'Wrong actual service count')
    require(not any(c.get('overflow') for c in captures),'Text overflow')
    require(not any(c.get('invalidRenderers') for c in captures),'Visible asset/material failure')
    if final_candidate:errors.extend(validate_final_reading(report,captures,known_before_services,content))
    names=[c['name'] for c in checkpoints]
    require(len(names)==len(set(names)),'Duplicate checkpoint name')
    require(prefix+'-complete' in names,'Missing completed checkpoint')
    require(any(c['label']=='earned-memory' and c['phase']=='Complete' for c in captures),'Missing earned memory capture')
    for c in checkpoints: require(len(c.get('currentHash',''))==64,'Missing published generation: '+c['name'])
    for slot in report.get('visitedSlots',[]):
        if slot>=17:
            for stage in ('before-service','after-service','after-departure'):
                require(f'{stage}-{slot}' in names,f'Missing {stage} checkpoint at slot {slot}')
    if report.get('startPhase')!='Complete' and not (profile['act']==7 and report.get('startPhase') in ENDING_PHASES):
        for slot in range(max(17,report.get('startDepartures',0)),total):
            require(f'after-departure-{slot}' in names,f'Missing natural departure checkpoint at slot {slot}')
        for slot in range(max(17,report.get('startSlot',0)),total):
            for phase in ('Intro','Farewell'):
                if slot==report.get('startSlot') and ((phase=='Intro' and report.get('startPhase') not in ('Welcome','NightIntro','NightEnd','Arriving','Intro')) or (phase=='Farewell' and report.get('startPhase')=='Departing')):
                    continue
                require(any(c['slot']==slot and c['phase']==phase and c.get('textId') for c in captures),f'Missing authored {phase} at slot {slot}')
    if report.get('deliberateFailure'):
        require(report.get('retryObserved') and {'failed-service-21','hanky-retry'}<=set(names),'Missing required Hanky failure/retry')
    if profile['act']>=3:
        final=next((c for c in captures if c['label']=='earned-memory'),{})
        require(final.get('windmillVisible') and final.get('memories')==profile['memories'],'Missing final windmill memory visibility')
        if report.get('startDepartures',0)<28:
            memory=next((c for c in captures if c['label']=='act3-earned-memory-after-27'),{})
            require(memory.get('slot')==28 and memory.get('phase') in ('Arriving','NightEnd','NightIntro') and memory.get('departures')==28 and memory.get('memories')==3 and memory.get('windmillVisible'),'Missing immediate MEM-03 after Quixote departure')
            # Inherited failed attempts can make services exceed departures, so bind the
            # intermediate count to the final total minus exactly the ordinary service.
            if profile['act']==3: require(memory.get('services')==report.get('services',0)-1,'MEM-03 capture occurred after final ordinary service')
    if profile['act']>=4:
        require(final.get('hamletVisible'),'Missing final Hamlet memory visibility')
        if profile['act']<=5 and 29 in report.get('visitedSlots',[]):
            supplied=set(report.get('suppliedIngredients',[]))
            if expected_supply is not None: require(supplied==set(expected_supply),'Reported physical supply differs from loaded content')
            pages=[c for c in captures if c['label'].startswith('act4-shelf-page-')]
            require(bool(supplied) and supplied==set(report.get('shelfSelections',[])),'Not every supplied ingredient was selected through visible controls')
            require(len(pages)>=2 and supplied=={i for c in pages for i in c.get('visibleIngredients',[])},'Missing visible physical shelf page coverage')
        if report.get('frenchFailure'):
            require(report.get('frenchRetryObserved') and 'failed-service-29' in names,'Missing actual French failure/retry')
        if report.get('frenchRetryObserved'):
            require({'french-retry','french-retry-read'}<=set(names) and any(c['phase']=='Retry' and c.get('textId')=='text_rc1_0039' for c in captures),'Missing authored French retry reading')
    if profile['act']>=5:
        require(final.get('faustVisible'),'Missing final Faust memory visibility')
    if profile['act']==5:
        # A report cannot omit services to opt out of their evidence checks.
        # ACT5 recommendations accept one service; a post-service reload resumes
        # its reading/departure without serving that already committed cup again.
        after_service=report.get('startPhase') in ('Reaction','Result','Discovery','Farewell','Departing')
        first=max(33,report.get('startSlot',0)+(1 if after_service else 0))
        expected=[] if report.get('startPhase')=='Complete' else list(range(first,total))
        require(sorted(x for x in report.get('visitedSlots',[]) if x>=33)==expected,'Reported ACT 5 service visits do not match the resumed phase')
    if profile['act']>=6:
        require(final.get('simCheongVisible'),'Missing final SimCheong memory visibility')
        if report.get('startDepartures',0)<42:
            memory=next((c for c in captures if c['label']=='act6-earned-memory-after-41'),{})
            require(memory.get('slot')==42 and memory.get('phase') in ('Arriving','NightEnd','NightIntro') and memory.get('departures')==42 and memory.get('memories')==6 and memory.get('simCheongVisible'),'Missing immediate MEM-06 after SimCheong departure')
            require(memory.get('services')==report.get('services',0)-(total-42),'MEM-06 capture occurred after a later service')
        if 40 in report.get('visitedSlots',[]):
            supplied=set(report.get('suppliedIngredients',[]));pages=[c for c in captures if c['label'].startswith('act6-shelf-page-')]
            if expected_supply is not None: require(supplied==set(expected_supply),'Reported physical supply differs from loaded content')
            require(bool(supplied) and supplied==set(report.get('shelfSelections',[])),'Not every supplied ACT 6 ingredient was selected through visible controls')
            require(len(pages)>=2 and supplied=={i for c in pages for i in c.get('visibleIngredients',[])},'Missing ACT 6 physical shelf page coverage')
        if report.get('lastWordFailure'):require(report.get('lastWordRetryObserved') and 'failed-service-40' in names,'Missing actual Last Word failure/retry')
        if report.get('lastWordRetryObserved'):
            require({'last-word-retry','last-word-retry-read'}<=set(names) and any(c['phase']=='Retry' and c.get('textId')=='text_rc1_0059' for c in captures),'Missing authored Last Word retry reading')
    if profile['act']==7:
        require(final.get('odysseusVisible'),'Missing final Odysseus memory visibility')
        for c in captures:
            if c.get('phase') in ENDING_PHASES:
                require(c.get('odysseusVisible') and c.get('departures')==47 and c.get('memories')==7,'Ending appeared before all departures and visible MEM-07: '+c['label'])
                require(set(c.get('visibleActors',[]))<={'guest_bartender'},'Departed guest is visible during ending: '+c['label'])
            elif c.get('departures',0)<47:
                require(not c.get('odysseusVisible'),'MEM-07 appeared before earned departure: '+c['label'])
    return errors


def inherited_service_evidence(payload,source_payload,slot):
    before=[s for s in (source_payload or {}).get('services',[]) if s.get('occurrenceId','').endswith(':'+str(slot))]
    after=[s for s in payload.get('services',[]) if s.get('occurrenceId','').endswith(':'+str(slot))]
    preserved=len(before)==1 and before==after
    return dict(servicePresent=bool(before),servicePreserved=preserved,
                mismatchPreserved=preserved and before[0]['outcome'].get('fits') is False)


def inherited_quixote_evidence(payload,source_payload):
    return inherited_service_evidence(payload,source_payload,27)


def validate_french_snapshot(snapshot):
    amounts=snapshot.get('amounts',{});expected={'gin':30,'fresh_lemon_juice':15,'simple_syrup':15,'champagne':60}
    trace=snapshot.get('trace',[]);shake=snapshot.get('shake') or {}
    strains=[i for i,t in enumerate(trace) if t.get('kind')=='Strain' and t.get('source')=='shaker' and t.get('target')=='Serving' and t.get('acceptedMl',0)>0]
    pours=[i for i,t in enumerate(trace) if t.get('kind')=='Pour' and t.get('target')=='Serving' and t.get('components',{}).get('champagne',0)>0]
    gentle=[i for i,t in enumerate(trace) if t.get('kind')=='GentleStir' and t.get('target')=='Serving']
    return (set(amounts)==set(expected) and all(abs(amounts[k]-ml)<.25 for k,ml in expected.items()) and
            not snapshot.get('hasIce') and snapshot.get('garnish') is None and shake.get('howGood') and shake.get('qualityGood') and
            set(shake.get('amounts',{}))==set(expected)-{'champagne'} and
            bool(strains and pours and gentle) and max(strains)<min(pours) and max(pours)<max(gentle) and
            abs(sum(trace[i]['components']['champagne'] for i in pours)-60)<.25)


def validate_act4_progress(payload,report,source_payload=None):
    errors=[]
    def require(condition,message):
        if not condition: errors.append(message)
    services=payload.get('services',[]);completed=payload.get('completedOccurrences',[]);memories=payload.get('memories',[])
    require(payload.get('phase')=='Complete' and len(completed)==33 and len(set(completed))==33,'Incomplete ACT 4 departures')
    require(len(payload.get('knownReceipts',{}))==8 and len(memories)==4,'Wrong ACT 4 knowledge/memory count')
    memory=[m for m in memories if m.get('id')=='mem_04']
    require(len(memory)==1 and memory[0].get('variant')=='stage_skull_shadow' and memory[0].get('occurrenceId','').endswith(':32') and memory[0].get('occurrenceId') in completed,'MEM-04 not earned by Hamlet natural departure')
    inherited=(source_payload or {}).get('services',[])
    require(services[:len(inherited)]==inherited,'Inherited service history changed during Continue')
    french=[s for s in services if s.get('occurrenceId','').endswith(':29')]
    successful=[s for s in french if s['outcome'].get('preparation')=='Good' and s['outcome'].get('qualityGood')]
    failures=[s for s in french if s not in successful]
    require(len(successful)==1 and successful[0].get('discovered') is True and successful[0]['outcome'].get('fits') is True and successful[0]['outcome'].get('recipeId')=='recipe_french_75','French discovery must follow one successful actual service')
    require(all(s.get('discovered') is False and s['outcome'].get('recipeId')=='recipe_french_75' and not any(t.get('kind')=='GentleStir' for t in s.get('snapshot',{}).get('trace',[])) for s in failures),'Failed French finish granted discovery or did not omit GentleStir')
    if failures:
        require(any(x.endswith(':29:Retry:0:text_rc1_0039') for x in payload.get('consumedLines',[])),'Failed French discovery lacks consumed authored retry reading')
    if report.get('frenchFailure'): require(bool(failures),'Missing actual failed French service')
    for s in services:
        if s['outcome'].get('recipeId')=='recipe_french_75' and s['outcome'].get('preparation')=='Good':
            require(validate_french_snapshot(s.get('snapshot',{})),'French service lacks actual Shaker Strain / measured Champagne / fresh GentleStir')
    hamlet=[s for s in services if s.get('occurrenceId','').endswith(':32')]
    require(len(hamlet)==1,'Final Hamlet must have one service and no retry')
    recipes={30:'recipe_dry_martini',31:'recipe_dry_martini',32:'recipe_french_75' if report.get('hamletMismatchObserved') else 'recipe_dry_martini'}
    for slot in report.get('visitedSlots',[]):
        if slot not in recipes:continue
        rows=[s for s in services if s.get('occurrenceId','').endswith(':'+str(slot))]
        require(len(rows)==1 and rows[0]['outcome'].get('recipeId')==recipes[slot] and rows[0]['outcome'].get('preparation')=='Good' and rows[0]['outcome'].get('qualityGood') and rows[0]['outcome'].get('fits') is not(slot==32 and report.get('hamletMismatchObserved',False)),f'Missing actual ACT 4 service at slot {slot}')
    if report.get('hamletMismatchObserved'):
        require(len(hamlet)==1 and hamlet[0]['outcome'].get('recipeId')=='recipe_french_75' and hamlet[0]['outcome'].get('fits') is False,'Missing actual Hamlet mismatch')
    return errors


def validate_act5_progress(payload,report,source_payload=None):
    errors=[]
    def require(condition,message):
        if not condition: errors.append(message)
    services=payload.get('services',[]);completed=payload.get('completedOccurrences',[]);memories=payload.get('memories',[])
    require(payload.get('phase')=='Complete' and len(completed)==37 and len(set(completed))==37,'Incomplete ACT 5 departures')
    require(len(payload.get('knownReceipts',{}))==8 and len(memories)==5,'Wrong ACT 5 knowledge/memory count')
    memory=[m for m in memories if m.get('id')=='mem_05']
    require(len(memory)==1 and memory[0].get('variant')=='faint_circle_broken_glass_red_light' and memory[0].get('occurrenceId','').endswith(':36') and memory[0].get('occurrenceId') in completed,'MEM-05 not earned by Faust natural departure')
    inherited=(source_payload or {}).get('services',[])
    require(services[:len(inherited)]==inherited,'Inherited service history changed during Continue')
    for s in services:
        if s['outcome'].get('recipeId')=='recipe_french_75' and s['outcome'].get('preparation')=='Good':
            require(validate_french_snapshot(s.get('snapshot',{})),'French service lacks actual Shaker Strain / measured Champagne / fresh GentleStir')
    recipes={33:'recipe_dry_martini',34:'recipe_gin_fizz',35:'recipe_manhattan',36:'recipe_french_75' if report.get('faustMismatchObserved') else 'recipe_negroni'}
    for slot in range(33,37):
        rows=[s for s in services if s.get('occurrenceId','').endswith(':'+str(slot))]
        require(len(rows)==1 and rows[0].get('discovered') is not True,'ACT 5 visit must have one service without a new discovery: '+str(slot))
        if any(s.get('occurrenceId','').endswith(':'+str(slot)) for s in inherited): continue
        mismatch=slot==36 and report.get('faustMismatchObserved',False)
        require(len(rows)==1 and rows[0]['outcome'].get('recipeId')==recipes[slot] and rows[0]['outcome'].get('preparation')=='Good' and rows[0]['outcome'].get('qualityGood') is True and rows[0]['outcome'].get('fits') is (not mismatch),f'Missing actual ACT 5 service at slot {slot}')
    if report.get('faustMismatchObserved'):
        final=[s for s in services if s.get('occurrenceId','').endswith(':36')]
        require(len(final)==1 and final[0]['outcome'].get('recipeId')=='recipe_french_75' and final[0]['outcome'].get('fits') is False,'Missing actual Faust mismatch')
    return errors


def validate_last_word_snapshot(snapshot,finish='Strain'):
    if finish not in ('Strain','PourFromContainer'):return False
    keys={'gin','green_chartreuse','maraschino_luxardo','fresh_lime_juice'};amounts=snapshot.get('amounts',{});shake=snapshot.get('shake') or {}
    transfers=[t for t in snapshot.get('trace',[]) if t.get('target')=='Serving' and t.get('acceptedMl',0)>0]
    return (set(amounts)==keys and all(abs(amounts[k]-22.5)<.25 for k in keys) and snapshot.get('hasIce') is False and snapshot.get('garnish') is None and
            shake.get('howGood') is True and shake.get('qualityGood') is True and set(shake.get('amounts',{}))==keys and
            all(abs(shake['amounts'][k]-amounts[k])<.25 for k in keys) and bool(transfers) and
            all(t.get('kind')==finish and t.get('source')=='shaker' for t in transfers) and
            abs(sum(t['acceptedMl'] for t in transfers)-sum(amounts.values()))<.25 and
            all(abs(sum(t.get('components',{}).get(k,0) for t in transfers)-amounts[k])<.25 for k in keys))


def validate_last_word_retry(capture,authored):
    errors=validate_authored_text(capture,authored)
    if capture.get('textId')!='text_rc1_0059':errors.append('Wrong authored Last Word retry text')
    return errors


def validate_last_word_card(capture,content,state):
    text='\n'.join(capture.get('recipeCardText',[]));errors=[]
    def require(condition,message):
        if not condition:errors.append(message+': '+capture['label'])
    recipe=next(r for r in content['recipes'] if r['id']=='recipe_last_word')
    name=next(c['name'] for c in content['cocktails'] if c['id']==recipe['cocktailId'])
    labels={i['id']:i['label'] for i in content['ingredients']}
    ingredients=[labels[a['ingredientId']] for a in recipe['amounts']]
    if state!='known':require('칵테일 잔' not in text,'Untaught Last Word glassware leaked before Known')
    if state=='unknown':
        require(all(x in text for x in ('이름을 기다리는 한 잔','제조법 미상','아직 적어 둔 재료가 없습니다.','준비 순서는 아직 듣지 못했습니다.')),'Missing Unknown Last Word card')
        require(not any(x in text for x in [name,'22.5','Shake','거르기']+ingredients),'Unknown Last Word information leaked')
    else:
        require(name in text and all(x in text for x in ingredients) and text.count('22.5 ml')==4,'Last Word names/amounts not rendered')
        require(('만들어 본 기록' if state=='known' else '대화 속에서 들은 단서') in text,'Wrong Last Word knowledge label')
        require(all(x in text for x in ('Shake','U로 거르기','서빙 얼음 없음','가니시 없음')) and 'Splash' not in text,'Wrong Last Word preparation rendering')
    return errors


def validate_act6_learning_captures(payload,captures,report,content,source_payload=None):
    errors=[]
    def require(condition,message):
        if not condition:errors.append(message)
    inherited=(source_payload or {}).get('services',[])
    new_slots={int(s['occurrenceId'].rsplit(':',1)[1]) for s in payload.get('services',[])[len(inherited):]}
    selected=payload.get('selectedEncounters',[]);early=len(selected)>40 and selected[40]=='enc_rc1_41_known'
    expected=[]
    if early and 39 in new_slots:expected += [('codex-last-word-unknown','unknown',39,'Brewing',8),('codex-last-word-early-known','known',39,'Reaction',9)]
    if 40 in new_slots:expected += [('codex-last-word-fallback-known' if early else 'codex-last-word-clues','known' if early else 'partial',40,'Brewing',9 if early else 8)]
    for label,state,slot,phase,known in expected:
        capture=next((c for c in captures if c['label']==label),None)
        require(capture is not None,'Missing Last Word learning capture: '+label)
        if capture is not None:
            require(capture.get('slot')==slot and capture.get('phase')==phase and capture.get('known')==known,'Wrong Last Word learning capture boundary: '+label)
            errors.extend(validate_last_word_card(capture,content,state))
    if early and 39 in new_slots or 40 in new_slots:
        supplied=set(content['supply']);pages=[c for c in captures if c['label'].startswith('act6-shelf-page-')]
        require(set(report.get('suppliedIngredients',[]))==supplied==set(report.get('shelfSelections',[])),'Last Word physical supply was not fully selected')
        require(supplied=={i for c in pages for i in c.get('visibleIngredients',[])},'Last Word physical supply lacks visible page coverage')
        if early and 39 in new_slots:
            before_discovery=[c for c in pages if c.get('slot')==39 and c.get('phase')=='Brewing']
            require(supplied=={i for c in before_discovery for i in c.get('visibleIngredients',[])},'All early Last Word supply must be shown before discovery')
    return errors


def validate_act6_progress(payload,report,source_payload=None):
    errors=[]
    def require(condition,message):
        if not condition:errors.append(message)
    services=payload.get('services',[]);completed=payload.get('completedOccurrences',[]);memories=payload.get('memories',[]);inherited=(source_payload or {}).get('services',[])
    total=47 if report.get('scope')=='through_act_07' else 43
    require(payload.get('phase')=='Complete' and len(completed)==total and len(set(completed))==total,'Incomplete cumulative departures through ACT 6')
    require(len(payload.get('knownReceipts',{}))==9 and len(memories)==(7 if total==47 else 6),'Wrong cumulative knowledge/memory count through ACT 6')
    memory=[m for m in memories if m.get('id')=='mem_06']
    require(len(memory)==1 and memory[0].get('variant')=='half_submerged_lotus_slow_ripples' and memory[0].get('occurrenceId','').endswith(':41') and memory[0].get('occurrenceId') in completed,'MEM-06 not earned by SimCheong natural departure')
    require(services[:len(inherited)]==inherited,'Inherited service history changed during Continue')
    selected=payload.get('selectedEncounters',[]);old_selected=(source_payload or {}).get('selectedEncounters',[])
    require(selected[:len(old_selected)]==old_selected,'Inherited encounter selection changed during Continue')
    require(len(selected)==total and selected[40] in ('enc_rc1_41','enc_rc1_41_known'),'Wrong Last Word encounter selection')
    early=len(selected)>40 and selected[40]=='enc_rc1_41_known'
    new_slots=sorted({int(s['occurrenceId'].rsplit(':',1)[1]) for s in services[len(inherited):] if 37<=int(s['occurrenceId'].rsplit(':',1)[1])<43})
    require(sorted(x for x in report.get('visitedSlots',[]) if 37<=x<43)==new_slots,'Reported ACT 6 service visits differ from actual newly committed services')
    lesson=[s for s in services if s.get('occurrenceId','').endswith(':40')]
    success=[s for s in lesson if s['outcome'].get('preparation')=='Good' and s['outcome'].get('qualityGood') is True]
    failures=[s for s in lesson if s not in success]
    if early:
        discovery=[s for s in services if s.get('occurrenceId','').endswith(':39')]
        require(len(discovery)==1 and discovery[0].get('discovered') is True and discovery[0]['outcome'].get('recipeId')=='recipe_last_word' and discovery[0]['outcome'].get('preparation')=='Good' and discovery[0]['outcome'].get('qualityGood') is True and discovery[0]['outcome'].get('fits') is False,'Early Last Word requires actual slot39 discovery independent of FIT')
        require(len(discovery)==1 and payload.get('knownReceipts',{}).get('recipe_last_word')=='service:'+discovery[0]['occurrenceId'],'Early Last Word Known receipt does not come from the actual service')
        require(len(lesson)==1 and lesson[0].get('discovered') is False and lesson[0]['outcome'].get('recipeId')=='recipe_negroni' and lesson[0]['outcome'].get('preparation')=='Good' and lesson[0]['outcome'].get('qualityGood') is True and lesson[0]['outcome'].get('fits') is True,'Known Last Word must use the authored Bitterness fallback')
        require(not any(x.endswith(tuple(':text_rc1_'+n for n in ('0055','0056','0057','0059'))) for x in payload.get('consumedLines',[])),'Known Last Word fallback consumed discovery lesson/retry text')
        require(not report.get('lastWordFailure') and not report.get('lastWordRetryObserved'),'Known Last Word fallback cannot run the discovery retry')
    else:
        require(len(success)==1 and success[0].get('discovered') is True and success[0]['outcome'].get('recipeId')=='recipe_last_word' and success[0]['outcome'].get('fits') is True,'Last Word discovery requires one successful actual service')
        require(all(s.get('discovered') is False and s['outcome'].get('recipeId')=='recipe_last_word' and s['outcome'].get('preparation')=='Weak' and s['outcome'].get('fits') is True and s['outcome'].get('qualityGood') is True and validate_last_word_snapshot(s.get('snapshot',{}),'PourFromContainer') for s in failures),'Failed Last Word must isolate the wrong Pour finish with true FIT and good complete shaken batch')
    if failures:require(any(x.endswith(':40:Retry:0:text_rc1_0059') for x in payload.get('consumedLines',[])),'Failed Last Word lacks consumed authored retry reading')
    if report.get('lastWordFailure'):require(bool(failures),'Missing actual failed Last Word service')
    for s in services:
        if s['outcome'].get('preparation')!='Good':continue
        if s['outcome'].get('recipeId')=='recipe_last_word':require(validate_last_word_snapshot(s.get('snapshot',{})),'Last Word lacks actual complete shaken batch and Shaker Strain')
        if s['outcome'].get('recipeId')=='recipe_french_75':require(validate_french_snapshot(s.get('snapshot',{})),'French service lacks actual measured finish')
    if report.get('earlyLastWordObserved'):require(early and 39 in new_slots,'Reported early Last Word was not newly served')
    if report.get('lastWordFallbackObserved'):require(early and 40 in new_slots,'Reported Last Word fallback was not newly served')
    recipes={37:'recipe_negroni',38:'recipe_dry_martini',39:'recipe_last_word' if early else 'recipe_manhattan',41:'recipe_french_75' if report.get('simCheongMismatchObserved') else 'recipe_last_word',42:'recipe_dry_martini'}
    for slot,recipe in recipes.items():
        rows=[s for s in services if s.get('occurrenceId','').endswith(':'+str(slot))]
        require(len(rows)==1 and rows[0].get('discovered') is (early and slot==39),'ACT 6 recommendation has wrong discovery ownership: '+str(slot))
        if slot not in new_slots:continue
        mismatch=(slot==41 and report.get('simCheongMismatchObserved',False)) or (early and slot==39)
        require(len(rows)==1 and rows[0]['outcome'].get('recipeId')==recipe and rows[0]['outcome'].get('preparation')=='Good' and rows[0]['outcome'].get('qualityGood') is True and rows[0]['outcome'].get('fits') is (not mismatch),f'Missing actual ACT 6 service at slot {slot}')
    if report.get('simCheongMismatchObserved'):
        final=[s for s in services if s.get('occurrenceId','').endswith(':41')]
        require(len(final)==1 and final[0]['outcome'].get('recipeId')=='recipe_french_75' and final[0]['outcome'].get('fits') is False,'Missing actual SimCheong mismatch')
    return errors


def ending_text_ids(choice):
    recall={'keep':'text_rc1_0412','seek':'text_rc1_0413','none':'text_rc1_0414'}.get(choice or 'none')
    return ['text_rc1_0001','text_rc1_0002',recall]+[f'text_rc1_{i:04}' for i in range(3,9)]


def validate_ending_state(payload):
    errors=[]
    def require(condition,message):
        if not condition:errors.append(message)
    completed=payload.get('completedOccurrences',[]);selected=payload.get('selectedEncounters',[])
    run=completed[0].rsplit(':',1)[0] if completed else ''
    require(payload.get('slotIndex')==46 and completed==[f'{run}:{i}' for i in range(47)] and len(selected)==47,'Ending requires exactly 47 selected and completed visits at terminal slot 46')
    memories=payload.get('memories',[]);memory=[m for m in memories if m.get('id')=='mem_07']
    require(len(memories)==7 and len({m.get('id') for m in memories})==7 and len(memory)==1 and memory[0].get('variant')=='anchor_ship_fragment' and memory[0].get('occurrenceId')==run+':46','MEM-07 not earned by Odysseus natural departure')
    phase=payload.get('phase');line=payload.get('lineIndex');texts=ending_text_ids(payload.get('princeChoice'))
    require(None not in texts,'Invalid ending recall choice')
    valid=(phase in ('EndingReady','EndingEntered','Complete') and line==0) or (phase=='EndingReading' and type(line) is int and 1<=line<=8)
    require(valid,'Invalid ending phase or first-unread cursor')
    count=9 if phase=='Complete' else line if valid and phase=='EndingReading' else 0
    expected=[f'{run}:46:{"EndingEntered" if i==0 else "EndingReading"}:{i}:{text}' for i,text in enumerate(texts[:count])]
    consumed=payload.get('consumedLines',[]);actual=[x for x in consumed if ':Ending' in x]
    require(actual==expected and (not count or consumed[-count:]==expected),'Ending receipts are missing, repeated, foreign, out of order or wrong branch')
    return errors


def validate_act7_progress(payload,report,source_payload=None):
    errors=validate_act6_progress(payload,dict(report,scope='through_act_07'),source_payload)+validate_ending_state(payload)
    def require(condition,message):
        if not condition:errors.append(message)
    require(payload.get('phase')=='Complete','ACT 7 ending reading is incomplete')
    services=payload.get('services',[]);inherited=(source_payload or {}).get('services',[])
    selected=payload.get('selectedEncounters',[])
    require(selected[43:]==['enc_rc1_44','enc_rc1_45','enc_rc1_46','enc_rc1_47'],'ACT 7 authored encounter selection changed')
    new_slots=sorted({int(s['occurrenceId'].rsplit(':',1)[1]) for s in services[len(inherited):]})
    require(sorted(report.get('visitedSlots',[]))==new_slots,'Reported ACT 7 visits differ from actual newly committed services')
    recipes={43:'recipe_manhattan',44:'recipe_negroni',45:'recipe_dry_martini',46:'recipe_french_75' if report.get('odysseusMismatchObserved') else 'recipe_last_word'}
    for slot,recipe in recipes.items():
        rows=[s for s in services if s.get('occurrenceId','').endswith(':'+str(slot))]
        require(len(rows)==1 and rows[0].get('discovered') is False,'ACT 7 requires one service and no new discovery at slot '+str(slot))
        if slot not in new_slots:continue
        mismatch=slot==46 and report.get('odysseusMismatchObserved',False)
        require(len(rows)==1 and rows[0]['outcome'].get('recipeId')==recipe and rows[0]['outcome'].get('preparation')=='Good' and rows[0]['outcome'].get('qualityGood') is True and rows[0]['outcome'].get('fits') is (not mismatch),'Missing actual ACT 7 service at slot '+str(slot))
    if report.get('odysseusMismatchObserved'):require(46 in new_slots,'Reported Odysseus mismatch was inherited rather than newly served')
    if source_payload:
        for field in ('services','selectedEncounters','completedOccurrences','consumedLines','memories'):
            before=source_payload.get(field,[])
            require(payload.get(field,[])[:len(before)]==before,'Inherited '+field+' changed during ACT 7 Continue')
        require(all(payload.get('knownReceipts',{}).get(k)==v for k,v in source_payload.get('knownReceipts',{}).items()),'Inherited knowledge receipts changed during ACT 7 Continue')
        require(all(set(v)<=set(payload.get('facts',{}).get(k,[])) for k,v in source_payload.get('facts',{}).items()),'Inherited facts changed during ACT 7 Continue')
        for field in ('princeChoice','farewell'):
            if field in source_payload and (source_payload[field] is not None or len(source_payload.get('completedOccurrences',[]))>=17):
                require(payload.get(field)==source_payload[field],'Inherited '+field+' changed during ACT 7 Continue')
    return errors


def validate_act7_ending(payload,report,captures,checkpoints,content,archives,source_payload=None):
    errors=[]
    def require(condition,message):
        if not condition:errors.append(message)
    texts=ending_text_ids(payload.get('princeChoice'));authored={t['id']:t for t in content['texts']}
    initial=next((c for c in captures if c['label']=='act7-start'),{})
    start=archives.get('act7-start',{})
    require(bool(start),'Missing actual ACT 7 initial checkpoint')
    require((report.get('startPhase'),report.get('startSlot'),report.get('startDepartures'))==(start.get('phase'),start.get('slotIndex'),len(start.get('completedOccurrences',[]))),'Reported ACT 7 start differs from actual initial save')
    require((initial.get('phase'),initial.get('slot'),initial.get('line'))==(start.get('phase'),start.get('slotIndex'),start.get('lineIndex')),'Initial rendered cursor differs from published start')
    if source_payload:
        source_phase=source_payload.get('phase');source_slot=source_payload.get('slotIndex')
        if source_phase=='Complete' and len(source_payload.get('selectedEncounters',[]))<47:
            source_phase='NightEnd';source_slot=len(source_payload.get('completedOccurrences',[]))
        require((start.get('phase'),start.get('slotIndex'),start.get('lineIndex'))==(source_phase,source_slot,source_payload.get('lineIndex')),'ACT 7 Continue does not resume its actual source cursor')
        for field in ('services','completedOccurrences','consumedLines','memories','knownReceipts','facts','princeChoice','farewell'):
            if field in source_payload:require(start.get(field)==source_payload[field],'ACT 7 start changed source '+field)
        if source_payload.get('phase') in ENDING_PHASES and len(source_payload.get('selectedEncounters',[]))==47:
            errors.extend(validate_ending_state(source_payload))
    phase=start.get('phase');cursor=start.get('lineIndex',0)
    labels=[]
    if phase not in ('EndingEntered','EndingReading','Complete'):labels.append(('act7-ending-ready','EndingReady',0))
    if phase!='Complete' and type(cursor) is int:
        labels += [(f'act7-ending-{i}','EndingEntered' if i==0 else 'EndingReading',i) for i in range(cursor if phase=='EndingReading' else 0,9)]
    actual=[c for c in captures if c['label'].startswith('act7-ending-')]
    require([c['label'] for c in actual]==[label for label,_,_ in labels],'Ending must display each remaining unread line once and in order')
    require([c['name'] for c in checkpoints if c['name'].startswith('act7-ending-')]==[label for label,_,_ in labels],'Ending checkpoint order does not match remaining unread lines')
    labels.append(('act7-complete','Complete',0))
    if phase in ENDING_PHASES:labels.append(('act7-start',phase,cursor))
    if report.get('startDepartures',47)<47:labels.append(('after-departure-46','EndingReady',0))
    for label,expected_phase,index in labels:
        state=archives.get(label)
        require(state is not None,'Missing published ending checkpoint: '+label)
        if state is None:continue
        errors.extend(message+': '+label for message in validate_ending_state(state))
        require((state.get('phase'),state.get('lineIndex'))==(expected_phase,index),'Wrong published ending cursor: '+label)
        for field in ('services','selectedEncounters','completedOccurrences','memories','knownReceipts','facts','princeChoice','farewell'):
            require(state.get(field)==payload.get(field),'Ending changed '+field+': '+label)
        require([x for x in state.get('consumedLines',[]) if ':Ending' not in x]==[x for x in payload.get('consumedLines',[]) if ':Ending' not in x],'Ending changed previous dialogue receipts: '+label)
        checkpoint=next((c for c in checkpoints if c['name']==label),{})
        require((checkpoint.get('phase'),checkpoint.get('slot'),checkpoint.get('services'),checkpoint.get('departures'))==(expected_phase,46,len(state.get('services',[])),47),'Ending manifest differs from saved checkpoint: '+label)
        if label=='after-departure-46':continue
        rendered=[c for c in captures if c['label']==('earned-memory' if label=='act7-complete' else label)]
        require(len(rendered)==1,'Missing or repeated ending capture: '+label)
        if len(rendered)!=1:continue
        c=rendered[0]
        require((c.get('phase'),c.get('slot'),c.get('line'))==(expected_phase,46,index),'Rendered ending cursor differs: '+label)
        require(c.get('services')==len(state.get('services',[])) and c.get('departures')==47 and c.get('memories')==7 and c.get('odysseusVisible') is True,'Ending capture lacks final history or visible MEM-07: '+label)
        require(set(c.get('visibleActors',[]))<={'guest_bartender'},'Departed guest is visible during ending: '+label)
        text=None if expected_phase=='EndingReady' else texts[-1] if expected_phase=='Complete' else texts[index] if 0<=index<9 else None
        require((c.get('textId') or None)==text,'Wrong first-unread ending text: '+label)
        if text:
            errors.extend(validate_authored_text(c,authored))
            role='spoken' if text==texts[2] else 'narration'
            require(c.get('textRole')==role and c.get('displayedSpeaker')==('기억 속 어린왕자' if role=='spoken' else ''),'Wrong ending narration/remembered speaker: '+label)
        else:require(not c.get('textRole') and not c.get('displayedSpeaker'),'EndingReady incorrectly presents a spoken line: '+label)
    return errors


def validate_act3_progress(payload,report,source_payload=None):
    errors=[]
    def require(condition,message):
        if not condition: errors.append(message)
    completed=payload.get('completedOccurrences',[]);memories=payload.get('memories',[]);services=payload.get('services',[])
    require(payload.get('phase')=='Complete' and len(completed)==29 and len(set(completed))==29,'Incomplete ACT 3 departures')
    require(len(payload.get('knownReceipts',{}))==7 and len(memories)==3,'Wrong ACT 3 knowledge/memory count')
    memory=[m for m in memories if m.get('id')=='mem_03']
    quixote=[s for s in services if s.get('occurrenceId','').endswith(':27')]
    require(len(memory)==1 and memory[0].get('variant')=='windmill_fragment' and memory[0].get('occurrenceId','').endswith(':27') and memory[0].get('occurrenceId') in completed,'MEM-03 not earned by the Quixote departure')
    require(len(quixote)==1,'Quixote alone must have one service and no retry')
    inherited=inherited_quixote_evidence(payload,source_payload)
    require(not inherited['servicePresent'] or inherited['servicePreserved'],'Inherited Quixote service changed during Continue')
    if report.get('quixoteMismatchObserved'):
        require(len(quixote)==1 and quixote[0]['outcome'].get('recipeId')=='recipe_dry_martini' and quixote[0]['outcome'].get('fits') is False and quixote[0]['outcome'].get('preparation')=='Good' and quixote[0]['outcome'].get('qualityGood'),'Missing actual correctly prepared Quixote FIT mismatch')
    expected={25:'recipe_manhattan',26:'recipe_gin_fizz',27:'recipe_dry_martini' if report.get('quixoteMismatchObserved') else 'recipe_hanky_panky',28:'recipe_negroni'}
    for slot in report.get('visitedSlots',list(expected)):
        if slot not in expected: continue
        rows=[s for s in services if s.get('occurrenceId','').endswith(':'+str(slot))]
        fits=not(slot==27 and report.get('quixoteMismatchObserved'))
        require(len(rows)==1 and rows[0]['outcome'].get('recipeId')==expected[slot] and rows[0]['outcome'].get('preparation')=='Good' and rows[0]['outcome'].get('qualityGood') and rows[0]['outcome'].get('fits') is fits,f'Missing real ACT 3 service at slot {slot}')
    return errors


def validate_history_binding(folder,start,history_root,populated_namespaces,act=3):
    errors=[]
    if Path(history_root).resolve()!=(Path(folder)/'history').resolve(): errors.append('Campaign history lookup is not isolated under this run')
    expected={'Prior':[f'campaign-through-act-{act-1:02}'],'Legacy':['campaign-act1'],'New':[],'Checkpoint':[]}.get(start)
    if expected is None or sorted(populated_namespaces)!=expected: errors.append('Unexpected campaign history namespaces')
    return errors


def player_path(act,final_candidate=False,visual_renewal=False,direct_build=None):
    builds=ROOT/'Validation/Builds'
    if direct_build:
        if not re.fullmatch(r'DirectQ1-[A-Za-z0-9-]+',direct_build) or not visual_renewal or not final_candidate or act!=7:
            raise ValueError('Expected the named Direct Q1 campaign build')
        return builds/direct_build/'Surlhwa.exe'
    if visual_renewal:
        if not final_candidate or act!=7: raise ValueError('Visual renewal requires final ACT7')
        return builds/'VisualRenewal/SurlhwaVisualRenewal.exe'
    return builds/('FinalProduction/SurlhwaFinal.exe' if final_candidate else f'Act{act}Production/SurlhwaAct{act}.exe')


def inventory(act,final_candidate=False,visual_renewal=False,direct_build=None):
    folders=('Unity/Assets','Unity/Packages','Unity/ProjectSettings','Content/Campaign',player_path(act,final_candidate,visual_renewal,direct_build).parent)
    return {p.relative_to(ROOT).as_posix():sha(p) for folder in folders for p in sorted((ROOT/folder).rglob('*')) if p.is_file()}


def verify(folder,act=3,final_candidate=False,visual_renewal=False,direct_build=None):
    report=read(folder/'player-result.json');captures=lines(folder/'captures.jsonl');checkpoints=lines(folder/'checkpoints.jsonl')
    content=read(ROOT/f'Content/Campaign/act{act}.json')
    # These published checkpoints also undergo the existing archive hash checks.
    known_before={slot:read(path)['payload'].get('knownReceipts',{}) for slot in (29,40)
                  if final_candidate and (path:=folder/'checkpoints'/f'before-service-{slot}'/'slot1/current.json').is_file()}
    errors=validate_records(report,captures,checkpoints,content['supply'] if act>=4 else None,known_before,content);profile=profile_for_act(act);total=profile['slots']
    def require(condition,message):
        if not condition: errors.append(message)
    expected=read(folder/'expected-run.json');process=read(folder/'process.json')
    require(expected.get('finalCandidate',False)==report.get('finalCandidate',False)==final_candidate,'Wrong requested presentation candidate')
    require(expected.get('visualRenewal',False)==visual_renewal,'Wrong visual renewal target')
    require((expected.get('directBuild') or None)==direct_build,'Unexpected Direct Q1 target')
    require(expected.get('act')==act and report.get('scope')==f'through_act_{act:02}','Wrong requested campaign scope')
    require(process['exitCode']==0 and not process['timedOut'],'Player process did not complete')
    log=folder/'errors.log';require(not log.exists() or not log.read_text(encoding='utf-8-sig').strip(),'Runtime error log is not empty')
    require(expected['height'] in (720,1080) and expected['width']==expected['height']*16//9,'Wrong target resolution')
    require(read(folder/'inventory.json')['files']==inventory(act,final_candidate,visual_renewal,direct_build),'Source/Player inventory changed')
    executable=player_path(act,final_candidate,visual_renewal,direct_build)
    require(expected['executableSha256'].lower()==sha(executable),'Executable changed')
    args=expected['arguments']
    def argument(key):
        require(args.count(key)==1,'Missing or duplicate argument: '+key)
        return args[args.index(key)+1] if key in args and args.index(key)+1<len(args) else ''
    require(Path(argument('-campaignEvidenceRoot')).resolve()==folder.resolve(),'Wrong evidence root')
    require(argument('-campaignProof')==expected['fixture']==report['fixture'],'Wrong proof fixture')
    save_root=Path(argument('-campaignSaveRoot'));history_root=Path(argument('-campaignHistoryRoot'))
    require(save_root.resolve()==(folder/'save').resolve(),'Save is not isolated under this run')
    populated=[p.name for p in history_root.iterdir() if p.is_dir() and any((p/'slot1'/name).exists() for name in ('current.json','previous.json'))] if history_root.is_dir() else []
    errors.extend(validate_history_binding(folder,expected['start'],history_root,populated,act))
    require(Path(argument('-campaignLegacySaveRoot')).resolve()==(history_root/'campaign-act1').resolve(),'Legacy fallback is not isolated under campaign history')
    pngs=list(folder.glob('*.png'))
    require(len(pngs)==report['captures']==len(captures) and {p.name for p in pngs}=={c['image'] for c in captures},'Capture manifest/image mismatch')
    for png in pngs:
        with png.open('rb') as stream: header=stream.read(24)
        require(header[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',header[16:24])==(expected['width'],expected['height']),'Wrong PNG dimensions: '+png.name)
    for c in checkpoints:
        for generation in ('current','previous'):
            p=folder/'checkpoints'/c['name']/'slot1'/f'{generation}.json';digest=c.get(generation+'Hash')
            require(p.is_file() and sha(p)==digest if digest else not p.exists(),'Checkpoint archive changed: '+str(p))
    payload=read(save_root/'slot1/current.json')['payload']
    require(payload['phase']=='Complete' and len(payload['services'])==report['services'] and len(payload['completedOccurrences'])==total,'Final published save is incomplete')
    require(len(payload['knownReceipts'])==profile['known'] and len(payload['memories'])==profile['memories'],'Final published knowledge/memory differs')
    require(any(m['id']=='mem_02' and m['variant']=='swing_empty_place' for m in payload['memories']),'Missing retained MEM-02')
    hanky=[s for s in payload['services'] if s['outcome']['recipeId']=='recipe_hanky_panky']
    require(any(s['outcome']['preparation']=='Good' and s['snapshot']['garnish']=='orange_zest' for s in hanky),'Missing actual Hanky preparation/zest')
    if report.get('deliberateFailure'):
        require(any(s['outcome']['preparation']!='Good' and s['snapshot']['garnish']!='orange_zest' for s in hanky),'Missing actual failed Hanky preparation')
    if act>=3:
        source_payload=read(folder/'origin/slot1/current.json')['payload'] if expected['start']!='New' else None
        errors.extend({3:validate_act3_progress,4:validate_act4_progress,5:validate_act5_progress,6:validate_act6_progress,7:validate_act7_progress}[act](payload,report,source_payload))
        if act>=6:errors.extend(validate_act6_learning_captures(payload,captures,report,content,source_payload))
        if act==7:
            archives={c['name']:read(folder/'checkpoints'/c['name']/'slot1/current.json')['payload'] for c in checkpoints}
            errors.extend(validate_act7_ending(payload,report,captures,checkpoints,content,archives,source_payload))
        if report['startDepartures']<28:
            after=read(folder/'checkpoints/after-departure-27/slot1/current.json')['payload']
            require(len(after['completedOccurrences'])==28 and not any(s['occurrenceId'].endswith(':28') for s in after['services']) and any(m['id']=='mem_03' and m['occurrenceId'].endswith(':27') for m in after['memories']),'After-departure-27 save does not prove memory before final ordinary service')
        if act>=6 and report['startDepartures']<42:
            after=read(folder/'checkpoints/after-departure-41/slot1/current.json')['payload']
            require(len(after['completedOccurrences'])==42 and not any(s['occurrenceId'].endswith(':42') for s in after['services']) and any(m['id']=='mem_06' and m['occurrenceId'].endswith(':41') for m in after['memories']),'After-departure-41 save does not prove memory before final ordinary service')
    if 'quixote-mismatch' in expected['fixture']: require(report.get('quixoteMismatchObserved'),'Requested Quixote mismatch not observed')
    if 'hamlet-mismatch' in expected['fixture']: require(report.get('hamletMismatchObserved'),'Requested Hamlet mismatch not observed')
    if 'faust-mismatch' in expected['fixture']: require(report.get('faustMismatchObserved'),'Requested Faust mismatch not observed')
    if 'simcheong-mismatch' in expected['fixture']: require(report.get('simCheongMismatchObserved'),'Requested SimCheong mismatch not observed')
    if 'odysseus-mismatch' in expected['fixture']: require(report.get('odysseusMismatchObserved'),'Requested Odysseus mismatch not observed')
    if 'last-word-retry' in expected['fixture']: require(report.get('lastWordFailure') and report.get('lastWordRetryObserved'),'Requested Last Word failure/retry not observed')
    if 'early-last-word' in expected['fixture']: require(report.get('earlyLastWordObserved') and report.get('lastWordFallbackObserved'),'Requested early Last Word discovery/fallback not observed')
    if 'french-retry' in expected['fixture']: require(report.get('frenchFailure') and report.get('frenchRetryObserved'),'Requested French failure/retry not observed')
    authored={t['id']:t for t in content['texts']};encounters={e['id']:e for e in content['encounters']}
    for c in captures:
        if c['slot']>=17 and c['phase'] in ('Intro','Farewell'):
            errors.extend(validate_authored_text(c,authored));encounter=encounters[payload['selectedEncounters'][c['slot']]]
            sequence=[line['textId'] for line in encounter['intro']] if c['phase']=='Intro' else encounter['farewell']
            require(0<=c['line']<len(sequence) and c['textId']==sequence[c['line']],'Authored line order changed: '+c['label'])
            require(set(c['guestIds'])<=set(c['visibleActors']),'Missing actual actor: '+c['label'])
            if c['textRole']=='narration': require(not c['displayedSpeaker'],'Narration incorrectly attributed: '+c['label'])
            if len(c['guestIds'])==2: require(c['servingVessels']==1,'Paired encounter must retain one serving vessel')
            if c['memories']<2: require(not c['loversVisible'],'MEM-02 appeared before earned departure')
            if act>=3 and c['slot']<=27: require(not c.get('windmillVisible'),'MEM-03 appeared before Quixote departure')
            if act>=4 and c['slot']<=32: require(not c.get('hamletVisible'),'MEM-04 appeared before Hamlet departure')
            if act>=5 and c['slot']<=36: require(not c.get('faustVisible'),'MEM-05 appeared before Faust departure')
            if act>=6 and c['slot']<=41: require(not c.get('simCheongVisible'),'MEM-06 appeared before SimCheong departure')
        if act>=4 and c['phase']=='Retry' and c['slot']==29:
            errors.extend(validate_authored_text(c,authored))
            require(c.get('textId')=='text_rc1_0039','Wrong authored French retry text')
        if act>=6 and c['phase']=='Retry' and c['slot']==40:errors.extend(validate_last_word_retry(c,authored))
        if c['slot']>=17 and c['label'].startswith('prepared-'):
            encounter=encounters[payload['selectedEncounters'][c['slot']]]
            require(authored[encounter['summaryTextId']]['value'] in c['visibleText'],'Player request not visible while preparing: '+c['label'])
    if report['startPhase']!='Complete' and not (act==7 and report['startPhase'] in ENDING_PHASES):
        initial=next(c for c in captures if c['label']==profile['prefix']+'-start')
        for slot in range(max(17,report['startSlot']),total):
            encounter=encounters[payload['selectedEncounters'][slot]]
            for phase,sequence in (('Intro',[line['textId'] for line in encounter['intro']]),('Farewell',encounter['farewell'])):
                if slot==report['startSlot']:
                    if phase=='Intro' and report['startPhase'] not in ('Welcome','NightIntro','NightEnd','Arriving','Intro'): continue
                    if phase=='Farewell' and report['startPhase']=='Departing': continue
                    if report['startPhase']==phase: sequence=sequence[initial['line']:]
                require(set(sequence)<={c['textId'] for c in captures if c['slot']==slot and c['phase']==phase},f'Incomplete authored {phase} coverage at slot {slot}')
    complete=next((c for c in captures if c['label']=='earned-memory'),{})
    require(complete.get('loversVisible') and complete.get('memories')==profile['memories'],'Retained memory is not visible')
    if expected['start']!='New':
        origin=read(folder/'checkpoint-origin.json')
        for name,digest in origin['files'].items():
            require(sha(Path(origin['source'])/'slot1'/name)==digest and sha(folder/'origin/slot1'/name)==digest,'Source/copied checkpoint changed')
            if expected['start'] in ('Prior','Legacy'):
                namespace=f'campaign-through-act-{act-1:02}' if expected['start']=='Prior' else 'campaign-act1'
                require(sha(history_root/namespace/'slot1'/name)==digest,'Isolated historical source changed')
        final={name:sha(save_root/'slot1'/name) for name in ('current.json','previous.json') if (save_root/'slot1'/name).is_file()}
        errors.extend(validate_completed_continue(report,origin['files'],final))
    return errors


def main():
    p=argparse.ArgumentParser();p.add_argument('mode',choices=('inventory','verify-inventory','verify'));p.add_argument('path',type=Path);p.add_argument('--act',type=int,choices=(2,3,4,5,6,7),default=3);p.add_argument('--final-candidate',action='store_true')
    p.add_argument('--visual-renewal',action='store_true')
    p.add_argument('--direct-build')
    args=p.parse_args()
    if args.visual_renewal and not args.final_candidate: p.error('Visual renewal requires --final-candidate')
    if args.final_candidate and args.act!=7: p.error('Final presentation requires ACT7')
    target=(args.act,args.final_candidate,args.visual_renewal,args.direct_build)
    if args.mode=='inventory':
        files=inventory(*target)
        if player_path(*target).relative_to(ROOT).as_posix() not in files: p.error('Missing campaign executable')
        args.path.write_text(json.dumps(dict(act=args.act,finalCandidate=args.final_candidate,visualRenewal=args.visual_renewal,files=files),indent=2),encoding='utf-8');print('CAMPAIGN_INVENTORY_WRITTEN');return
    errors=([] if read(args.path)['files']==inventory(*target) else ['Source/Player inventory changed']) if args.mode=='verify-inventory' else verify(args.path,*target)
    if errors: print(json.dumps(dict(status='FAIL',errors=errors),indent=2));raise SystemExit(2)
    if args.mode=='verify' and args.act>=3:
        report=read(args.path/'player-result.json');payload=read(args.path/'save/slot1/current.json')['payload'];origin=args.path/'origin/slot1/current.json'
        inherited=inherited_quixote_evidence(payload,read(origin)['payload'] if origin.is_file() else None)
        print(json.dumps(dict(newQuixoteMismatchObserved=report.get('quixoteMismatchObserved',False),
                              inheritedQuixoteServicePreserved=inherited['servicePreserved'],
                              inheritedQuixoteMismatchPreserved=inherited['mismatchPreserved'])))
        if args.act>=4:
            hamlet=inherited_service_evidence(payload,read(origin)['payload'] if origin.is_file() else None,32)
            print(json.dumps(dict(newHamletMismatchObserved=report.get('hamletMismatchObserved',False),
                                  inheritedHamletServicePreserved=hamlet['servicePreserved'],inheritedHamletMismatchPreserved=hamlet['mismatchPreserved'])))
        if args.act>=5:
            faust=inherited_service_evidence(payload,read(origin)['payload'] if origin.is_file() else None,36)
            print(json.dumps(dict(newFaustMismatchObserved=report.get('faustMismatchObserved',False),
                                  inheritedFaustServicePreserved=faust['servicePreserved'],inheritedFaustMismatchPreserved=faust['mismatchPreserved'])))
        if args.act>=6:
            sim=inherited_service_evidence(payload,read(origin)['payload'] if origin.is_file() else None,41)
            print(json.dumps(dict(newSimCheongMismatchObserved=report.get('simCheongMismatchObserved',False),
                                  inheritedSimCheongServicePreserved=sim['servicePreserved'],inheritedSimCheongMismatchPreserved=sim['mismatchPreserved'])))
        if args.act==7:
            odysseus=inherited_service_evidence(payload,read(origin)['payload'] if origin.is_file() else None,46)
            print(json.dumps(dict(newOdysseusMismatchObserved=report.get('odysseusMismatchObserved',False),
                                  inheritedOdysseusServicePreserved=odysseus['servicePreserved'],inheritedOdysseusMismatchPreserved=odysseus['mismatchPreserved'])))
    print('CAMPAIGN_PROOF_PASS' if args.mode=='verify' else 'CAMPAIGN_INVENTORY_UNCHANGED')


if __name__=='__main__': main()
