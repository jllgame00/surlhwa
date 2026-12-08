import {PixelBuf} from '../../../../.agents/skills/pixelcore/assets/engine/gfx/pixelbuf.js';
import {paintSurface} from '../../../../.agents/skills/pixelcore/assets/engine/paint/form-surface.js';
import {shapeRect} from '../../../../.agents/skills/pixelcore/assets/engine/paint/form-shape.js';
import {formBevel} from '../../../../.agents/skills/pixelcore/assets/engine/paint/form-frame.js';

export const hex = (s) => s.trim().split(/\s+/).map(c => parseInt(c,16));
export const oak = hex('1b1920 261e21 332625 402d28 50372c 604130 714c35 83583b 966845 a9764e bd8a5c d29e6b');
export const brass = hex('463739 73513f 9a6c4e bb9266 dfb47b f6d397');
export const snow = hex('3c536b 4a657a 57778a 638596 7192a0 819eaa 91adb6 a2bcc1 b4c8c8 c8d5ce dce2d3');
export const greens = hex('212f3b 283d46 324e51 416762 5b8276 82a486 b0bb96');
export const linen = hex('4c424a 72606a 8a7980 a09795 c2b3a4 d8c6ac e5d6bb');
export function rng(seed) {
    return () => {seed = (Math.imul(1664525,seed)+1013904223)>>>0; return seed/4294967296;};
}
const clamp = (n,a,b) => Math.max(a,Math.min(b,n));
export function surface(w,h) {return new PixelBuf(w,h).brush({ztest:false});}
export function image(pb,alpha=false) {
    const data=new Uint8Array(pb.albedo);
    for(let i=0;i<data.length;i+=4) data[i+3]=!alpha || pb.aux[i] ? 255:0;
    return {width:pb.w,height:pb.h,data};
}

