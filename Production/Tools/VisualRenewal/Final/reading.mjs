import {paint,rng,surface} from './paint.mjs';
import {cloth,memory,paper} from './palette.mjs';

const save=(name,pb)=>paint('Reading',name,pb,true);
function cut(b,x,y,w,h,k,c) {
    for(let i=0;i<h;i++) {
        const d=Math.max(0,k-Math.min(i,h-1-i));
        b.hline(x+d,x+w-d-1,y+i,c);
    }
}
const dark=0x13151b, brass=0xad8255, bright=0xffdb91, thread=0x6f6453;
for(const [name,bg,edge,lip] of [
    ['Linen',0x21252a,0x65574b,0x977957],['Facing',0x262730,0x806345,0xb88f58],
    ['Key',0x373337,0x61554a,0x806952],['Call',0x304443,0x856c4d,0xb79768],
    ['Over',0x4b4236,0xa77d4a,0xe3b571],['Down',0x272027,brass,bright],
    ['Off',0x29292e,0x403e40,0x5a5652],['Row',0x292b30,0x302f32,0x39383a],
    ['Picked',0x474031,0x806546,0x98784d]]) {
    const cover=name==='Facing', panel=cover||name==='Linen', h=panel?56:22, w=panel?64:36;
    const b=surface(w,h),corner=panel?6:3;
    cut(b,0,0,w,h,corner,dark);
    cut(b,1,1,w-2,h-3,corner-1,edge);
    cut(b,2,2,w-4,h-5,corner-1,bg);
    b.hline(corner+2,w-corner-3,1,lip);
    if(panel) {
        cut(b,3,3,w-6,h-7,4,dark); cut(b,4,4,w-8,h-9,4,bg);
        b.vline(5,7,h-8,0x52483e); b.vline(w-6,7,h-8,0x413c39);
        for(const j of [0,1]) for(const i of [0,1]) {
            const x=i?w-10:9,y=j?h-10:8,l=i?-1:1,v=j?-1:1;
            b.hline(x,x+8*l,y,thread); b.vline(x,y,y+7*v,thread); b.put(x+l,y+v,brass);
            b.rect(x+4*l-1,y+3*v-1,2,2,0x4f4741);
        }
        if(cover) {
            b.rect(6,10,8,h-21,0x584638); b.vline(8,9,h-11,0x927355);
            b.vline(14,9,h-10,0x181a1e); b.vline(15,8,h-10,0x53483c);
        }
    } else if(name==='Picked') {
        b.rect(2,4,3,14,bright); b.vline(6,5,16,brass);
    } else if(name==='Off') {
        for(const x of [3,5]) {
            b.line(x,6,x+2,4,0xb29b79);
            b.line(w-1-x,h-7,w-3-x,h-5,0xb29b79);
        }
    } else if(name==='Down') {
        b.hline(3,w-4,h-3,memory[4]); b.hline(4,w-5,2,dark);
    }
    save(name,b);
}
const focus=surface(32,20);
for(const [x,l] of [[0,1],[31,-1]]) for(const [y,v] of [[0,1],[19,-1]]) {
    for(let i=0;i<2;i++) {
        focus.hline(x+l,x+11*l,y+i*v,bright);
        focus.vline(x+i*l,y+v,y+6*v,bright);
    }
    focus.put(x,y,0xb39567);
}
save('Brackets',focus);

