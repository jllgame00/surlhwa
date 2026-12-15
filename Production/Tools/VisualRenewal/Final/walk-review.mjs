// Register the unmodified Unity crops by sample number, never by interpolating a pose.
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import {resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {blit,createImage,crop,loadImage,saveImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {lossless} from './evidence.mjs';

const production=fileURLToPath(new URL('../../../',import.meta.url));
const temp=resolve(production,'Temp/VisualRenewalFinal');
const out=resolve(production,'Validation/VisualRenewal');
const folders=['walk-reference','final-walk'].map(run=>resolve(temp,'Runs',run));
const observations=folders.map(folder=>readFileSync(resolve(folder,'samples.csv'),'utf8').trim().split(/\r?\n/)
    .slice(1).map(line=>line.split(',').filter((_,i)=>i!==4&&i!==5)));
// Exclude the two plane coordinates. Time, mesh and feet must match exactly.
assert.equal(observations[0].length,124);
assert.deepEqual(observations[1],observations[0]);
const report=execFileSync('python',['-B',resolve(production,'Tools/VisualRenewal/compare_walk.py'),...folders],
    {encoding:'utf8',windowsHide:true}).replaceAll('\r\n','\n');
const walk=JSON.parse(report);
mkdirSync(resolve(temp,'Review'),{recursive:true});
for(const height of [720,1080]) {
    const {before,after}=walk[height];
    assert.equal(after.held_pairs,55);
    assert.equal(after.worst_changed_percent,0);
    assert.ok(before.worst_changed_percent>0);
    const w=56*height/360,h=72*height/360;
    const atlas=createImage(w*8,h*16);
    for(let n=0;n<62;n++) for(const [i,folder] of folders.entries()) {
        const frame=loadImage(resolve(folder,height+'-'+String(n+1).padStart(3,'0')+'.png'));
        assert.equal(frame.width,w);
        assert.equal(frame.height,h);
        const x=(n%4*2+i)*w,y=Math.floor(n/4)*h;
        blit(atlas,frame,x,y);
        assert.deepEqual(crop(atlas,x,y,w,h).data,frame.data);
    }
    const file='walk-'+height;
    const source=resolve(temp,'Review',file+'.png');
    saveImage(source,atlas);
    lossless(source,resolve(out,'Cast',file+'.webp'));
    console.log(height,'62 matched frame pairs. Peak shimmer on',before.worst_pair.join('–'));
}
writeFileSync(resolve(out,'walk.json'),report);
