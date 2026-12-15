// Select real Windows disclosure states only from verified, full campaign passages.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {join,resolve} from 'node:path';
import {loadImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {root} from './paint.mjs';
import {lossless} from './evidence.mjs';

const validation=resolve(root,'../../../Validation');
const out=join(validation,'VisualRenewal/Reading');
const text=path=>readFileSync(path,'utf8').replace(/^\uFEFF/,'');
const examples=[
    ['unknown','p09-unknown-detail-#','Welcome',0,1,0,'이름을 기다리는 한 잔','제조법 미상'],
    ['partial','p09-french-partial-#','Brewing',29,7,3,'프렌치 75','대화 속에서 들은 단서'],
    ['known','p09-known-#-recipe_french_75','Complete',47,9,7,'프렌치 75','만들어 본 기록'],
];
const [run720,run1080,largeGallery]=process.argv.slice(2).map(x=>resolve(x));
const gallery=text(join(largeGallery,'rooms.tsv')).split(/\r?\n/);
assert.ok(gallery.includes('act7-ending-6\t46\tEndingReading\t7\t560'));
const words=new Map();
for(const [run,h] of [[run720,720],[run1080,1080]]) {
    const info=file=>JSON.parse(text(join(run,file+'.json')));
    const expected=info('expected-run'),result=info('player-result'),status=info('process');
    assert.ok(expected.visualRenewal && expected.height===h && expected.start==='New');
    assert.ok(result.status==='PASS' && result.scene==='Bar_Q1_Final' && status.exitCode===0 && !status.timedOut);
    const frames=text(join(run,'captures.jsonl')).trim().split(/\r?\n/).map(s=>JSON.parse(s));
    assert.equal(frames.length,376);
    const shots=[];
    function select(label,phase,services,known,memories,large=false) {
        const match=frames.filter(f=>f.label===label);
        assert.equal(match.length,1,label);
        const r=match[0];
        assert.equal(r.image,String(frames.indexOf(r)+1).padStart(3,'0')+'-'+label+'.png');
        assert.deepEqual([r.phase,r.services,r.known,r.memories,r.largeText,r.highContrast,r.overflow,r.invalidRenderers],
            [phase,services,known,memories,large,large,[],[]],label);
        return r;
    }
    for(const [key,template,phase,services,known,memories,title,hint] of examples) for(const n of [0,3]) {
        const frame=select(template.replace('#',n),phase,services,known,memories,n===3);
        const card=frame.recipeCardText;
        assert.equal(card[0],title);
        assert.ok(card[1].includes(hint));
        assert.equal(card.some(s=>s.includes('플루트')),key==='known');
        assert.equal(card.filter(s=>s.endsWith(' ml')).length,key==='unknown'?0:4);
        if(words.has(key))assert.deepEqual(card,words.get(key));
        words.set(key,card);
        shots.push([join(run,frame.image),key+(n?'-large':'')]);
    }
    const ending=select('act7-ending-6','EndingReading',47,9,7);
    assert.equal(ending.textId,'text_rc1_0006');
    shots.push([join(run,ending.image),'ending'],[join(largeGallery,'act7-ending-6-'+h+'.png'),'ending-large']);
    for(const [image,key] of shots) {
        const {width,height}=loadImage(image);
        assert.deepEqual([width,height],[h*16/9,h]);
        lossless(image,join(out,key+'-'+h+'.webp'));
    }
    console.log(h,shots.length,'verified native-size frames from',expected.windowStyle,'and the large Play Mode ending');
}
