// Bind each pair to the same published position. Pixel-for-pixel checked native screenshots.
import assert from 'node:assert/strict';
import {mkdirSync,readFileSync} from 'node:fs';
import {join,resolve} from 'node:path';
import {loadImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {root} from './paint.mjs';
import {lossless} from './evidence.mjs';

const runs=resolve(process.argv[2]);
const validation=resolve(root,'../../../Validation');
const out=join(validation,'VisualRenewal/Reading');
mkdirSync(out,{recursive:true});
const states=name=>readFileSync(join(runs,name,'rooms.tsv'),'utf8').trim().split(/\r?\n/).map(x=>x.split('\t'));
const normal=states(process.argv[3]);
assert.deepEqual(normal,states(process.argv[4]));
assert.deepEqual(normal.map(r=>r[2]),['Intro','Choice','Intro','Brewing','Brewing','EndingReading','Complete','Result']);
assert.deepEqual(normal.map(r=>+r[3]),[0,0,1,1,6,7,7,1]);
assert.equal(normal[7][0],'result-after-service-24');
const pages={title:'opening',empty:'opening-codex',choice:normal[1][0],pair:normal[2][0],shelf:normal[4][0],
    journal:'act7-complete-codex',guide:'act7-complete-guide',settings:'act7-complete-settings',last:normal[6][0],result:normal[7][0]};
for(const height of [720,1080]) {
    function add(file,name) {
        const image=loadImage(file);
        assert.equal(image.height,height);
        assert.equal(image.width,height*16/9);
        lossless(file,join(out,name+'-'+height+'.webp'));
        return image.data;
    }
    for(const [key,label] of Object.entries(pages)) {
        const page=folder=>join(runs,folder,label+'-'+height+'.png');
        const a=add(page(process.argv[3]),key);
        const b=add(page(process.argv[4]),key+'-large');
        assert.ok(!Buffer.from(a).equals(Buffer.from(b)),key);
    }
    for(const [name,source] of [['title','menu'],['empty','codex-initial']])
        add(join(validation,'PixelCoreV0/Baseline',String(height),source+'.png'),name+'-before');
    console.log(height+'p · two original Windows captures and '+Object.keys(pages).length+' Play Mode pairs verified');
}
