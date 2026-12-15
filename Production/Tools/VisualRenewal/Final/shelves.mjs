import {readFileSync} from 'node:fs';
import {decodePNG} from '../../../../.agents/skills/pixelcore/scripts/lib/png.mjs';
import {hex,paint,root,surface} from './paint.mjs';
import {glass,memory,oak,steel} from './palette.mjs';

// Keep the original bottle profiles, corks and imperfect paper labels.
const master=decodePNG(readFileSync(root+'/Act1Assets/ProductionArt/ShelfBottles.png'));
const skins=[
    hex('1c1519 291e1c 3f2b22 5f3924 8b5229 b5773e d69860 e2bd84 f1d297'),
    hex('171a20 202727 273635 314a43 4a6857 6b8b6e 9da786 cab282 eaca97'),
    hex('1d171c 301e23 4c2627 773431 994939 b06550 b98c65 d7b87e e5c192'),
    hex('16151d 24262c 34373d 435259 607074 728482 969d8b beaf87 e7ca9e')
];
function bottle(pb,x,id,tone,h) {
    const [a,z]=[[6,19],[22,37],[42,54],[58,70],[73,86],[90,104],[108,121],[125,140],[143,154]][id];
    for(let y=0;y<h;y++) for(let i=a;i<=z;i++) {
        const k=(Math.floor(y*35/h)*master.width+i)*4, [r,g,b,alpha]=master.data.subarray(k,k+4);
        if(alpha<105) continue;
        const label=y>h*.47 && y<h*.86 && i>a+3 && i<z-2;
        const v=Math.min(8,Math.round((r*.38+g*.55+b*.07)/24));
        pb.put(x+i-a,35-h+y,skins[label||y<3?0:tone][v]);
    }
}
function stem(b,x,h) {
    const y=35-h;
    b.ellipse(x,y+4,5,6,0x362a28); b.ellipse(x,y+3,4,4,0x544135);
    b.hline(x-5,x+5,y,steel[4]); b.hline(x-3,x+1,y+1,0x251e21);
    for(const side of [1,-1]) {
        b.line(x+side*5,y+1,x+side*4,y+7,glass[3]);
        b.line(x+side*4,y+7,x+side,y+10,glass[3]);
    }
    b.vline(x-3,y+2,y+5,steel[5]); b.vline(x+3,y+5,y+7,glass[4]);
    b.hline(x-2,x+1,y+7,0x8d7657); b.put(x-3,y+2,steel[6]);
    b.vline(x+1,y+10,33,0x201c20); b.vline(x,y+10,33,steel[4]); b.put(x-1,y+10,steel[5]);
    b.hline(x-3,x+3,34,steel[3]); b.hline(x-2,x,33,steel[5]);
}
function tumbler(b,x) {
    b.rect(x-4,22,9,11,0x392b28); b.rect(x-2,23,5,7,0x5b4938);
    b.vline(x-5,21,32,glass[3]); b.vline(x+5,21,32,glass[2]); b.vline(x-3,23,29,steel[5]);
    b.hline(x+1,x+3,29,0x826749); b.vline(x+2,25,26,0xc9b789);
    b.hline(x-4,x+4,21,steel[5]); b.hline(x-5,x+5,33,glass[2]); b.hline(x-4,x+4,34,steel[4]);
    b.hline(x-3,x+1,31,steel[5]); b.put(x-4,22,steel[6]); b.put(x+3,30,steel[5]);
}
function shelf(name,draw) {
    const b=surface(160,45);
    b.rect(1,35,158,6,oak[0]); b.hline(2,157,35,oak[4]);
    b.hline(4,156,37,oak[2]); b.hline(4,155,38,oak[3]);
    for(const x of [7,148]) {
        b.rect(x,41,5,3,oak[1]); b.put(x+1,41,memory[3]); b.hline(x-2,x+4,36,memory[3]);
    }
    draw(b); paint('Room',name+'Alpha',b,true);
}
shelf('WestSpirits',b=>{
    bottle(b,6,0,0,35); bottle(b,22,4,1,32); bottle(b,38,7,2,33);
    bottle(b,68,5,1,35); bottle(b,85,2,0,30); bottle(b,99,3,2,29);
    bottle(b,124,8,1,35); bottle(b,137,1,0,31);
});
shelf('EastSpirits',b=>{
    bottle(b,9,7,0,34); bottle(b,26,6,3,33); bottle(b,42,4,1,35); bottle(b,57,0,0,33);
    bottle(b,85,5,2,29); bottle(b,101,1,1,34); bottle(b,120,8,0,33); bottle(b,134,3,2,35);
});
shelf('WestCrystal',b=>{
    bottle(b,8,1,2,29); bottle(b,25,2,0,32);
    for(const x of [52,66,80]) tumbler(b,x);
    for(const x of [108,123,138]) stem(b,x,19);
});
shelf('EastCrystal',b=>{
    for(const x of [15,29,43]) stem(b,x,20);
    bottle(b,61,0,0,27); bottle(b,76,7,1,26);
    tumbler(b,128); tumbler(b,142);
});

const lip=surface(80,5);
lip.rect(0,0,80,5,oak[2]); lip.hline(0,79,0,oak[4]); lip.hline(0,79,1,oak[3]);
lip.hline(5,24,0,oak[5]); lip.hline(49,68,2,oak[3]); lip.hline(0,79,4,oak[1]);
paint('Room','ShelfRim',lip);
const seat=surface(32,6);
seat.rect(0,0,32,6,0x512c23); seat.hline(0,31,0,0x975133); seat.hline(0,31,4,0x391d1b); seat.hline(0,31,5,0x2e1f1e);
for(let x=2;x<32;x+=4) seat.hline(x,x+1,2,memory[2]);
seat.put(2,2,memory[4]); seat.put(29,2,memory[4]);
paint('Room','SeatBinding',seat);
const rail=surface(230,3);
rail.rect(0,0,230,3,memory[2]); rail.hline(0,229,0,0x96704d); rail.hline(0,229,2,memory[1]);
for(const [a,z] of [[4,12],[39,53],[97,113],[159,165],[189,199],[208,224]]) {
    rail.hline(a,z,0,memory[4]); rail.hline(a+3,z,1,memory[2]);
}
for(const x of [1,62,136,227]) { rail.rect(x-1,0,3,3,memory[2]); rail.put(x-1,0,memory[5]); }
paint('Room','FootRail',rail);

const pane=surface(28,31);
const blue=hex('19273b 23364b 304760 435b6f 627b8a 7b9297 b6c0b7');
for(let y=0;y<31;y++) pane.hline(0,27,y,blue[1+Math.floor(y/10)]);
for(const [x,h] of [[3,19],[8,12],[18,8],[23,16],[27,10]]) {
    for(let k=0;k<h;k++) {
        const w=Math.floor((k+1)/5+k%4/3);
        pane.hline(x-w,x+w,k+29-h,blue[x%2]);
    }
}
pane.rect(0,28,28,3,blue[4]); pane.hline(2,12,28,blue[5]); pane.hline(16,20,27,blue[5]);
pane.vline(0,0,29,blue[3]); pane.vline(27,3,29,blue[3]);
for(const [x,y] of [[4,4],[11,11],[8,24],[15,4],[19,15],[24,12],[21,22],[2,18],[6,9],[11,2],[18,8],[26,20]]) pane.put(x,y,blue[5]);
pane.hline(20,26,2,0x837369); pane.hline(23,26,3,0x5c5c60);
paint('Room','FrostedGlass',pane);
