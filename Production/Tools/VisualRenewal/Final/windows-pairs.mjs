// Compare the same campaign positions. Keep each run's measured serving readout visible.
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {readFileSync,writeFileSync} from 'node:fs';
import {basename,dirname,join,resolve} from 'node:path';
import {loadImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {root} from './paint.mjs';
import {lossless} from './evidence.mjs';

const validation=resolve(root,'../../../Validation');
const out=join(validation,'VisualRenewal');
const text=p=>readFileSync(p,'utf8').replace(/^\uFEFF/,'').trim();
const read=p=>JSON.parse(text(p));
const digest=p=>createHash('sha256').update(readFileSync(p)).digest('hex');
const reading={
    title:'menu', empty:'codex-initial',
    choice:'prince-choice', pair:'act7-intro-24-0', ending:'act7-ending-6',
    unknown:'p09-unknown-detail-#', partial:'p09-french-partial-#', known:'p09-known-#-recipe_french_75',
    journal:'p09-known-#-recipe_test_stir', settings:'p09-settings-#', guide:'p09-guide-#', last:'p09-coda-#'
};
const drinks=[[5,'float','manwol'],[6,'build','negroni'],[9,'stir','manhattan'],[13,'shake','gin_fizz']];
const sources={};
function record(source,file,h) {
    const {width,height}=loadImage(source);
    assert.deepEqual([width,height],[h*16/9,h]);
    assert.ok(!Object.hasOwn(sources,file));
    const target=join(out,file);
    lossless(source,target);
    sources[file]={run:basename(dirname(source)),image:basename(source),pngSha256:digest(source),webpSha256:digest(target)};
}

for(const h of [720,1080]) {
    const pair=read(join(out,'reference-'+h+'.json'));
    assert.equal(pair.matchedArchiveFiles,284);
    assert.equal(pair.currentEvidenceSha256,digest(join(out,'performance.json')));
    assert.equal(pair.matchedCaptures,376);
    const sets=[pair.earlierPlayer.run,pair.pairedWith].map((name,i)=>{
        assert.match(name,/^vr-[\w-]+$/);
        const folder=join(validation,'Evidence',name);
        const settings=read(join(folder,'expected-run.json'));
        assert.deepEqual([settings.height,settings.visualRenewal,settings.start,settings.fixture],[h,i===1,'New','open']);
        assert.equal(read(join(folder,'player-result.json')).status,'PASS');
        const records=text(join(folder,'captures.jsonl')).split(/\r?\n/).map(r=>JSON.parse(r));
        assert.equal(records.length,376);
        const frames=new Map(records.map((r,n)=>{
            assert.equal(r.image,String(n+1).padStart(3,'0')+'-'+r.label+'.png');
            assert.deepEqual([r.overflow,r.invalidRenderers],[[],[]]);
            return [r.label,r];
        }));
        assert.equal(frames.size,376);
        return {folder,frames,services:read(join(folder,'save/slot1/current.json')).payload.services};
    });
    const shots=[];
    for(const [key,pattern] of Object.entries(reading)) for(const mode of pattern.includes('#')?[0,3]:[0]) {
        const label=pattern.replace('#',mode);
        const [before,after]=sets.map(s=>s.frames.get(label));
        assert.deepEqual(before.visibleText.filter(Boolean),after.visibleText.filter(Boolean),label);
        assert.deepEqual(before.recipeCardText,after.recipeCardText,label);
        assert.deepEqual([before.largeText,before.highContrast],[mode===3,mode===3],label);
        assert.deepEqual([after.largeText,after.highContrast],[mode===3,mode===3],label);
        const file=key+(mode?'-large':'');
        shots.push([0,label,'Reading/'+file+'-before'],[1,label,'Reading/'+file]);
    }
    for(const [i,run] of sets.entries()) {
        const pages=[1,2,3].map(n=>run.frames.get('act6-shelf-page-'+n));
        assert.deepEqual(pages.map(p=>p.visibleIngredients.length),[8,8,6]);
        const supplied=pages.flatMap(p=>p.visibleIngredients);
        assert.equal(new Set(supplied).size,22);
        assert.deepEqual(supplied.sort(),read(join(run.folder,'player-result.json')).suppliedIngredients.slice().sort());
        assert.ok(pages.every(p=>p.slot===40 && p.largeText && !p.highContrast && p.phase==='Brewing'));
        const readouts=pages.map(p=>p.visibleText.find(s=>s.includes('→')));
        assert.ok(readouts[0] && new Set(readouts).size===1);
        shots.push([i,pages[2].label,'Reading/third'+(i?'':'-before')]);
    }
    for(const [slot,method,recipe] of drinks) for(const [i,run] of sets.entries()) {
        const label='prepared-'+slot+'-'+method;
        const frame=run.frames.get(label);
        const {outcome,snapshot}=run.services[slot];
        assert.deepEqual([frame.slot,frame.phase,frame.services,frame.largeText,frame.highContrast],[slot,'Brewing',slot,false,false]);
        assert.deepEqual([outcome.recipeId,outcome.preparation,outcome.fits],['recipe_'+recipe,'Good',true]);
        const ml=Object.values(snapshot.amounts).reduce((a,b)=>a+b,0);
        const display=frame.visibleText.find(s=>s.includes('→')).match(/서빙 ([\d.]+) ml$/);
        assert.ok(Math.abs(ml-Number(display[1]))<=.005001,label);
        shots.push([i,label,'Service/'+method+'-ready'+(i?'':'-before')]);
    }
    for(const [index,label,name] of shots) {
        const run=sets[index],path=join(run.folder,run.frames.get(label).image);
        record(path,name+'-'+h+'.webp',h);
    }
    console.log(h,shots.length,'matched Windows captures verified');
}

const finish=read(join(out,'Regression.json')).alternateFinish;
assert.ok(finish.completedContinue&&finish.retainedUnlitStar&&finish.matchedEndingLines===9);
for(const [name,variant] of [[finish.run,'star_unlit'],[finish.comparedWith,'star_glowing']]) {
    assert.match(name,/^vr-[\w-]+$/);
    const run=join(validation,'Evidence',name);
    const save=read(join(run,'save/slot1/current.json'));
    assert.equal(save.payload.memories[0].variant,variant);
    const frame=JSON.parse(text(join(run,'captures.jsonl')).split(/\r?\n/).at(-1));
    assert.deepEqual([frame.label,frame.phase,frame.memories,frame.departures,frame.invalidRenderers,frame.overflow],
        ['p12-completed-menu-continue','Complete',7,47,[],[]]);
    record(join(run,frame.image),'Room/'+variant+'-720.webp',720);
}
assert.equal(Object.keys(sources).length,98);
writeFileSync(join(out,'Windows.json'),JSON.stringify(sources,null,2)+'\n');
