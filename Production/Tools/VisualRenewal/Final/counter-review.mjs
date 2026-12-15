import assert from 'node:assert/strict';
import {mkdirSync,readFileSync} from 'node:fs';
import {resolve} from 'node:path';
import {blit,createImage,crop,drawText,fillRect,loadImage,saveImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {memory,paper} from './palette.mjs';
import {root} from './paint.mjs';

const runs=resolve(process.argv[2]),current=process.argv[3],ref='v4-reference';
const out=process.argv[4] ? resolve(process.argv[4]) : resolve(runs,current);
mkdirSync(out,{recursive:true});
const get=(run,name)=>readFileSync(resolve(runs,run,name));
const supply=JSON.parse(readFileSync(root+'/../../../Content/Campaign/act7.json','utf8')).supply;
for(const file of ['counter.tsv','rooms.tsv']) assert.ok(get(current,file).equals(get(ref,file)),file);
const rows=get(current,'counter.tsv').toString().trim().split(/\r?\n/).map(line=>line.split('\t'));
assert.deepEqual(rows.slice(0,supply.length).map(r=>r[2]),supply);
assert.ok(rows.slice(0,supply.length).every(r=>r.slice(3,8).every(n=>Number(n)===0)));
for(const height of [720,1080]) {
    const s=height/720;
    function photo(run,name) {return loadImage(resolve(runs,run,name+'-'+height+'.png'));}
    const unique=run=>new Set(supply.map(id=>Buffer.from(photo(run,'bottle-'+id).data).toString('base64'))).size;
    assert.equal(unique(ref),1); assert.equal(unique(current),supply.length);
    const board=(w,h)=>createImage(w*s,h*s,0x17191e);
    const write=(img,x,y,text,c=paper[5],size=2)=>drawText(img,x*s,y*s,text,c,size*s);
    const save=(img,name)=>saveImage(resolve(out,name+'-'+height+'.png'),img);
    const bottles=board(924,316);
    write(bottles,22,22,'SURLHWA   /   22 SUPPLIES    +    '+height+'P    1:1');
    for(const [i,id] of supply.entries()) {
        const x=(i%11)*80+34,y=Math.floor(i/11)*130+54;
        blit(bottles,photo(current,'bottle-'+id),x*s,y*s);
        write(bottles,x+17,y+98,String(i+1).padStart(2,'0'),memory[5]);
    }
    save(bottles,'bottles');
    for(const [i,label] of ['empty','half','full'].entries()) {
        const volumes=[30,150,150,90].map(n=>n*i);
        for(let n=0;n<4;n++) {
            const row=rows.find(r=>r[0]===label+'-'+n);
            assert.equal(Number(row[1]),n);
            assert.deepEqual(row.slice(3,7).map(Number),volumes);
        }
    }
    const glasses=board(820,436);
    write(glasses,20,20,'SURLHWA    /    LIVE CONTAINERS    +    '+height+'P    1:1');
    for(const [j,label] of ['empty','half','full'].entries()) {
        const y=84+j*112;
        write(glasses,20,y+44,['0 ML','90 ML','180 ML'][j]);
        for(const [r,run] of [ref,current].entries()) {
            const x=124+r*350;
            if(!j) write(glasses,x,54,['ORIGINAL','RENEWED'][r],memory[5]);
            for(let i=0;i<4;i++) blit(glasses,crop(photo(run,label+'-'+i),314*s,56*s,72*s,100*s),(x+i*80)*s,y*s);
        }
    }
    save(glasses,'glass');
    const tools=board(1088,782);
    for(const [i,run] of [ref,current].entries()) {
        const x=22+532*i;
        write(tools,x,20,['ORIGINAL','RENEWED'][i]+'   /   '+height+'P    1:1');
        for(const [j,label] of ['held-pour','held-transfer','closed','held-strain','held-shaker_strain','iced'].entries()) {
            const y=52+j*120;
            blit(tools,crop(photo(run,label),0,48*s,512*s,112*s),x*s,y*s);
        }
    }
    save(tools,'tools');
    console.log(height+'p',rows.length,'matched rows,',unique(current),'unique bottles');
}
