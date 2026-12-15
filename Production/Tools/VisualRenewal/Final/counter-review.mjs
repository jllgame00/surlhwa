import assert from 'node:assert/strict';
import {mkdirSync,readFileSync,writeFileSync} from 'node:fs';
import {resolve} from 'node:path';
import {blit,createImage,crop,drawText,loadImage,saveImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {memory,paper} from './palette.mjs';
import {root} from './paint.mjs';

const runs=resolve(process.argv[2]),current=process.argv[3],ref='v4-reference';
const out=process.argv[4] ? resolve(process.argv[4]) : resolve(runs,current);
mkdirSync(out,{recursive:true});
const get=(run,name)=>readFileSync(resolve(runs,run,name));
const supply=JSON.parse(readFileSync(root+'/../../../Content/Campaign/act7.json','utf8')).supply;
for(const file of ['counter.tsv','rooms.tsv']) assert.ok(get(current,file).equals(get(ref,file)),file);
const rows=get(current,'counter.tsv').toString().split(/\r?\n/).filter(Boolean).map(line=>line.split('\t'));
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
    const tools=board(1088,1144);
    for(const [i,run] of [ref,current].entries()) {
        const x=22+532*i;
        write(tools,x,20,['ORIGINAL','RENEWED'][i]+'   /   '+height+'P    1:1');
        for(const [j,label] of ['held-pour','held-transfer','closed','held-strain','held-shaker_strain','iced'].entries()) {
            const y=52+j*180;
            blit(tools,photo(run,label),x*s,y*s);
        }
    }
    save(tools,'tools');
    if(process.argv[4]) {
        const gesture=board(872,624);
        const actions=[
            ['placing-ice','ICE',180],['stir-12','STIR',180],['stir-0','STIR',180],['gentle','GENTLE',238],
            ['shake-0','SHAKE',290],['shake-1','SHAKE',290],['float-contact','FLOAT',238],['float-release','RELEASE',238]];
        for(const [i,[name,label,left]] of actions.entries()) {
            const x=20+i%4*210,y=18+Math.floor(i/4)*194;
            write(gesture,x,y,label,memory[5]);
            blit(gesture,crop(photo(current,name),left*s,24*s,198*s,160*s),x*s,(y+24)*s);
        }
        write(gesture,20,408,'CONTACT    /    '+height+'P    1:1');
        for(const [i,name] of ['held-strain','held-shaker_strain','held-transfer','held-pour'].entries()) {
            const x=20+i*210,left=[216,252,158,116][i];
            blit(gesture,crop(photo(current,name),left*s,0,198*s,170*s),x*s,434*s);
        }
        save(gesture,'contact');
        function changed(a,b,check) {
            let n=0;
            for(let i=0;i<a.data.length;i+=4) {
                if([0,1,2].every(c=>Math.abs(a.data[i+c]-b.data[i+c])<=2))continue;
                check(i/4%a.width,Math.floor(i/4/a.width));
                n++;
            }
            return n;
        }
        const bowl=(k,n)=>crop(photo(current,k+'-'+n),318*s,52*s,70*s,100*s);
        const samples=['rocks','cocktail','tumbler','flute'].map((glass,n)=>{
            const empty=bowl('empty',n);
            const count=k=>changed(empty,bowl(k,n),(_,y)=>{
                if(n===1||n===3)assert.ok(y+52*s<=120*s,glass+' stem changed');
            });
            const half=count('half'),full=count('full');
            assert.ok(half>100*s*s && full>half*1.2,glass);
            return {glass,changedPixelsAt90Ml:half,changedPixelsAt180Ml:full};
        });
        const original=changed(photo(ref,'float-low'),photo(ref,'float-high'),()=>{});
        assert.equal(original,0);
        const renewed=changed(photo(current,'float-low'),photo(current,'float-high'),(x,y)=>{
            assert.ok(x>=332*s&&x<=371*s&&y>=98*s&&y<=140*s,'Only the measured bowl may change');
        });
        assert.ok(renewed>30*s*s);
        const low=rows.find(x=>x[0]==='float-low').slice(1);
        assert.deepEqual(low,rows.find(x=>x[0]==='float-high').slice(1));
        const file=resolve(out,'counter-'+height+'.json');
        writeFileSync(file,JSON.stringify({height,matchedRows:rows.length,uniqueBottles:unique(current),samples,
            float:{ml:Number(low[5]),layers:Number(low[6]),original,renewed}},null,2)+'\n');
        const layers=board(648,184);
        for(const [i,run] of [ref,current].entries()) for(const [j,name] of ['low','high'].entries()) {
            const x=18+156*(i*2+j);
            write(layers,x,18,(i?'NEW ':'OLD ')+name.toUpperCase());
            const shot=crop(photo(run,'float-'+name),286*s,58*s,136*s,104*s);
            blit(layers,shot,x*s,52*s);
        }
        save(layers,'float');
    }
    console.log(height+'p',rows.length,'matched rows,',unique(current),'unique bottles');
}
