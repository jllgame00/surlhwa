// Authoring only. The Player uses the checked-in colour maps through Unity's importers.
import assert from 'node:assert/strict';
import {dirname,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {mkdirSync,readFileSync,existsSync,writeFileSync} from 'node:fs';
import {encodePNG,decodePNG} from '../../../../.agents/skills/pixelcore/scripts/lib/png.mjs';
import {image} from '../Environment/surfaces.mjs';
export {surface,hex,rng} from '../Environment/surfaces.mjs';

export const root=resolve(dirname(fileURLToPath(import.meta.url)),'../../../Unity/Assets/Surlhwa');
export const clamp=(x,a=0,b=1)=>Math.max(a,Math.min(b,x));
export const pool=(x,y,cx,cy,rx,ry)=>Math.exp(-(((x-cx)/rx)**2+((y-cy)/ry)**2));
export function mix(a,b,t) {
    let c=0;
    for(const s of [16,8,0]) c|=Math.round(((a>>>s)&255)*(1-t)+((b>>>s)&255)*t)<<s;
    return c;
}
export function paint(group,name,pb,alpha=false) {
    const dir=resolve(root,'Renewal',group);
    const verify=process.argv.includes('--check');
    if(!verify) mkdirSync(dir,{recursive:true});
    const asset=resolve(dir,name+'.png'), pixels=image(pb,alpha);
    const colors=new Set(new Uint32Array(pixels.data.buffer));
    assert.ok(colors.size>1 && colors.size<=256,name+' '+colors.size);
    const buffer=encodePNG(pixels);
    if(verify) assert.ok(readFileSync(asset).equals(buffer),'Source mismatch: '+asset);
    else if(!existsSync(asset)||!readFileSync(asset).equals(buffer)) writeFileSync(asset,buffer);
    const imported=decodePNG(readFileSync(asset));
    assert.deepEqual(Buffer.from(imported.data),Buffer.from(pixels.data));
    console.log(verify ? group+'/'+name+'.png' : name,pb.w+'x'+pb.h,colors.size,buffer.length);
}
