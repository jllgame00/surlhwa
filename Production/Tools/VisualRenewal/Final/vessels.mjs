import {paint,surface} from './paint.mjs';
import {steel,memory,glass} from './palette.mjs';

const save=(name,p)=>paint('Service',name,p,true);
const edge=0x202631,shade=0x445563,lit=0xaec7c5,snow=0xe9e5d5,gold=0xdcb47f;
// Dimensions, rim, heel and taper are measured against the existing bowl projections.
// Draw through the contact lip but never paint the liquid window.
function vessel(name,w,h,top,bottom,r1,r2,stem=0) {
    const p=surface(w,h), x=w/2, low=bottom-top;
    if(stem) {
        const foot=h-4;
        p.ellipse(x,foot,stem,3,edge); p.ellipse(x,foot-1,stem-1,2,shade);
        p.hline(x-stem+2,x+stem-3,foot-2,lit); p.hline(x+2,x+stem-2,foot,gold);
        p.rect(x-2,bottom,4,foot-bottom,edge); p.vline(x-1,bottom,foot-1,snow);
        p.vline(x,bottom+3,foot-5,lit); p.hline(x-stem+4,x-3,foot-1,snow);
        p.rect(x-3,bottom-1,6,4,shade); p.rect(x-2,bottom,3,2,lit);
        if(r2>0) {
            p.poly([[x-r2-2,bottom],[x+r2+2,bottom],[x+1,bottom+6],[x-2,bottom+6]],shade);
            p.line(x-r2-2,bottom,x-2,bottom+6,lit);
            p.line(x+r2+1,bottom,x+2,bottom+5,gold);
        }
    } else {
        const b=Math.round(r2)+2;
        p.rect(x-b,bottom-1,b*2,5,edge);
        p.hline(x-b+2,x+b-3,bottom,shade);p.hline(x-b+1,x+b-2,bottom+1,lit);
        p.hline(x-b+1,x-4,bottom+2,snow);p.hline(x+4,x+b-2,bottom+2,gold);
        p.hline(x-3,x+3,bottom+2,shade);
        for(let k=-b+6;k<b-4;k+=8) p.put(x+k,bottom+1,glass[2]);
    }
    for(let y=top;y<=bottom;y++) {
        const t=(y-top)/low, r=Math.round(r1+(r2-r1)*t);
        for(const side of [-1,1]) {
            const u=x+(side===1?-1:0)+side*r;
            p.hline(u-side,u+side*2,y,edge);
            p.put(u+side,y,side<0?lit:shade);
            p.put(u,y,side<0?shade:lit);
            if(side<0 && (t<.22||t>.68&&t<.79)) p.put(u-side,y,snow);
            if(side>0 && (t>.61 && t<.92)) p.put(u-side,y,gold);
            if(r>7 && t>.11 && t<.32 && side<0) p.put(u-side*3,y,lit);
            if(r>9 && t>.12 && t<.19 && side<0) p.put(u-side*4,y,snow);
            if(t>.85 && side<0 && !stem) p.put(u-side*2,y,shade);
        }
        if(name==='Mixing' && y%13===0) p.hline(x+r-7,x+r-4,y,steel[4]);
        if(name==='Rocks' && t>.75 && t<.96) {
            const bevel=Math.round((t-.75)*20);
            for(const s of [-1,1]) {
                p.put(x+s*(r-6+bevel),y,shade);
                p.put(x+s*(r-7+bevel),y,lit);
            }
        }
    }
    const l=x-r1-2,r=x+r1+1;
    p.hline(l+1,r-1,top-2,edge);p.hline(l+3,r-3,top-1,lit);
    p.hline(l+4,x-3,top-1,snow);p.hline(l+1,r-1,top+1,edge);
    p.hline(l+2,x,top+2,lit);p.hline(x+1,r-2,top+2,shade);
    p.hline(r-8,r-2,top+2,gold);
    p.rect(l,top-1,3,4,snow);p.rect(r-2,top-1,3,3,lit);
    if(name==='Mixing') {
        p.poly([[1,4],[10,4],[7,12]],shade); p.hline(1,11,4,lit);p.line(2,4,6,10,snow);
    }
    if(name==='Rocks') p.put(53,top,lit);
    save(name,p);
}
vessel('Mixing',72,104,6,96,31,26);
vessel('Rocks',56,56,5,49,23,19);
vessel('TallGlass',48,88,4,82,20,17);
vessel('Cocktail',80,88,5,45,35,0,19);
vessel('Flute',32,112,5,69,11,6,12);

