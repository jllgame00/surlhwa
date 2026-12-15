import assert from 'node:assert/strict';
import {mkdirSync,readFileSync} from 'node:fs';
import {resolve} from 'node:path';
import {blit,createImage,crop,drawText,fillRect,loadImage,saveImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {memory,paper} from './palette.mjs';
import {root} from './paint.mjs';
import {lossless} from './evidence.mjs';

const runs=resolve(process.argv[2]), current=process.argv[3];
const out=resolve(root,'../../../Validation/VisualRenewal/Room');
mkdirSync(out,{recursive:true});
const labels=['prince-intro-First',...[17,24,25,28,33,37,42].map(n=>'act7-intro-'+n+'-0'),'act7-complete'];
const areas=[['CHAIR',520,434],['SWING',936,312],['WING',572,238],['STAGE',718,212],
    ['CIRCLE',814,346],['LOTUS',488,348],['ANCHOR',768,298]];
function states(set) {
    return readFileSync(resolve(runs,set,'rooms.tsv'),'utf8').trim().split(/\r?\n/).slice(0,labels.length);
}
assert.deepEqual(states(current),states('gallery-base'));
assert.deepEqual(states(current).map(row=>Number(row.split('\t')[3])),[0,1,1,2,3,4,5,6,7]);
for(const height of [720,1080]) {
    const s=height/720;
    const path=(set,index)=>resolve(runs,set,labels[index]+'-'+height+'.png');
    function get(set,index) {
        const image=loadImage(path(set,index));
        assert.equal(image.height,height); assert.equal(image.width,height*16/9);
        return image;
    }
    for(const [name,i] of [['prince',0],['reserved',1],['pair',2],['complete',8]]) {
        for(const [src,label] of [['gallery-base','before'],[current,'after']])
            lossless(path(src,i),resolve(out,name+'-'+label+'-'+height+'.webp'));
    }
    const board=createImage(1140*s,444*s,0x17191e);
    const title=(x,y,t,c=paper[5])=>drawText(board,x*s,y*s,t,c,s*2);
    title(24,24,'SURLHWA   /   SEVEN MEMORIES    +    '+height+'P    1:1');
    fillRect(board,24*s,54*s,1092*s,2*s,0x645044);
    for(const [i,[name,x,y]] of areas.entries()) {
        const dx=128+i*142;
        title(dx,78,'0'+(i+1)+' '+name,memory[5]);
        for(const [j,k] of [i===0?0:i+1,i===0?1:i+2,8].entries()) {
            const sample=crop(get(current,k),(x-64)*s,(y-48)*s,128*s,96*s);
            assert.ok(new Set(sample.data).size>20);
            blit(board,sample,dx*s,(106+j*108)*s);
        }
    }
    for(const [i,label] of ['BEFORE','EARNED','CODA'].entries()) title(24,146+i*108,label);
    saveImage(resolve(out,'receipts-'+height+'.png'),board);
    const lamps=createImage(1088*s,364*s,0x17191e);
    for(const [i,[name,label]] of [['gallery-base','ORIGINAL'],['v2-ambient','AMBIENT'],[current,'LOCAL WARMTH']].entries()) {
        const room=get(name,0),dx=24+i*352;
        drawText(lamps,dx*s,24*s,label,memory[5],s*2);
        blit(lamps,crop(room,384*s,48*s,336*s,176*s),dx*s,56*s);
        blit(lamps,crop(room,390*s,308*s,336*s,96*s),dx*s,244*s);
    }
    saveImage(resolve(out,'lighting-'+height+'.png'),lamps);
}
