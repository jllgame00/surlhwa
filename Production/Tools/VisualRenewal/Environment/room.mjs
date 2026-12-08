import {surface,makeMaps,hex,oak,brass,snow,greens,linen,rng} from './surfaces.mjs';

const W=640,H=360;
const maps=makeMaps(false);
const radians=Math.PI/180, pitch=38*radians,yaw=28*radians,scale=H/9.7;
// Orthographic basis of the fixed Q1 camera. Positive Y points up in Unity.
export function project(x,y,z) {
    z-=.65; y-=.50;
    return [W/2+(x*Math.cos(yaw)+z*Math.sin(yaw))*scale,
        H/2+(x*Math.sin(yaw)*Math.sin(pitch)-z*Math.cos(yaw)*Math.sin(pitch)-y*Math.cos(pitch))*scale];
}
const clip=(n,a,b)=>Math.max(a,Math.min(b,n));
const flame=hex('382e39 6d4b40 a7714a d49960 f3c479 ffe2a4 fff0c2');
const spruce=hex('2e4053 344e60 3d5e6b 4e7280 668798 80a2ae a2b8bc c0d0cb');
const grey=hex('343849 43505e 566672 687b80 839697 a2b3ac c2c9b9');
const teal=hex('283a43 304e54 376864 478377 72a895 a2c1a7');
const skin=hex('674442 93615a b7836c dab197 f0cba4 ffdfb0');
const hair=hex('262433 34303d 423843 55414a 684e51 8c6961');
const gold=hex('795044 a36a49 c78e58 e4af68 f6cd87 fbe2a1');
function quad(pb,a,b,c,d,col) {pb.poly([a,b,c,d],col);}
function face(pb,origin,endU,endV,map,nx,ny) {
    const a=project(...origin),b=project(...endU),d=project(...endV),u=[b[0]-a[0],b[1]-a[1]],v=[d[0]-a[0],d[1]-a[1]];
    const c=[b[0]+v[0],b[1]+v[1]],det=u[0]*v[1]-v[0]*u[1]; if(Math.abs(det)<.1) return;
    const xs=[a[0],b[0],c[0],d[0]],ys=[a[1],b[1],c[1],d[1]];
    for(let y=Math.max(0,Math.floor(Math.min(...ys))); y<=Math.min(H-1,Math.ceil(Math.max(...ys)));y++) {
        for(let x=Math.max(0,Math.floor(Math.min(...xs))); x<=Math.min(W-1,Math.ceil(Math.max(...xs)));x++) {
            const dx=x+.5-a[0],dy=y+.5-a[1],s=(dx*v[1]-dy*v[0])/det,t=(u[0]*dy-u[1]*dx)/det;
            if(s<0||s>=1||t<0||t>=1) continue;
            const tx=Math.min(map.w-1,s*map.w|0),ty=Math.min(map.h-1,t*map.h|0),color=map.colorAt(tx,ty);
            const across=map.colorAt(Math.min(map.w-1,tx+1),ty)&255,along=map.colorAt(tx,Math.min(map.h-1,ty+1))&255;
            pb.put(x,y,color);
            pb.setNormal(x,y,clip(nx+((color&255)-across)*.003,-.9,.9),clip(ny+((color&255)-along)*.004,-.9,.9));
        }
    }
}
function block(pb,x0,x1,y0,y1,z0,z1,top,front,side) {
    const p=(x,y,z)=>project(x,y,z);
    const depth=.46+(z0+z1)*.007;
    const fs=(coords,material,nx,ny)=>{
        const [a,b,d]=coords;
        pb.brush({z:depth,nx,ny,occ:0,emis:0,mat:{receive:1,gloss:.06}});
        if(typeof material==='number'){
            const aa=p(...a),bb=p(...b),dd=p(...d);
            quad(pb,aa,bb,[bb[0]+dd[0]-aa[0],bb[1]+dd[1]-aa[1]],dd,material);
        } else face(pb,a,b,d,material,nx,ny);
    };
    fs([[x1,y1,z1],[x1,y1,z0],[x1,y0,z1]],side,.80,-.12);
    fs([[x0,y1,z0],[x1,y1,z0],[x0,y0,z0]],front,-.34,.41);
    fs([[x0,y1,z1],[x1,y1,z1],[x0,y1,z0]],top,0,-.76);
    pb.brush({nx:0,ny:0,mat:0});
}
function worldLine(pb,a,b,col,width=1) {pb.line(...project(...a),...project(...b),col,width);}
function ellipseAt(pb,x,y,z,rx,ry,col) {pb.ellipse(...project(x,y,z),rx,ry,col);}

