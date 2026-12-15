// Compare production-camera pixels at the same point in a presentation-only replay.
import assert from 'node:assert/strict';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import {resolve} from 'node:path';
import {blit,createImage,crop,drawText,loadImage,saveImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {memory,paper} from './palette.mjs';
import {root} from './paint.mjs';

const runs=resolve(process.argv[2]),current=process.argv[3],ref='v5-baseline';
const out=resolve(process.argv[4]??root+'/../../../Validation/VisualRenewal/Cast');
mkdirSync(out,{recursive:true});
const cast=[[18,'COAT'],[21,'BUN'],[5,'PRINCE'],[17,'CHUNHYANG'],[19,'MONGRYONG'],
            [26,'QUIXOTE'],[30,'HAMLET'],[33,'FAUST'],[38,'SIM CHEONG'],[44,'ODYSSEUS']];
const read=(dir,file)=>readFileSync(resolve(runs,dir,file),'utf8').trim();
const frames=dir=>{
    const [head,...entries]=read(dir,'cast.csv').split(/\r?\n/).map(l=>l.split(','));
    return entries.map(row=>Object.fromEntries(head.map((k,i)=>[k,row[i]])));
};
assert.equal(read(ref,'rooms.tsv'),read(current,'rooms.tsv'));
const baseline=frames(ref),live=frames(current);
const result={selection:'Play Mode samples over earned rooms. Two RGB levels of tolerance. The low front cap may cover the lowest 16 or 24 pixels above the foot. Offscreen poses are excluded.',heights:[]};
for(const height of [720,1080]) {
    const sample=group=>group.filter(r=>Number(r.height)===height);
    const now=sample(live),before=sample(baseline);
    const solo=records=>records.filter(r=>Number(r.slot)!==24);
    const standing=records=>solo(records).map(r=>[r.shot,r.slot,r.material,r.mesh,r.footX,r.footY]);
    assert.deepEqual(standing(before),standing(now));
    assert.ok(now.length>350);
    assert.ok(now.every(r=>Number(r.aboveAnkles)===0));
    assert.ok(now.some(r=>r.material==='PrinceSideQuarter'&&r.shot==='in86'&&Number(r.hidden)===0));
    const turn=(rows,slot)=>rows.find(r=>r.shot==='in72'&&Number(r.slot)===slot);
    const pairs=now.filter(r=>Number(r.slot)===24);
    const gap=pairs.filter(r=>r.actor.endsWith('Chunhyang')).map(a=>{
        const b=pairs.find(r=>r.shot===a.shot&&r.actor.endsWith('Mongryong'));
        assert.ok(b);
        return Number(b.footX)-Number(a.footX);
    });
    const scale=height/720;
    assert.ok(Math.min(...gap)>46*scale);
    const shots=rows=>rows.filter(r=>Number(r.aboveAnkles)>0).length;
    const stats={height,samples:now.length,originalSamples:before.length,aboveAnklesDifferences:{before:shots(before),now:shots(now)},
        allSoloFootCoordinatesAndSourceNamesMatched:true,minimumSharedFrameSpacingPx:Number(Math.min(...gap).toFixed(2)),
        samplesWithDifferencesAtFeet:now.filter(r=>Number(r.hidden)>0).length,turns:[]};
    result.heights.push(stats);
    const sheet=createImage(964*scale,988*scale,0x17191e);
    const title=(x,y,t,c=paper[5])=>drawText(sheet,x*scale,y*scale,t,c,2*scale);
    title(20,18,'SURLHWA   /   '+height+'P    1:1      TURN BEFORE     TURN AFTER     SEATED');
    for(const [i,[id,name]] of cast.entries()) {
        const x=20+(i%2)*472,y=58+Math.floor(i/2)*186;
        title(x,y,name,memory[5]);
        stats.turns.push({slot:id,actor:name,originalHiddenAboveAnkles:Number(turn(before,id).aboveAnkles),hiddenAboveAnkles:Number(turn(now,id).aboveAnkles)});
        for(const [n,[run,shot]] of [[ref,'in72'],[current,'in72'],[current,'in86']].entries()) {
            const picture=loadImage(resolve(runs,run,id+'-'+shot+'-'+height+'.png'));
            assert.equal(picture.height,184*scale);
            blit(sheet,crop(picture,16*scale,32*scale,146*scale,144*scale),(x+n*152)*scale,(y+24)*scale);
        }
    }
    saveImage(resolve(out,'cast-'+height+'.png'),sheet);
    console.log(height,stats.samples,stats.aboveAnklesDifferences,'pair gap',stats.minimumSharedFrameSpacingPx);
}
const pair=createImage(1100,824,0x17191e);
for(const [i,run] of [ref,current].entries()) {
    const x=20+i*540;
    drawText(pair,x,18,(i?'RENEWED':'ORIGINAL')+'    /    720P    1:1',paper[5],2);
    for(const [j,[shot,left]] of [['in17',0],['in44',110],['in86',152],['out48',0]].entries()) {
        const photo=loadImage(resolve(runs,run,'pair-'+shot+'.png'));
        blit(pair,crop(photo,left,[0,32,68,0][j],520,186),x,52+190*j);
    }
}
saveImage(resolve(out,'together.png'),pair);
writeFileSync(resolve(out,'visibility.json'),JSON.stringify(result,null,2)+'\n');
