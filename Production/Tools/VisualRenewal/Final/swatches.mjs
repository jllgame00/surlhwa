// The Unity images and type are 1:1 native copies. Only swatches and specimen labels are drawn.
import {dirname,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {blit,createImage,crop,drawText,fillRect,loadImage,saveImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import {winter,oak,cloth,glass,steel,memory,paper} from './palette.mjs';
import assert from 'node:assert/strict';

const root=resolve(dirname(fileURLToPath(import.meta.url)),'../../..');
const {2:gallery,3:walk}=process.argv;
for(const h of [720,1080]) {
    const w=h*16/9, n=h/720, board=createImage(w,h,0x17191e);
    function get(path) {
        const image=loadImage(path);
        assert.equal(image.width,w); assert.equal(image.height,h);
        return image;
    }
    const room=get(resolve(gallery,'prince-intro-First-'+h+'.png'));
    const star=get(resolve(gallery,'act7-intro-24-0-'+h+'.png'));
    const visitor=get(resolve(walk,'arrival-050-'+h+'.png'));
    const old=label=>get(resolve(root,'Validation/PixelCoreV0/Baseline/'+h+'/'+label+'.png'));
    const bar=old('prepared-0-stir'), text=old('reaction-0');
    const label=(x,y,s,c=paper[5])=>drawText(board,x*n,y*n,s,c,2*n);
    const box=(x,y,w,h,c)=>fillRect(board,x*n,y*n,w*n,h*n,c);
    function sample(img,x,y,w,h,dx,dy) {
        const patch=crop(img,x*n,y*n,w*n,h*n);
        assert.ok(new Set(patch.data).size>20);
        blit(board,patch,dx*n,dy*n);
    }
    label(40,34,'SURLHWA   /   Q1     +     MATERIALS & CONTACT');
    label(1104,34,h+'P    1:1',memory[5]);
    box(40,66,1200,2,0x695446);
    const rows=[
        ['WINTER',winter,room,130,266],
        ['WALNUT',oak,room,368,322],
        ['LINEN',cloth,room,366,282],
        ['GLASS',glass,bar,746,316],
        ['PEWTER',steel,bar,644,322],
        ['MEMORY',memory,star,444,406],
    ];
    rows.forEach(([name,ramp,img,x,y],i)=>{
        const at=92+i*84;
        sample(img,x,y,144,66,40,at);
        label(208,at+6,name);
        ramp.forEach((tone,j)=>box(208+48*j,at+34,46,26,tone));
    });
    label(594,96,'Q1    /    SEAT, HANDS, WALK');
    sample(room,432,214,380,300,594,130);
    sample(visitor,352,214,248,300,992,130);
    label(594,464,'NATIVE TMP    /    17 + 21');
    sample(text,228,528,646,102,594,496);
    box(40,628,1200,2,0x695446);
    label(40,656,'MOVING PLANE    0.5 PX / AXIS');
    label(594,656,'FIXED ROOT    /    AUTHORED SEAT & CAST',memory[5]);
    saveImage(resolve(root,'Validation/VisualRenewal/grammar-'+h+'.png'),board);
}
