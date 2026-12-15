import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {mix,paint,root,surface} from './paint.mjs';
import {paper,steel,memory} from './palette.mjs';

// Glass, foil, label stock, shoulder position, neck radius, body radius, cut, maker's device.
// The keys are physical supply IDs. No recipe or recognition result enters this sheet.
const bottles={
    whiskey:           [0x925030,0x763a2b,0xd5aa72,19,5,14,'square','hill'],
    vermouth:          [0x3c5849,0x9b3b35,0xe2c88d,26,4,11,'slope','vine'],
    water:             [0x658996,0xa4b7af,0x385761,21,5,13,'round','waves'],
    rye_whiskey:       [0x8c4d25,0x364348,0xb97740,22,4,13,'square','rye'],
    sweet_red_vermouth:[0x672f36,0xa9553c,0x92333d,25,4,12,'slope','rose'],
    angostura_bitters: [0x4b322c,0xe3b552,0xe0d4b7,24,5,11,'round','sun'],
    gin:               [0x31584e,0xa47741,0xe3cb9e,17,5,14,'square','juniper'],
    dry_vermouth:      [0x707d50,0x264a41,0xe3d5b1,26,4,11,'round','leaf'],
    vodka:             [0x738397,0x464969,0xc4d0cc,25,4,12,'slope','frost'],
    coffee_liqueur:    [0x4e3025,0x8c4537,0xd69b42,16,5,14,'round','bean'],
    cream:             [0xc1b69e,0x874b42,0x74463b,18,7,13,'slope','drop'],
    campari:           [0x9b3034,0x394363,0x394363,20,4,13,'round','fan'],
    lemon_juice:       [0x9c8442,0x5e7346,0xe5d497,19,5,13,'slope','lemon'],
    simple_syrup:      [0xa38b69,0x965f39,0x8e5d41,22,4,12,'square','cubes'],
    soda_water:        [0x467587,0x477b8b,0xcad9c8,27,4,11,'round','bubbles'],
    london_dry_gin:    [0x365373,0x9b4c3e,0x294562,18,4,13,'square','tower'],
    fernet:            [0x343e32,0x4a6750,0xd6ae74,24,4,12,'square','fern'],
    fresh_lemon_juice: [0xbb9345,0xd4a843,0x564332,15,6,14,'round','wedge'],
    champagne:         [0x394c37,0xc9a358,0xddc096,30,4,13,'slope','star'],
    green_chartreuse:  [0x557338,0x968443,0xccbd82,24,5,13,'round','sprigs'],
    maraschino_luxardo:[0x5c7056,0x863837,0xe0c38d,28,4,12,'slope','pair'],
    fresh_lime_juice:  [0x879548,0x94ae51,0x415035,15,6,14,'round','lime']
};
const campaign=JSON.parse(readFileSync(root+'/../../../Content/Campaign/act7.json','utf8'));
assert.deepEqual(Object.keys(bottles),campaign.supply);
const dark=0x191923, gleam=0xf5e2ba;
function device(p,mark,x,y,ink) {
    const dot=(a,b,r=1,c=ink)=>p.disc(x+a,y+b,r,c);
    const line=(a,b,c,d)=>p.line(x+a,y+b,x+c,y+d,ink);
    const leaf=(a,b,c,d)=>p.line(x+a,y+b,x+c,y+d,ink,2);
    switch(mark) {
        case 'hill': line(-6,2,-1,-4); line(-1,-4,5,2); line(-3,2,0,0); line(0,0,3,2); dot(3,-3,1,0xa64532); break;
        case 'vine': case 'leaf': case 'fern': case 'rye': case 'sprigs':
            line(0,5,0,-4); dot(0,-4);
            for(let k=-2;k<=4;k+=3) {
                const w=mark==='rye'?2:mark==='fern'?5:3;
                line(0,k,w,k-2); if(mark!=='leaf'||k===1) line(0,k,-w,k-2);
            }
            if(mark==='sprigs') {line(-4,4,-5,-2);line(4,4,5,-2);}
            if(mark==='vine') {dot(-3,2,2,0x893737);dot(2,1,2,0x893737);} break;
        case 'waves': for(const row of [-2,1]) for(let i=-5;i<=3;i+=4) {line(i,row+1,i+2,row-1);line(i+2,row-1,i+4,row+1);} break;
        case 'rose': for(const [a,b] of [[0,2],[0,-2],[-2,0],[2,0]]) dot(a,b,2); dot(0,0,2,0x87332e); break;
        case 'sun': case 'frost': case 'star':
            line(0,-5,0,5); line(-5,0,5,0); line(-3,-3,3,3); line(-3,3,3,-3);
            if(mark==='sun') dot(0,0,2,0xa13528); if(mark==='star')dot(0,0,2,0xc58b39); break;
        case 'juniper': case 'pair':
            line(-3,2,0,-4); line(2,1,0,-4); leaf(0,-4,3,-3);
            for(const a of [-3,2]) dot(a,2,2,mark==='pair'?0x913135:0x345057);
            if(mark==='juniper')dot(0,0,2,0x4b6d69); break;
        case 'bean': p.ellipse(x,y,3.5,5,ink); p.line(x-1,y+3,x+1,y-3,0xe0ad50); break;
        case 'drop': p.tri(x-3,y+1,x,y-5,x+3,y+1,ink);dot(0,1,3);break;
        case 'fan': for(let i=-5;i<=5;i+=2) line(0,4,i,-4+Math.floor(Math.abs(i)/2)); break;
        case 'lemon': p.ellipse(x,y,5,3,0xb17f2c); leaf(0,-4,3,-5); break;
        case 'cubes': for(const [a,b] of [[-4,1],[1,1],[-2,-4]])p.rect(x+a,y+b,4,4,ink); break;
        case 'bubbles': dot(-3,1,2);dot(2,3);dot(3,-2,2);dot(-2,-4);break;
        case 'tower': p.rect(x-2,y,5,5,ink);p.tri(x-3,y-1,x,y-5,x+3,y-1,ink);break;
        case 'wedge': case 'lime':
            dot(0,0,5,mark==='lime'?0x94b755:0xe1b04a);line(-4,0,4,0);line(0,-4,0,4);
            if(mark==='lime') {line(-3,-3,3,3);line(-3,3,3,-3);}break;
        default: throw new Error(mark);
    }
}
const masks=new Set();
for(const [id,[body,foil,stock,neck,r,w,cut,mark]] of Object.entries(bottles)) {
    const p=surface(32,68), glass=[0x151721,...[.32,.67,1].map(t=>mix(dark,body,t)),mix(body,0xebe7bb,.3),mix(body,0xeedfb4,.57)];
    const edge=neck+(cut==='square'?4:cut==='slope'?12:8);
    const bottom=65;
    for(let y=1;y<=bottom;y++) {
        const t=Math.min(1,Math.max(0,(y-neck)/(edge-neck)));
        const arc=cut==='round'?Math.sqrt(t*(2-t)):t;
        const radius=Math.round(r+arc*(w-r))-Math.max(0,y-bottom+2);
        const l=16-radius,h=15+radius;
        p.hline(l,h,y,dark);
        if(y===bottom) continue;
        p.hline(l+1,h-1,y,glass[y>60?1:2]);
        p.hline(l+3,h-3,y,glass[y>61?2:3]);
        if(radius>6) {
            p.hline(l+3,l+5,y,glass[y<edge+8?5:4]);
            p.hline(h-4,h-3,y,glass[2]);
            if(y<60) p.put(h-2,y,glass[4]);
            if(y-edge>=0 && y-edge<6) p.put(l+4,y,gleam);
            if(y>=59&&y<62) p.hline(l+4,l+7,y,glass[4]);
            if(y===57 || y===59) p.hline(l+7,h-5,y,glass[2]);
            if(y>edge+1 && y<edge+5) p.hline(h-5,h-3,y,glass[4]);
            if(y>54 && y<58) p.put(l+6,y,glass[4]);
        } else p.put(l+2,y,glass[4]);
        if(y===edge-1) {
            p.hline(l+5,h-5,y,glass[4]);
            p.hline(l+3,l+5,y,gleam);
        }
        if(y===edge || y===edge+1) p.hline(l+3,l+4,y,gleam);
        if(y>50 && y<63) p.put(h-1,y,mix(foil,gleam,.28));
        if(y===60) p.hline(l+4,l+5,y,glass[5]);
        if(y===bottom-2) p.hline(l+2,h-2,y,glass[2]);
    }
    const lip=r+1,foilBottom=mark==='star'?26:mark==='rye'?14:9;
    p.rect(16-lip,0,lip*2,6,dark); p.rect(17-lip,1,lip*2-2,4,foil);
    p.rect(17-r,5,r*2-2,foilBottom-4,foil);p.vline(17-r,2,foilBottom,mix(foil,gleam,.48));
    p.hline(17-lip,14+lip,1,mix(foil,gleam,.6));p.hline(16-r,15+r,5,glass[1]);
    p.hline(17-r,14+r,foilBottom,memory[5]);
    if(foilBottom<14) p.hline(17-r,14+r,neck-2,memory[3]);
    const ink=(stock>>16)<150 ? paper[6] : glass[1];
    const y=mark==='sun'?42:Math.round((edge+60)/2),a=w-3,l=16-a,h=15+a;
    const rh=mark==='sun'?16:mark==='waves'||mark==='hill'?7:9;
    if(mark==='pair') for(let n=1;n<24;n+=3) p.hline(l,h,38+n,0xb99055);
    for(let j=-rh;j<=rh;j++) {
        const k=cut==='round'?Math.max(0,Math.abs(j)-rh+5):cut==='slope'?Math.max(0,Math.abs(j)-rh+2):0;
        p.hline(l+k,h-k,y+j,Math.abs(j)===rh?glass[1]:mix(stock,glass[1],.32));
        if(Math.abs(j)<rh) p.hline(l+k+1,h-k-1,y+j,stock);
        if(Math.abs(j)<rh-2) p.put(l+k+1,y+j,mix(stock,gleam,.36));
    }
    for(const sign of [-1,1]) p.hline(l+4,h-4,y+sign*(rh-2),mix(stock,ink,.63));
    device(p,mark,16,y,ink);
    if(mark==='sun') p.rect(11,52,10,2,0xb98f54);
    if(mark==='star')p.disc(16,22,3,0x8a3931);
    if(mark==='rye')p.rect(7,54,18,3,0x462a25);
    if(mark==='tower')p.hline(10,21,30,steel[5]);
    const signature=Buffer.from(p.albedo).toString('base64');
    assert.ok(!masks.has(signature),id); masks.add(signature);
    paint('Service/Bottles',id,p,true);
}