function twig(b,x,y,s,c,a) {
    for(let i=0;i<10;i++) {
        b.line(x+i*s,y-i-1,x+(i+1)*s,y-i-2,c);
        if(i%3!==1) continue;
        b.line(x+i*s,y-i-2,x+(i-1)*s,y-i-6,a);
        b.line(x+(i+1)*s,y-i-1,x+(i+5)*s,y-i,c);
    }
}
// Line art remains separate from Korean type, with no recipe or guest identity.
const plate=surface(94,32);
for(const d of [1,-1]) {
    twig(plate,47+d*14,26,d,brass,thread); twig(plate,47+d*26,21,d,thread,cloth[4]);
    plate.hline(47+d*3,47+d*25,27,thread); plate.put(47+d*11,24,memory[4]);
}
plate.line(39,9,47,17,0xe3c08b); plate.line(55,9,47,17,0xc29962);
plate.hline(39,55,9,0xffdb97); plate.hline(43,51,12,0x8d6348);
plate.vline(47,17,24,0xdfb776); plate.hline(43,51,24,brass); plate.hline(45,49,23,brass);
plate.line(49,9,54,3,0x9b9d76); plate.put(55,3,0xd9c793);
save('Plate',plate);
const hem=surface(192,14);
for(let i=0;i<9;i++) {
    hem.hline(i*16+46,52+i*16,8,i%3?0x564d42:0x685a47);
    hem.hline(i*16+46,51+i*16,9,0x373236);
}
twig(hem,20,13,-1,0xb28d63,0x816a53); twig(hem,24,13,1,0xb28d63,0x816a53);
hem.rect(21,6,3,3,memory[3]);
save('Hem',hem);
const book=surface(18,16);
for(const x of [1,9]) {
    book.rect(x,3,8,11,0x98704a); book.rect(x+1,2,6,10,0xe5c68d);
    book.rect(x+2,3,4,8,0x444142); book.hline(x+2,x+4,5,0x9b815a);
}
book.rect(8,4,2,11,0xdeb880);
save('BookMark',book);

for(let i=0;i<3;i++) {
    const b=surface(16,18);
    b.rect(2,2,12,15,i===0?0x877662:0xd7ae74); b.rect(3,3,10,13,0x3a3533);
    b.rect(12,2,2,2,0x3a3533); b.hline(10,11,4,brass);
    if(i>0) { b.hline(5,10,7,0xf0d3a0); b.hline(5,8,9,0xe4ba7e); }
    if(i===2) { b.hline(5,10,11,0xc39457); b.rect(9,12,3,5,bright); }
    save(['BlankPage','HeardPage','KeptPage'][i],b);
}
const sheet=surface(466,302), random=rng(84);
cut(sheet,0,0,466,302,6,dark);
cut(sheet,1,1,464,299,5,0x704e39); cut(sheet,3,3,460,295,4,0x493731);
cut(sheet,5,5,456,291,3,0x997652); cut(sheet,5,4,455,290,2,0xd2b284);
cut(sheet,6,4,453,288,2,0xe1cda5);
sheet.hline(9,455,4,0xf0deb9); sheet.vline(6,8,287,0xecd8ae);
sheet.hline(8,456,293,0x846845); sheet.hline(9,456,294,0xb49b73);
for(let i=0;i<215;i++) {
    const x=9+Math.floor(random()*437),y=8+Math.floor(random()*278);
    sheet.hline(x,x+Math.floor(random()*6),y,i%3===0?0xddc89f:0xe4cfa8);
}
sheet.vline(10,9,287,0xbfa377); sheet.vline(12,9,287,0xceb485);
for(const y of [19,60,103,146,189,232,275]) {
    sheet.rect(4,y,7,2,0x6c4b38); sheet.rect(4,y,6,1,0xb29266);
}
sheet.rect(425,1,16,31,0x8e7856); sheet.rect(424,0,16,31,0x455a50);
sheet.vline(426,2,32,0x6f7b61); sheet.vline(438,1,33,0x354c47);
for(let i=0;i<6;i++) {
    sheet.hline(424,430-i,31+i,0x455a50); sheet.hline(433+i,439,31+i,0x455a50);
}
sheet.rect(430,13,4,4,paper[4]); sheet.rect(431,11,2,8,paper[5]); sheet.hline(428,435,15,paper[5]);
twig(sheet,390,26,1,0x9f7957,0xba9a6e); twig(sheet,402,28,1,0xaf8d63,0xc6a979);
save('Leaf',sheet);