function frame(pb,x,y,w,h,index,soft=false) {
    const shape=shapeRect(x,y,w,h);
    paintSurface(pb,shape,formBevel(shape,{width:soft?2:1,profile:'chamfer',tilt:.8}),{
        ramp:oak,body:index,light:{unlit:true}
    },{ztest:false,shade:{light:[-.65,-.9],steps:2}});
}
function boards(w,h,boardWidth,seed,level,planked,rotate=false) {
    const pb=surface(w,h), random=rng(seed);
    const width=rotate?h:w, height=rotate?w:h, work=rotate?surface(width,height):pb;
    for(let y=0,j=0;y<height;y+=boardWidth,j++) {
        let x=-Math.floor(random()*50);
        while(x<width) {
            const length=planked?Math.round(62+random()*100):width+70;
            const tone=clamp(level+Math.round(random()*1.9)-1,2,8);
            const bh=Math.min(boardWidth,height-y);
            work.rect(x,y,length,bh,oak[tone]);
            work.hline(x,x+length-1,y,oak[Math.max(1,tone-1)]);
            if(random()>.7) work.hline(x+2,x+Math.round(length*.45),y+1,oak[tone+1]);
            if(planked) work.vline(x,y+1,y+bh-1,oak[tone-1]);
            // Long interrupted growth rings share the direction of the board.
            for(let i=0;i<length*bh/145;i++) {
                const gx=x+2+Math.floor(random()*(length-4)), gy=y+2+Math.floor(random()*Math.max(1,bh-4));
                const run=Math.min(x+length-2-gx,4+Math.floor(random()*24));
                if(run<2) continue;
                const step=random()<.58?-1:1;
                work.hline(gx,gx+run,gy,oak[tone+step]);
                if(run>12 && gy+1<y+bh-1) work.hline(gx+run-6,gx+run+1,gy+1,oak[tone+step]);
            }
            if(bh>=7 && length>=40 && random()>.30) {
                const kx=x+13+Math.floor(random()*(length-28)), ky=y+Math.floor(bh/2);
                work.hline(kx-7,kx-3,ky+1,oak[tone-1]);
                work.hline(kx-2,kx+2,ky,oak[tone-2]);
                work.hline(kx+3,kx+7,ky-1,oak[tone-1]);
                work.hline(kx-2,kx+3,ky+2,oak[tone+1]);
            }
            x+=length;
        }
    }
    if(rotate) for(let y=0;y<h;y++) for(let x=0;x<w;x++) pb.put(x,y,work.colorAt(y,x));
    return pb;
}
function carvedPanels(w,h,bays,seed) {
    const pb=boards(w,h,9,seed,4,false,true), random=rng(seed);
    const pitch=(w-4)/bays;
    for(let i=0;i<bays;i++) {
        const x=Math.round(2+i*pitch), right=Math.round(2+(i+1)*pitch)-1;
        frame(pb,x,2,right-x+1,h-4,4);
        frame(pb,x+2,4,right-x-3,h-8,2);
        frame(pb,x+4,6,right-x-7,h-12,5,true);
        for(let k=0;k<5;k++) {
            const sx=x+6+Math.floor(random()*(right-x-14)),sy=8+Math.floor(random()*(h-17));
            pb.hline(sx,Math.min(right-5,sx+2+Math.floor(random()*7)),sy,oak[4]);
        }
        const cx=(x+right)>>1,cy=h>>1;
        pb.line(cx-3,cy,cx,cy-2,oak[6]); pb.line(cx,cy-2,cx+3,cy,oak[6]);
        pb.line(cx-3,cy+1,cx,cy+3,oak[3]); pb.line(cx,cy+3,cx+3,cy+1,oak[3]);
        if(i===1||i===bays-2) pb.hline(cx,cx+1,cy,brass[2]);
    }
    pb.rect(0,0,w,2,oak[2]); pb.hline(0,w-1,h-3,oak[6]); pb.rect(0,h-2,w,2,oak[1]);
    return pb;
}
function ledge(w,h,seed,rotate=false) {
    const pb=boards(w,h,rotate?9:8,seed,7,false,rotate);
    if(rotate) {
        pb.vline(1,0,h-1,oak[4]); pb.vline(w-3,0,h-1,oak[9]); pb.vline(w-2,0,h-1,oak[4]);
    } else {
        pb.hline(0,w-1,1,oak[4]); pb.hline(0,w-1,h-3,oak[9]); pb.hline(0,w-1,h-2,oak[5]);
    }
    return pb;
}
export function makeMaps(bakeLighting=true) {
    const rear=boards(308,66,17,285,4,false,true);
    // Joinery at the wall ends and beside the reserved central memory bay.
    for(const x of [3,45,115,190,263,301]) {
        frame(rear,x,0,5,66,5); rear.vline(x+1,0,65,oak[7]);
    }
    rear.rect(0,0,308,3,oak[2]); rear.rect(0,60,308,6,oak[3]); rear.hline(0,307,61,oak[6]);
    const maps={
        Floor:boards(308,196,12,197,4,true), Rear:rear, Top:ledge(256,34,311),
        ReturnTop:ledge(35,118,907,true), Panels:carvedPanels(248,28,8,655),
        SidePanels:carvedPanels(115,28,4,617)
    };
    if(!bakeLighting) return maps;
    // The production URP unlit materials need actual lamp falloff in the texture.
    // These are local UV light fields. The outside, character and UI never enter the bake.
    const lightRim=hex('211c22 342326 462c25 593627 70452b 89542e 9f6537 b47940 ca8c4b dc9f58 e8b575 f0c796');
    const woodIndex=new Map(oak.map((c,i)=>[c,i]));
    function illuminate(pb,localLight,ambient) {
        for(let y=0;y<pb.h;y++) for(let x=0;x<pb.w;x++) {
            const color=pb.colorAt(x,y),index=woodIndex.get(color);
            if(index===undefined) continue;
            const glow=clamp(localLight((x+.5)/pb.w,(y+.5)/pb.h),0,1);
            const position=clamp(index+ambient+glow*1.8,0,11);
            const i=Math.floor(position),j=Math.min(11,i+1),fraction=Math.round((position-i)*3)/3;
            const warmth=Math.round(glow*3)/3;
            const value=[16,8,0].map(s=>{
                const tone=k=>((oak[k]>>>s)&255)*(1-warmth)+((lightRim[k]>>>s)&255)*warmth;
                return Math.round(tone(i)*(1-fraction)+tone(j)*fraction);
            });
            pb.put(x,y,(value[0]<<16)|(value[1]<<8)|value[2]);
        }
    }
    const pool=(x,y,cx,cy,rx,ry)=>Math.exp(-(((x-cx)/rx)**2+((y-cy)/ry)**2));
    illuminate(maps.Rear,(u,v)=>pool(u,v,.068,.27,.085,.46)+pool(u,v,.931,.27,.085,.46),-1.25);
    illuminate(maps.Floor,(u,v)=>.30*pool(u,v,.14,.15,.19,.26)+.32*pool(u,v,.86,.22,.17,.26),-1.35);
    illuminate(maps.Top,(u,v)=>.54*pool(u,v,.15,.00,.22,1.20)+.36*pool(u,v,.90,.2,.17,1.16),-1.20);
    illuminate(maps.ReturnTop,(u,v)=>.83*pool(u,v,.4,.09,1,.28)+.33*pool(u,v,.45,.43,.65,.19),-1.25);
    illuminate(maps.Panels,(u,v)=>.30*pool(u,v,.18,.32,.25,.53),-.55);
    illuminate(maps.SidePanels,(u,v)=>.30*pool(u,v,.58,.20,.44,.75),-.8);
    return maps;
}