const field=hex('475b73 4b6077 50667c 556c81 597286 5e788a 657e90 6c8494 738b99 7a929f 829aa4 89a1a9 91a8ae 9ab0b4 a4b8bb');
function winter(pb) {
    const random=rng(891);
    // Cool wind scours lie in low, discontinuous bands. Keep the open approach calm.
    for(let y=0;y<H;y++) for(let x=0;x<W;x++) {
        const tide=Math.sin((y+x*.14)/19+.55*Math.sin(x/72)+.3*Math.cos(x/27))*.42+Math.sin((y-x*.07)/59)*.33;
        const roomShadow=Math.exp(-(((x-312)/202)**2+((y-190)/72)**2));
        const body=5.3+y/H*3.5+x/W*.65+tide*1.6-roomShadow*1.7;
        pb.brush({z:.67-y/H*.15,nx:.12+tide*.06,ny:-.40-tide*.15});
        pb.put(x,y,field[clip(Math.round(body),0,12)]);
    }
    const chalk=surface(W,H);
    for(let k=0;k<65;k++) {
        const x=random()*W,y=random()*H,len=7+random()*31;
        const i=field.indexOf(pb.colorAt(x|0,y|0));
        if(i<0)continue;
        const h=(1+random()*2)|0;
        chalk.poly([[x,y],[x+len*.20,y-h],[x+len*.55,y-h-1],[x+len,y-h-1],[x+len*.5,y-h],[x+len*.12,y+1]],field[Math.min(14,i+1)]);
        if(k%3===0) chalk.line(x+len*.22,y-h,x+len*.54,y-h-1,field[Math.min(14,i+2)]);
    }
    tracks(chalk);
    for(let y=0;y<H;y++) for(let x=0;x<W;x++)
        if(chalk.has(x,y)) pb.tint(x,y,chalk.colorAt(x,y));
}
function snowbank(pb,x,y,w,h,seed) {
    const random=rng(seed);
    pb.ellipse(x,y+1,w*.53,h*.36,snow[3]);
    for(let i=0;i<5;i++) {
        const xx=x+(i/4-.5)*w*.68,yy=y+Math.sin(i*2)*h*.12,hh=(.24+random()*.39)*h,ww=(.17+random()*.10)*w;
        const points=[[xx-ww,yy],[xx-ww*.65,yy-hh*.56],[xx-ww*.15,yy-hh],[xx+ww*.30,yy-hh*.92],[xx+ww,yy],[xx+ww*.34,yy+hh*.25]];
        pb.poly(points,grey[2]); pb.poly([points[0],points[1],points[2],points[3],[xx+ww*.68,yy-hh*.30],[xx+ww*.08,yy-hh*.40],[xx-ww*.30,yy-hh*.32]],snow[8]);
        pb.line(xx-ww*.39,yy-hh*.68,xx-ww*.08,yy-hh*.89,snow[9]);
    }
}
function pine(pb,x,y,h,seed,far=false) {
    const rnd=rng(seed),ramp=far?spruce.slice(1):spruce;
    const tone=i=>ramp[Math.min(ramp.length-1,i)],width=h*.255;
    pb.ellipseRot(x+h*.09,y+h*.015,width*.98,h*.028,.10,field[4]);
    pb.rect(x-1,y-h*.36,3,h*.36,tone(0));
    // Work up from the lower boughs so each snow-loaded upper fork overlaps the darker hanging needles.
    for(let i=9;i>=0;i--) {
        const f=i/9,ty=y-h+h*(.03+f*.65),rw=width*(.09+.91*Math.pow(f,.8));
        for(const sign of [1,-1,0]) {
            const rootX=x+(rnd()-.5)*h*.045;
            const reach=sign ? sign*rw*(.80+rnd()*.31) : (.3-rnd()*.6)*rw;
            const hang=h*(.065+.15*f)*(.9+rnd()*.21)*(sign?1:1.34);
            const p=(along,down)=>[rootX+reach*along,ty+hang*down];
            pb.brush({z:.55,nx:sign*.34,ny:.15});
            const outer=[p(0,0),p(.25,.33),p(.54,.58),p(.82,.76),p(1,.98),p(.87,.92),p(.92,1.08),p(.72,.95),p(.68,1.12),p(.55,1.0),p(.48,1.22),p(.40,1.04),p(.24,1.11),p(.12,.92),p(-.15,1.03),p(-.18,.62)];
            pb.poly(outer,tone(sign===1?0:1));
            pb.poly([p(-.12,.03),p(.26,.34),p(.50,.54),p(.78,.69),p(.91,.84),p(.70,.78),p(.55,.90),p(.39,.71),p(.27,.79),p(.06,.55),p(-.12,.61)],tone(sign===1?3:4));
            pb.brush({ny:-.55});
            pb.poly([p(-.08,.03),p(.31,.37),p(.49,.52),p(.76,.67),p(.68,.70),p(.52,.67),p(.43,.74),p(.32,.57),p(.18,.58),p(-.08,.36)],tone(sign===1?5:6));
            if(f>.48 && sign!==0) {
                const m=p(.52,.91),n=p(.64,1.12);pb.line(...m,...n,tone(2));
            }
        }
    }
    pb.brush({nx:0,ny:0});
}
function tracks(pb) {
    const random=rng(244);
    for(let i=0;i<27;i++) {
        const x=-13+i*4.55+(i%2?0:3.2)+Math.sin(i/4.8)*2,y=305-i*3.58+(i%2?0:3.8),sw=2.8+random()*.5;
        pb.ellipseRot(x,y,sw,1.5,-.64,snow[4]);
        pb.line(x-1,y+2,x+1,y+1,snow[7]);
    }
}
function lantern(pb,x,y,scale=1) {
    const shape=(arr,c)=>pb.poly(arr.map(([a,b])=>[x+a*scale,y+b*scale]),c);
    shape([[-3,0],[-4,-2],[-3,-11],[-1,-13],[1,-13],[4,-10],[3,-2],[2,0]],flame[0]);
    shape([[-3,-9],[0,-10],[2,-9],[2,-4],[0,-2],[-2,-3]],flame[3]);
    pb.brush({emis:105,occ:0});
    shape([[-1,-8],[1,-9],[1,-4],[-1,-3]],flame[5]);
    pb.brush({emis:0});
    shape([[-4,-10],[-2,-12],[1,-12],[4,-10],[1,-10]],brass[3]);
    pb.line(x-3*scale,y-1*scale,x+2*scale,y-1*scale,brass[2]);
    pb.vline(x,y-15*scale,y-13*scale,brass[1]);
}
function bottle(pb,x,y,h,w,ramp,kind,seed) {
    const rnd=rng(seed),neck=h*(.15+(kind%4)*.05),shoulder=kind%3===0?.3:.49;
    const x0=Math.round(x-w/2),x1=Math.round(x+w/2),ny=Math.round(y-h+neck);
    pb.poly([[x0,y],[x0,y-h*shoulder],[x-1,ny],[x-1,y-h],[x+1,y-h],[x+1,ny],[x1,y-h*shoulder],[x1,y-1],[x1-1,y]],ramp[0]);
    pb.poly([[x0+1,y-1],[x0+1,y-h*shoulder],[x,ny-1],[x+1,ny],[x1-1,y-h*shoulder],[x1-1,y-1]],ramp[2]);
    pb.vline(x0+1,Math.round(y-h*shoulder)+1,y-3,ramp[4]); pb.hline(x-1,x+1,y-h,brass[3]);
    if(w>5 && kind%3!==1) {
        const ly=Math.round(y-h*.31); pb.rect(x0+1,ly,w-2,Math.max(2,h*.20),kind%3?linen[4]:brass[3]);
        pb.hline(x0+2,x1-2,ly+1,ramp[2]);
    }
    if(rnd()>.55) pb.hline(x0+1,x0+2,y-2,ramp[3]);
}
function shelves(pb,side) {
    const cx=side*2.43;
    const brownGlass=hex('39303a 57403d 78513f 96704d b89055 dbaa69');
    const damson=hex('3d303d 54404c 6b4753 836065 a98176 c29782');
    const aqua=hex('344448 4a5d5d 647875 80958c a5b4a3 c3caba');
    for(let row=0;row<2;row++) {
        const y=.53+row*.75;
        for(const dx of [-.93,.92]) {
            const [sx,sy]=project(cx+dx,y-.085,3.12);
            pb.poly([[sx-3,sy],[sx+4,sy],[sx+2,sy+2],[sx+1,sy+5],[sx-1,sy+5],[sx-1,sy+3]],oak[3]);
            pb.line(sx-2,sy,sx+1,sy+3,oak[6]);
        }
        block(pb,cx-1.32,cx+1.32,y-.09,y,2.99,3.4,oak[7],oak[5],oak[3]);
        worldLine(pb,[cx-1.29,y-.045,2.985],[cx+1.29,y-.045,2.985],oak[8]);
        worldLine(pb,[cx-1.20,y-.078,2.985],[cx-.21,y-.078,2.985],oak[4]);
        const rand=rng(440+side*38+row*67);
        let inBay=-1.12;
        for(let i=0;inBay<1.16;i++) {
            const x=cx+inBay,[sx,sy]=project(x,y+.01,3.10);
            if(!row && i%4!==1) {
                const h=5+Math.floor(rand()*3),w=4+Math.floor(rand()*3);
                pb.poly([[sx-w/2,sy-h],[sx+w/2,sy-h],[sx+w/3,sy-3],[sx,sy-2],[sx-w/3,sy-3]],aqua[2]);
                pb.hline(sx-w/2,sx+w/2-1,sy-h,aqua[4]);pb.line(sx-1,sy-h+1,sx,sy-4,aqua[3]);
                pb.vline(sx,sy-2,sy-1,aqua[3]);pb.hline(sx-1,sx+1,sy,aqua[4]);
            } else {
                const h=(row?10:7)+Math.floor(rand()*6),w=4+Math.floor(rand()*4);
                bottle(pb,sx,sy,h,w,[greens,brownGlass,damson,aqua][Math.floor(rand()*4)],i,59+i);
            }
            inBay+=(row?.24:.22)+rand()*.13;
        }
    }
}
function niche(pb) {
    const xy=(u,v)=>project(u,v,3.06);
    const arch=(rx,base,top,tone)=>{
        const pts=[xy(-rx,base),xy(-rx,top-.20),xy(-rx*.74,top-.07),xy(-rx*.36,top),xy(rx*.37,top),xy(rx*.74,top-.07),xy(rx,top-.20),xy(rx,base)];
        pb.poly(pts,tone);
    };
    arch(.76,.97,1.94,oak[2]); arch(.71,.97,1.90,brass[2]); arch(.65,.99,1.84,oak[1]); arch(.59,1.01,1.78,oak[3]);
    for(const x of [-.31,.07,.39]) worldLine(pb,[x,1.03,3.05],[x,1.63,3.05],oak[2]);
    block(pb,-.78,.78,.93,1.02,2.84,3.26,oak[8],oak[5],oak[3]);
    worldLine(pb,[-.70,1.01,2.82],[.58,1.01,2.82],brass[2]);
    for(const x of [-.67,.67]) {
        worldLine(pb,[x,1.05,3.04],[x,1.69,3.04],oak[6],2);
        worldLine(pb,[x-.04,1.08,3.01],[x+.07,1.08,3.01],brass[2]);
        worldLine(pb,[x-.045,1.67,3.01],[x+.06,1.67,3.01],oak[8]);
    }
}