function silver(p,x,y,r,highlight=false,opening=0) {
    for(let i=-r;i<r;i++) {
        if(Math.abs(i+.5)<opening) continue;
        const f=(i+r)/(2*r);
        let v=f<.11?1:f<.19?3:f<.27?6:f<.38?4:f<.45?3:f<.67?2:f<.78?1:f<.87?2:f<.94?5:1;
        if(highlight) v=Math.min(6,v+1);
        if(i===-r||i===r-1) v=0;
        p.put(x+i,y,steel[v]);
    }
}
function band(p,x,y,w) {
    p.rect(x-w,y,w*2,3,edge);
    p.hline(x-w+1,x+w-2,y+1,steel[3]);p.hline(x-w+2,x-2,y+1,snow);
    p.hline(x+Math.floor(w*.55),x+w-2,y+1,gold);
}
const j=surface(32,40);
for(let y=1;y<39;y++) silver(j,16,y,Math.round(y<=19?15-y*.5:6+(y-19)*.34),y<4||y>35);
band(j,16,0,16);band(j,16,18,8);band(j,16,37,13);
j.hline(10,21,21,memory[4]); j.hline(11,14,21,memory[6]); j.hline(5,8,7,steel[2]);
save('Jigger',j);

const shaker=surface(48,60);
for(let y=0;y<59;y++) {
    const t=y/58;
    const r=Math.round(23-t*6), inside=Math.round(17-t*9);
    silver(shaker,24,y,r,y<6||y>53,inside);
    if(y>5&&y<56) {
        shaker.put(23-inside,y,shade); shaker.put(24+inside,y,edge);
        if(y<20) shaker.put(22-inside,y,snow);
        if(y>42) shaker.put(25+inside,y,gold);
    }
}
band(shaker,24,0,24);band(shaker,24,57,17);
shaker.hline(7,16,3,steel[4]);shaker.hline(30,38,3,steel[2]);
save('ShakerSheet',shaker);
const lid=surface(48,20);
for(let y=0;y<20;y++) silver(lid,24,y,Math.min(24,Math.round(y<7?9:9+(y-7)*1.8)),y===1||y===9);
band(lid,24,0,10);band(lid,24,6,11);band(lid,24,16,24);
lid.hline(7,40,19,steel[2]); save('ShakerLid',lid);

const strainer=surface(36,36);
for(let y=2;y<31;y++) {
    const r=Math.round(Math.sqrt(15*15-(y-16)**2));
    for(let i=-r;i<=r;i++) {
        const d=Math.hypot(i,y-16);
        if(d>13.6)strainer.put(i+17,y,y<12?snow:edge);
        else if(d>10.2)strainer.put(i+17,y,(i+y+16)%3===0?edge:steel[4]);
        else if(d>8.8||i%5===0||y%5===0)strainer.put(i+17,y,i<0?steel[3]:steel[2]);
    }
}
strainer.rect(15,26,6,10,edge); strainer.rect(16,28,3,8,memory[4]);
strainer.rect(1,14,33,3,steel[2]); strainer.hline(2,32,14,lit);
save('Strainer',strainer);
const spoon=surface(8,52);
spoon.rect(2,1,4,46,edge);spoon.vline(3,3,44,snow);spoon.vline(4,3,44,steel[3]);
for(let y=8;y<39;y+=5)spoon.line(3,y+1,4,y,steel[5]);
spoon.ellipse(4,3,2,3,gold);spoon.ellipse(4,46,3.5,5,shade);spoon.ellipse(3.5,45,2.4,4,lit);
spoon.rect(2,44,2,3,snow);save('Spoon',spoon);
const back=surface(72,10);
back.rect(10,3,61,4,edge);back.hline(11,69,4,steel[5]);back.hline(11,69,5,steel[3]);
for(let i=21;i<57;i+=5)back.line(i,5,i+2,4,snow);
back.ellipse(9,5,9,4.5,edge);back.ellipse(9,4,8,3,lit);back.ellipse(10,5,6,2,steel[3]);
back.rect(2,3,7,2,snow);back.hline(6,12,7,gold);back.rect(65,3,6,3,memory[4]);
save('FloatSpoon',back);

