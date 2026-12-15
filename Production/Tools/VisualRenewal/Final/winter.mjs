import {clamp,hex,mix,paint,pool,rng,surface} from './paint.mjs';

// Both axes of Unity's built-in cube top run opposite to the cutaway face mesh.
const snow=hex('28394f 354a60 415870 4b637b 546e85 5f7990 6c879c 7a94a6 8ca2b3 9bb1bf adc2ca c1d2d4 d0dad6');
const ramp=(f)=>{
    f=clamp(f,0,snow.length-1);
    return mix(snow[Math.floor(f)],snow[Math.ceil(f)],Math.round(f%1*3)/3);
};
const scale=24,w=42*scale;
const ground=surface(w,w),r=rng(6581);
const worldX=x=>Math.round((x+21)*scale);
const worldZ=z=>Math.round((z+20.2)*scale);
const grade=new Float32Array(w*w);
for(let y=0;y<w;y++) for(let x=0;x<w;x++) {
    const px=x/scale-21,pz=y/scale-20.2;
    const drift=pz+1.3*Math.sin(px*.51+pz*.27)+.23*Math.sin(px*2.1-pz*.4);
    grade[y*w+x]=3.65+.34*Math.cos(drift*1.1)+.22*Math.sin(drift*2.2)+
        1.35*pool(px,pz,2,-3,8,4)+1.28*pool(px,pz,-6,-3.4,4,3.9)-
        1.35*pool(px,pz,4,6.8,6,4)-1.26*pool(px,pz,-8,4,4.5,5);
}
// A few wind-scoured lips. Broken long runs keep the outer field calm.
function drift(cx,cy,rx,ry,v,slope) {
    for(let u=-rx;u<=rx;u++) {
        const x=cx+u, y=cy+Math.round(u*slope+Math.sin(u*.13));
        const n=Math.floor(ry*(1-(u/rx)**2));
        for(let j=-1;j<n;j++) grade[(y+j)*w+x]+=j<0?-v*.52:j===0?v:v*.52;
    }
}
for(let i=0;i<124;i++) {
    const x=worldX(r()*23-11.5),y=worldZ(r()*22-10);
    const run=Math.floor(r()*31)+8;
    drift(x,y,run,Math.floor(r()*7)+2,.23+r()*.48,.16);
    if(i%3===0) drift(x+12,y+8,run>>1,3,.55,.12);
}
const forms=[
    [-6.25,2.9,.89,.35], [6.12,2,.81,.34], [-6,6.9,1.42,.5], [5.8,7.8,1.27,.4],
    [-7.34,2.69,1.24,.52], [7.18,2.71,1.25,.58],
    [-5.85,-.7,.8,.28],[5.8,-1.3,.7,.23],[-5,-4,.81,.24],[5.15,-3.7,.84,.22],
    [-6.55,-2.4,.78,.21],[6.6,6.5,.58,.2],[-5.25,-2.51,.28,.18],[5.25,-2.51,.28,.18]
];
for(const [px,pz,rx,ry] of forms) {
    const cx=worldX(px),cy=worldZ(pz),a=rx*scale,b=ry*scale;
    for(let x=-Math.ceil(a*2.4);x<=a*2.4;x++) for(let y=-Math.ceil(b*2);y<=b*2;y++) {
        const t=(cy+y)*w+cx+x;
        grade[t]-=2.45*pool(x,y,0,0,a,b)+.57*pool(x,y,-a*.62,b*.6,a*1.6,b*1.3);
        if(y<=-b*.6 && Math.abs(x)<a*.7) grade[t]+=.38;
    }
    drift(cx+4,Math.round(cy-b*1.2),Math.ceil(a*.9),3,1.1,.12);
}
for(let y=0;y<w;y++) for(let x=0;x<w;x++) {
    const px=x/scale-21,pz=y/scale-20.2,ax=Math.abs(px);
    const bank=pool(ax,pz,4.98,0,.62,3.8)+pool(px,pz,0,-2.88,5,.5);
    const threshold=Math.max(0,1-Math.abs(px+4.2-(pz+3.5)*.45)/.65)*clamp(-pz-2.8);
    let c=ramp(grade[y*w+x]-.71*threshold-1.16*bank);
    const amber=pool(ax,pz,5.25,-2.51,.83,1.22)+.12*pool(px,pz,0,-3.1,3.4,.89);
    const warmth=Math.round(amber*11);
    if(warmth>0) c=mix(c,0xffb865,warmth*.05);
    ground.put(w-1-x,y,c);
}
paint('Room','Snowfield',ground);

function cap(name,w,h,side,seed) {
    const roll=rng(seed), b=surface(side?h:w,side?w:h);
    for(let x=0;x<w;x++) {
        const ridge=Math.round(Math.sin(x*.12)+Math.sin(x*.29+seed)*.65);
        const l=1.2*Math.sin(x*.057+seed)+.5*Math.sin(x*.17);
        for(let y=0;y<h;y++) {
            const edge=y-ridge;
            let k=edge<=0?7.7:edge<3?8.4:edge<h-3?9.3:edge<h-2?9.9:edge<h-1?9.2:8.7;
            k+=.72*l;
            if(y<ridge && x>7 && x<w-8) continue;
            if(!side && w<120 && x<16) k-=.45;
            const c=ramp(k);
            b.put(side?y:x,side?x:y,c);
        }
    }
    for(let x=2;x<w-7;) {
        const y=3+Math.floor(roll()*(h-6));
        const z=Math.min(w-1,x+Math.floor(roll()*13)+4),v=ramp(9.3+roll()*.8);
        if(side) b.vline(y,x,z,v); else b.hline(x,z,y,v);
        x=z+Math.floor(roll()*9)+4;
    }
    paint('Room',name,b,true);
}
cap('UpperSill',318,10,false,418);
cap('SnowBank',208,12,true,13);
cap('Threshold',91,12,false,22);
const edge=surface(96,5);
for(let x=0;x<96;x++) for(let y=0;y<5;y++) edge.put(x,y,ramp(8.6-y*.89+.67*Math.sin(x*.16+.3*y)));
paint('Room','BlueEdge',edge);

for(const raised of [true,false]) {
    const b=surface(16,32),base=raised?7:5.7;
    for(let y=1;y<31;y++) {
        const width=Math.round((raised?6:7)*Math.sqrt(1-((y-16)/16)**2)+Math.sin(y*.39));
        for(let j=-width;j<width;j++) {
            const t=j+width;
            const k=base+(t<3?.32:t<5?.6:0)+.42*Math.sin(y*.25);
            b.put(j+8,y,ramp(k));
        }
    }
    paint('Room',raised?'CrestAlpha':'DriftAlpha',b,true);
}
for(const [name,k,skew] of [['TreadLeft',2.9,-1],['TreadRight',3.2,1],['Scuff',4.8,1]]) {
    const b=surface(8,15);
    for(let y=0;y<15;y++) {
        if(y===5||y===6||k>4&&y<4) continue;
        const n=y===0||y===14?1:y<7?2:3;
        const p=3+(y<5?0:1)+(y<8?skew:0);
        for(let j=-n;j<n;j++) b.put(p+j,y,ramp(k+(j===-n||y===0||y===7?1.6:y>10?-.35:0)));
    }
    paint('Room',name+'Alpha',b,true);
}
const slate=surface(160,5);
for(let x=0;x<160;x++) for(let y=0;y<5;y++) {
    const k=x%19===0?0:y===0?5:y===1?3:y===4?0:1;
    slate.put(x,y,ramp(k+.55*Math.sin(.15*x)));
}
paint('Room','StoneStep',slate);