function painter(pb,x,y) {
    return {
        p:(color,...xy)=>pb.poly(Array.from({length:xy.length/2},(_,i)=>[x+xy[i*2],y+xy[i*2+1]]),color),
        l:(color,x0,y0,x1,y1,w=1)=>pb.line(x+x0,y+y0,x+x1,y+y1,color,w),
        r:(color,dx,dy,w,h)=>pb.rect(x+dx,y+dy,w,h,color)
    };
}
function bartender(pb,x,y) {
    pb.brush({z:.39,occ:176,nx:-.1,ny:-.08});
    const {p,l,r}=painter(pb,x,y);
    p(hair[0],-9,0,-8,-18,-11,-22,-10,-29,-6,-33,5,-33,10,-29,11,-21,8,-18,9,0);
    p(hair[2],-6,0,-5,-17,6,-19,7,0);
    p(linen[3],-9,-19,-11,-24,-9,-29,-6,-32,-4,-29,-5,-24,-5,-19,-1,-16,-3,-12);
    p(linen[5],-9,-23,-9,-29,-6,-31,-4,-29,-6,-26,-5,-23);
    p(linen[5],4,-31,7,-30,10,-27,10,-20,7,-18,5,-22);
    p(oak[2],-6,-31,-2,-32,3,-32,6,-29,5,-22,7,-17,4,-14,-4,-14,-6,-20);
    p(linen[6],-3,-32,0,-30,3,-32,3,-29,0,-25,-3,-30);
    p(hair[1],0,-30,1,-29,1,-26,0,-23,-1,-26);
    l(oak[5],-4,-28,-2,-23);l(oak[4],2,-23,4,-27); r(brass[3],0,-22,1,1);
    l(linen[3],-10,-24,-8,-25);l(linen[3],8,-23,9,-24);
    l(oak[6],-4,-17,3,-18); r(brass[4],3,-22,1,1);
    p(skin[2],-11,-22,-7,-22,-6,-19,-1,-18,1,-16,0,-14,-5,-15,-9,-17);
    p(skin[4],-9,-21,-7,-21,-5,-18,-1,-18,0,-16,-4,-16,-7,-18);
    p(skin[3],7,-21,10,-21,9,-17,4,-14,0,-14,-2,-15,-1,-17,3,-18);
    l(skin[4],4,-17,7,-18);l(oak[4],-3,-11,-3,-3);l(hair[2],4,-12,5,-4);
    p(linen[4],-5,-17,-3,-20,2,-19,4,-16,1,-14,0,-8,-4,-11,-3,-15);
    l(linen[6],-3,-19,2,-18); l(linen[2],-2,-15,-2,-11);
    p(skin[1],-3,-35,3,-35,4,-32,1,-30,-2,-31);
    p(hair[0],-11,-38,-10,-44,-6,-48,1,-49,7,-47,10,-43,11,-40,9,-36,6,-34,-5,-34,-9,-35);
    p(skin[3],-8,-41,-6,-45,5,-45,8,-41,7,-36,4,-33,-1,-32,-6,-34);
    p(skin[4],-7,-40,-4,-43,5,-43,6,-40,5,-35,2,-33,-2,-33,-6,-35);
    p(hair[1],-12,-40,-10,-44,-12,-43,-9,-47,-6,-47,-7,-49,-2,-49,1,-51,4,-49,7,-49,7,-47,10,-47,9,-45,12,-43,10,-41,11,-39,8,-36,7,-39,4,-40,3,-43,1,-40,-2,-39,-2,-42,-5,-39,-8,-38,-8,-34,-10,-36);
    p(hair[3],-10,-44,-6,-47,-3,-47,0,-49,5,-47,6,-46,2,-47,0,-45,-5,-43,-3,-46,-8,-43);
    p(hair[4],-8,-45,-5,-47,-2,-47,-4,-46,-6,-45);
    p(hair[3],2,-45,5,-46,8,-44,8,-43,6,-44,4,-43);
    l(hair[4],-5,-47,-2,-48); l(hair[3],7,-45,9,-42);
    r(hair[0],-6,-39,3,2); r(hair[0],1,-39,3,2);
    r(skin[1],-2,-36,1,1); l(skin[2],-3,-34,-1,-34); r(linen[5],-6,-39,1,1); r(linen[5],1,-39,1,1);
    l(skin[2],-7,-36,-6,-36);l(skin[3],4,-36,5,-36);
    pb.brush({occ:0});
}
function prince(pb,x,y) {
    pb.brush({z:.35,occ:176,nx:.12,ny:-.12});
    const {p,l,r}=painter(pb,x,y);
    const wine=hex('462e3c 653c49 85505a a66361 c38471');
    // Seated pelvis stays on the cushion. Knees extend toward the bar.
    p(hair[0],-5,-16,4,-17,8,-13,12,-9,10,-6,7,-5,4,-10,-2,-10,-5,-12);
    p(oak[6],-4,-15,4,-16,8,-13,10,-11,7,-9,3,-12,-4,-11);
    p(hair[1],7,-9,10,-11,12,-9,11,-4,14,-2,14,0,9,0,7,-2);
    p(oak[4],8,-6,11,-7,10,-4,12,-2,8,-2);
    p(hair[0],-1,-14,4,-14,6,-10,7,-3,10,-1,9,1,4,1,2,-1,2,-7,-3,-9);
    p(oak[7],-1,-14,3,-14,5,-11,5,-9,2,-8,0,-10,-3,-10);
    p(oak[4],3,-7,6,-8,6,-3,8,-2,8,0,4,-1);
    p(teal[0],-8,-28,-4,-31,2,-31,5,-27,5,-21,7,-17,4,-14,-1,-14,-4,-16,-11,-14,-12,-16,-10,-20);
    p(teal[2],-8,-27,-4,-30,1,-29,4,-25,2,-21,4,-17,-1,-16,-4,-18,-10,-15,-8,-19);
    p(teal[3],-5,-27,-3,-29,-1,-28,-1,-21,-3,-18,-8,-16,-6,-20);
    l(teal[4],-5,-24,-6,-20);l(brass[4],-5,-18,-3,-18);r(brass[4],2,-22,1,1);
    l(brass[3],-9,-16,-4,-18);l(brass[3],-3,-17,0,-16);r(brass[4],2,-24,1,1);
    p(wine[1],-5,-30,-1,-30,1,-28,-4,-25,-7,-20,-12,-18,-15,-15,-17,-16,-14,-21,-9,-23);
    p(wine[3],-7,-27,-4,-28,-6,-24,-11,-20,-14,-19,-12,-21);
    p(linen[4],-5,-31,0,-32,4,-30,3,-27,-1,-26,-5,-28,-7,-27,-9,-24,-11,-25,-9,-29);
    p(linen[6],-5,-31,0,-32,4,-30,2,-29,-2,-29,-5,-28,-7,-28);
    p(teal[4],1,-26,4,-26,5,-23,6,-21,4,-20,2,-23);
    p(skin[3],5,-22,7,-22,8,-19,6,-18,4,-20); r(skin[5],6,-21,1,1);
    p(gold[0],-10,-37,-9,-42,-6,-45,1,-46,6,-43,8,-40,7,-36,9,-35,6,-33,4,-31,-2,-31,-8,-33,-9,-32);
    p(skin[3],-1,-41,5,-43,7,-40,7,-38,9,-36,7,-35,6,-33,3,-32,-2,-34);
    p(skin[4],0,-39,5,-41,6,-38,7,-36,5,-34,2,-33,-1,-35);
    p(gold[2],-11,-37,-10,-40,-12,-41,-9,-41,-9,-44,-6,-44,-5,-47,-3,-45,0,-47,1,-45,6,-45,5,-43,8,-42,7,-40,4,-41,4,-39,1,-39,-1,-36,-3,-37,-4,-33,-7,-34,-9,-32,-9,-35,-11,-34);
    p(gold[4],-9,-41,-6,-43,-5,-45,-3,-43,0,-45,2,-44,5,-44,5,-42,7,-42,4,-40,2,-41,-1,-38,-2,-40,-5,-38,-4,-40,-7,-38,-7,-40);
    l(gold[5],-6,-43,-4,-44);l(gold[3],-6,-37,-7,-34);
    l(gold[5],-2,-43,0,-44);l(gold[1],-8,-37,-8,-35);l(gold[3],1,-42,3,-43);
    r(hair[1],4,-38,2,2); r(linen[6],4,-38,1,1);r(skin[1],6,-34,1,1);
    pb.brush({occ:0});
}
function stool(pb,x,z) {
    ellipseAt(pb,x,0,z,13,4,oak[1]);
    for(const [dx,dz] of [[-.19,.16],[.17,.15],[-.18,-.14],[.18,-.14]]) {
        block(pb,x+dx-.035,x+dx+.035,0,.43,z+dz-.035,z+dz+.035,oak[5],oak[3],oak[2]);
    }
    block(pb,x-.23,x+.23,.15,.185,z-.16,z-.12,brass[2],oak[4],oak[3]);
    const [xx,yy]=project(x,.48,z);
    pb.ellipse(xx,yy+1,11,5,oak[1]); pb.ellipse(xx,yy-1,11,5,oak[4]);
    pb.ellipse(xx,yy-2,10,4,oak[6]); pb.ellipse(xx-1,yy-3,7,2,oak[8]);
    pb.line(xx-7,yy-3,xx-4,yy-4,oak[9]);
}
function cornice(pb,x0,x1,z,y) {
    block(pb,x0,x1,y-.11,y,z-.18,z+.14,snow[8],snow[5],snow[3]);
    worldLine(pb,[x0,y+.02,z-.13],[x1,y+.02,z-.13],snow[9]);
    const random=rng(332);
    for(let x=x0+.06;x<x1-.13;x+=.23+random()*.31) {
        const a=project(x,y-.035,z-.18),width=2+random()*6;
        pb.line(a[0],a[1],a[0]+width,a[1]+width*.29,snow[7]);
    }
}
function foldedCloth(pb,x,y) {
    const {p,l}=painter(pb,x,y);
    p(linen[1],-8,-1,-2,-5,8,-3,3,2,-6,1);
    p(linen[4],-8,-2,-2,-6,8,-3,2,0);
    l(linen[6],-6,-2,-2,-5);l(linen[2],1,-4,4,-3);
}
function jug(pb,x,y) {
    const {p,l}=painter(pb,x,y);
    p(linen[1],-5,-2,-5,-7,-3,-10,-3,-13,-6,-14,2,-14,3,-11,4,-9,6,-9,7,-7,6,-3,4,-3,3,-1,-1,0);
    p(linen[4],-4,-3,-4,-7,-2,-10,-2,-13,1,-13,1,-10,3,-7,3,-3,1,-1,-2,-1);
    p(linen[5],-4,-6,-2,-9,-1,-9,-2,-4,-1,-2,-3,-3);
    l(greens[3],-4,-7,1,-7);l(greens[3],-2,-5,2,-5);l(linen[5],4,-8,6,-8);l(linen[3],6,-7,5,-4);
}
function cup(pb,x,y) {
    const {p,l}=painter(pb,x,y);
    p(grey[2],-3,-5,3,-5,2,-1,0,0,-2,-1);
    p(linen[4],-2,-4,2,-4,1,-1,-1,-1);
    l(linen[6],-2,-5,2,-5);l(linen[3],3,-4,4,-4);
}
function room(pb) {
    block(pb,-4.82,4.82,-.20,0,-2.66,3.46,maps.Floor,oak[3],oak[2]);
    block(pb,-4.8,4.8,0,2.04,3.43,3.49,oak[3],maps.Rear,oak[2]);
    cornice(pb,-4.94,4.94,3.47,2.14);
    for(const side of [-1,1]) {
        const x=side*4.88;
        block(pb,x-.15,x+.15,.05,.29,-2.74,3.52,snow[8],snow[4],snow[4]);
        worldLine(pb,[x,.30,-2.73],[x,.30,3.47],snow[9]);
        shelves(pb,side);
    }
    niche(pb);
    // A small cold pane marks the existing opening on the right of the back wall.
    block(pb,3.84,4.52,.16,1.04,3.39,3.42,oak[6],oak[2],oak[2]);
    block(pb,3.90,4.45,.22,.99,3.35,3.39,snow[3],snow[2],oak[2]);
    worldLine(pb,[4.16,.23,3.34],[4.16,.99,3.34],oak[5]);
    worldLine(pb,[3.89,.61,3.34],[4.46,.61,3.34],oak[5]);
    for(const x of [-4.15,4.15]) lantern(pb,...project(x,1.36,3.02),1.03);
    function arm(x) {
        block(pb,x-.46,x+.46,0,.86,-.8,2.8,oak[4],oak[3],maps.SidePanels);
        block(pb,x-.55,x+.55,.86,.99,-.85,2.85,maps.ReturnTop,oak[5],oak[4]);
        worldLine(pb,[x+.55,.94,-.79],[x+.55,.94,2.82],oak[8]);
    }
    arm(-3.45);
    const [bx,by]=project(-3.55,1.00,1.27);
    const {p,l}=painter(pb,bx,by);
    p(wineBook,-6,0,-2,-4,5,-3,2,1,-4,2); l(brass[3],-4,0,0,-3);
    const [cx,cy]=project(-3.38,1.00,1.55);
    pb.rect(cx,cy-8,3,7,linen[4]);pb.brush({emis:100});pb.line(cx+1,cy-11,cx,cy-8,flame[5]);pb.brush({emis:0});
    for(const [x,z,h,w,r] of [[-3.48,.25,13,6,greens],[-3.21,.4,9,5,grey]])
        bottle(pb,...project(x,1.00,z),h,w,r,2,33);
    bartender(pb,325,190);
    arm(3.45);
    const jugFoot=project(3.37,1.00,1.23); jug(pb,...jugFoot);
    cup(pb,jugFoot[0]+10,jugFoot[1]+2);
    block(pb,-3.875,3.875,0,.86,-1.06,-.24,oak[4],maps.Panels,oak[2]);
    block(pb,-4,4,.86,.99,-1.175,-.125,maps.Top,oak[6],oak[4]);
    worldLine(pb,[-3.98,.955,-1.177],[3.98,.955,-1.177],oak[9]);
    worldLine(pb,[-3.6,.16,-1.21],[3.6,.16,-1.21],brass[2],2);
    worldLine(pb,[-3.6,.182,-1.211],[3.6,.182,-1.211],brass[3]);
    const cloth=project(-2.86,1,-.71); foldedCloth(pb,...cloth);cup(pb,cloth[0]+12,cloth[1]+1);
    const cloth2=project(3.41,1,-.3); foldedCloth(pb,...cloth2);cup(pb,cloth2[0]+8,cloth2[1]);
    const mat=(x,z)=>project(x,1.002,z);
    quad(pb,mat(.40,-.32),mat(1.12,-.32),mat(1.12,-.80),mat(.40,-.80),teal[0]);
    pb.line(...mat(.44,-.78),...mat(1.07,-.78),grey[2]);
    worldLine(pb,[.44,1.003,-.34],[.77,1.003,-.34],greens[2]);
    for(const x of [.46,.51,.99,1.04])
        worldLine(pb,[x,1.003,-.42],[x,1.003,-.70],teal[1]);
    for(const x of [-2.2,-.55,1.15,2.40]) stool(pb,x,-1.598);
    prince(pb,265,244);
    cornice(pb,-4.83,-1.65,-2.77,.14);cornice(pb,2.13,4.84,-2.77,.14);
}
const wineBook=0x69414a;
export function renderRoom() {
    const pb=surface(W,H);
    winter(pb);
    const fence=field[1];
    for(const [x,y] of [[177,1],[209,-6],[235,-13]]) {
        pb.rect(x,y-10,3,19,fence);pb.line(x,y-3,x+33,y-10,fence,2);
    }
    pine(pb,147,84,86,819);pine(pb,622,110,67,619,true);
    snowbank(pb,99,159,36,14,91); snowbank(pb,42,189,37,5,445);
    pine(pb,543,236,72,718);snowbank(pb,79,235,41,8,710);
    room(pb);
    snowbank(pb,473,295,38,12,66);snowbank(pb,412,338,42,7,443);
    for(const x of [-5.25,5.25]) lantern(pb,...project(x,-.09,-2.51),1.08);
    const random=rng(315);
    for(let i=0;i<49;i++) {
        const x=random()*W|0, y=random()*H|0, color=pb.colorAt(x,y);
        if(field.includes(color)) {
            const frost=field[Math.min(14,field.indexOf(color)+3)];
            pb.tint(x,y,frost);
            if(i%5===0 && x<W-1) pb.tint(x+1,y,frost);
        }
    }
    return pb;
}

export const paletteRamps=[oak,brass,snow,greens,linen,flame,spruce,grey,teal,skin,hair,gold,field];