const ice=surface(32,24);
function cube(x,y,k) {
    const f=pts=>pts.map(([a,b])=>[x+k*a,y+b]);
    ice.poly(f([[-6,-4],[1,-7],[7,-4],[6,4],[-1,7],[-7,3]]),shade);
    ice.poly(f([[-6,-3],[1,-6],[6,-4],[0,-1]]),0xc1d6cf);
    ice.poly(f([[-6,-3],[0,-1],[-1,6],[-6,3]]),0x7699a4);
    ice.poly(f([[0,-1],[6,-4],[5,3],[-1,6]]),0xa9c0bc);
    ice.line(x-5*k,y-4,x,y-6,snow); ice.line(x-1*k,y,x-k,y+4,snow);
    ice.rect(x+2*k,y+1,2,2,0xe5d8b5);
    ice.line(x-4*k,y+1,x-3*k,y+3,0x506f7e);
}
cube(9,9,1);cube(23,8,-1);cube(16,16,1);
save('Ice',ice);
const tongs=surface(18,44);
for(const side of [-1,1]) {
    const x=side===1?9:8;
    for(let y=2;y<42;y++) {
        const a=y<7 ? (y-2)*.75 : y<35 ? 3.75+(y-7)*.093 : 6.4-(y-35)*.68;
        const j=x+side*Math.round(a);
        tongs.rect(j-1,y,3,1,edge);
        tongs.put(j,y,side<0 ? lit : steel[3]);
        if(y>33) tongs.put(j-side,y,y%2 ? gold : steel[3]);
    }
}
tongs.ellipse(8.5,4,4,4,shade); tongs.ellipse(8.5,4,3,3,gold);
tongs.rect(7,3,3,2,steel[1]);tongs.hline(7,10,1,snow);
tongs.vline(4,9,16,snow);tongs.vline(14,18,23,lit);
save('Tongs',tongs);
const orange=surface(18,18);
orange.disc(9,9,8.9,0x753827);orange.disc(9,9,8,0xd66d27);
orange.disc(9,9,6.8,0xffda90);orange.disc(9,9,6,0xe98e32);
for(let i=0;i<7;i++)orange.line(9,9,9+6*Math.cos(i*6.28/7),9+6*Math.sin(i*6.28/7),0xffdf9d);
orange.hline(5,10,2,0xffdc92);orange.hline(10,13,15,0xbd5025);save('OrangeSlice',orange);
const peel=surface(20,10);
for(let i=1;i<19;i++) {
    const y=Math.round(4-2.4*Math.sin((i-2)/2.3));
    peel.vline(i,y,y+2,0x8e3921);peel.put(i,y,i<10?0xffd47b:0xda7026);peel.put(i,y+1,0xf59a3a);
}
save('OrangeZest',peel);
const cherry=surface(14,15);
cherry.line(6,7,8,2,0x4d3924,2); cherry.line(8,2,12,1,0xe1af67);
cherry.disc(6,9,5.7,0x541e29);cherry.disc(6,9,4.6,0x9f2b36);
cherry.ellipse(5,8,3.5,2.4,0xd54139);cherry.rect(3,7,3,2,0xffc293);
save('Cherry',cherry);
