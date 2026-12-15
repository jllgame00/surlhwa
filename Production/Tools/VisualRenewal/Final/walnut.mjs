// Q1 joinery. Shared worktop cut at the exact inside corners of the two returns.
import {clamp,hex,paint,pool,rng,surface} from './paint.mjs';
import {cloth} from './palette.mjs';
const wood=hex('17151d 21191f 291c20 322222 3b2624 462b26 513026 5b372a 673e2e 744534 804f37 90583b 9e6745 ab744c be8758 d19860 e4ac6a f1bd78');
const color=i=>wood[clamp(Math.round(i),0,wood.length-1)];
const level=new Map(wood.map((c,i)=>[c,i]));
const natural=process.argv.includes('--ambient');

function finish(name,b,light) {
    for(let y=0;y<b.h;y++) for(let x=0;x<b.w;x++) {
        const tone=level.get(b.colorAt(x,y));
        if(tone==null) throw Error(name+' has an unpainted area');
        const [shade,spill]=light(x,y);
        const f=clamp(tone+shade+(natural?0:spill),0,wood.length-1);
        const a=color(Math.floor(f)),c=color(Math.ceil(f)),t=Math.round((f%1)*4)/4;
        b.put(x,y,[0,8,16].reduce((v,s)=>v|(Math.round(((a>>s)&255)*(1-t)+((c>>s)&255)*t)<<s),0));
    }
    paint('Room',name,b);
}

function planks(w,h,width,seed,v,bond=false) {
    const b=surface(w,h),r=rng(seed);
    for(let y=0;y<h;y+=width) {
        const bh=Math.min(h-y,width);
        for(let x=bond?-Math.floor(r()*75):0;x<w;) {
            const end=bond?x+68+Math.floor(r()*82):w, k=v+(r()>.54?1:0);
            b.rect(x,y,end-x,bh,color(k));
            b.hline(x,end-1,y,color(k-2));
            b.hline(x+1,x+Math.floor((end-x)*(.24+r()*.7)),y+1,color(k+1));
            if(bond) {
                b.vline(x,y,y+bh-1,color(k-2)); b.hline(x+2,x+4,y+bh-2,color(k-1));
                b.put(end-3,y+2,color(k-2)); b.put(x+2,y+2,color(k-2));
            }
            for(let n=0;n<(end-x)*bh/80;n++) {
                const a=x+2+Math.floor(r()*(end-x-7)),t=y+2+Math.floor(r()*(bh-3));
                const d=Math.min(end-2,a+7+Math.floor(r()*21)), ink=color(k+(r()>.57?1:-1));
                b.hline(a,d,t,ink);
                if(d-a>11) b.hline(d-5,d+1,t-1,ink);
            }
            if(bh>=8 && r()>.18) {
                const i=x+13+Math.floor(r()*(end-x-31)),j=y+Math.floor(bh*.62);
                b.hline(i-8,i-3,j+1,color(k-1)); b.hline(i-3,i+3,j,color(k-2));
                b.hline(i+3,i+13,j-1,color(k-1)); b.hline(i-4,i+3,j-2,color(k+1));
                b.hline(i-2,i+6,j+1,color(k+1));
            }
            x=end;
        }
    }
    return b;
}
const copy=(b,w,h,pick)=>{
    const p=surface(w,h);
    for(let y=0;y<h;y++) for(let x=0;x<w;x++) p.put(x,y,b.colorAt(...pick(x,y)));
    return p;
};
const floor=planks(308,196,11,148,3,true);
const seats=[-2.2,-.55,1.15,2.4].map(x=>Math.round((4.8+x)*32));
finish('Boards',floor,(x,y)=>{
    const d=Math.abs(154-x);
    const shade=Math.max(0,1.8-y*.15,d>122?1.9-(d-123)*.22-Math.max(0,y-142)*.22:0,
        d<127?2.4-Math.abs(y-142)*.25:0,...seats.map(cx=>2.4*pool(x,y,cx,162,11,8)));
    const spill=pool(d,y,123,16,39,42)*2.6+pool(x,y,80,85,67,50)*1.5+
        pool(x,y,179,44,62,29)*1.4+pool(x,y,61,186,34,16)*1.1;
    return [-shade,spill];
});
const rear=copy(planks(66,308,12,71,4),308,66,(x,y)=>[y,x]);
for(const x of [1,34,111,192,269,302]) {
    rear.rect(x,0,5,66,wood[2]); rear.rect(x+1,0,3,66,wood[6]);
    rear.vline(x+1,0,65,wood[8]); rear.vline(x+3,8,63,wood[4]);
    for(const y of [6,57]) { rear.put(x+2,y,wood[1]); rear.put(x+2,y+1,wood[9]); }
}
rear.rect(0,0,308,3,wood[2]); rear.hline(0,307,3,wood[7]);
rear.rect(0,60,308,6,wood[3]); rear.hline(0,307,60,wood[8]); rear.hline(0,307,62,wood[1]);
finish('Wainscot',rear,(x,y)=>{
    const d=Math.abs(154-x);
    return [-.5-(y<8?1-y/8:0)-(d<112&&d>42&&[28,29,50,51].includes(y)?1:0),
        pool(d,y,133,14,18,18)*8.8+pool(d,y,77,26,41,22)*1.35+pool(d,y,0,16,13,16)*2];
});

function panel(w,n) {
    const b=planks(w,28,9,91,4);
    for(let i=0;i<n;i++) {
        const a=Math.round(w*i/n),z=Math.round(w*(i+1)/n)-1;
        b.rect(a,0,6,28,wood[3]); b.vline(a+1,1,25,wood[7]); b.vline(a+4,1,25,wood[6]);
        b.vline(a+5,2,26,wood[1]); b.vline(a+6,3,23,wood[7]); b.vline(z,2,25,wood[1]);
        b.rect(a+7,4,z-a-7,18,wood[2]);
        b.rect(a+8,5,z-a-9,16,wood[5]); b.hline(a+8,z-1,20,wood[7]);
        b.vline(a+8,6,19,wood[3]); b.vline(z-2,6,19,wood[6]);
        b.hline(a+10,z-9,7+(i%4),wood[4]); b.hline(a+14,z-5,15,wood[4]);
        b.hline(a+11,z-11,16,wood[6]); b.hline(z-7,z-3,17,wood[6]);
        for(const y of [4,21]) { b.put(a+2,y,wood[10]); b.put(a+2,y+1,wood[1]); }
    }
    b.rect(0,0,w,2,wood[1]); b.hline(0,w-1,23,wood[7]); b.rect(0,25,w,3,wood[2]);
    return b;
}
finish('CounterFaces',panel(248,6),(x,y)=>[-2*Math.exp(-y/6)-y*.03,1.5*pool(x,y,46,7,55,21)+.8*pool(x,y,196,4,37,13)]);
finish('EndFaces',panel(115,3),(x,y)=>[-2*Math.exp(-y/5)-.6,1.4*pool(x,y,80,4,30,14)]);

const bar=planks(256,34,11,47,8);
bar.hline(0,255,1,wood[11]); bar.hline(0,255,30,wood[6]);
bar.hline(0,255,31,wood[12]); bar.hline(0,255,32,wood[9]); bar.hline(0,255,33,wood[5]);
for(const [a,z,y] of [[0,21,31],[32,52,32],[76,100,30],[132,143,31],[172,191,31],[226,252,30]]) bar.hline(a,z,y,wood[11]);
for(const [x,y] of [[66,17],[180,9],[85,21]]) {
    bar.hline(x-2,x+2,y-4,wood[7]); bar.line(x+4,y-2,x+5,y,wood[7]);
    bar.line(x-4,y+2,x-2,y+4,wood[7]); bar.hline(x-2,x+2,y+4,wood[10]);
}
const shine=(x,y)=>{
    const d=Math.abs(x-128);
    return [-1-.75*pool(x,y,156,109,14,7),5.5*pool(d,y,109,6,19,26)+4*pool(x,y,18,50,16,19)
        +2.4*pool(x,y,34,113,41,14)+1.8*pool(x,y,223,103,39,21)+.65*pool(x,y,102,111,45,17)];
};
for(const left of [true,false]) {
    const board=planks(118,35,12,left?12:27,8);
    board.hline(0,117,1,wood[11]); board.hline(0,117,32,wood[6]);
    board.hline(0,117,33,wood[11]); board.hline(0,117,34,wood[6]);
    const start=left?0:221;
    const side=copy(board,35,118,(x,y)=>[y,x]);
    for(let y=95;y<118;y++) for(let x=0;x<35;x++) side.put(x,y,bar.colorAt(x+start,y-95));
    finish(left?'CandleReturn':'PitcherReturn',side,(x,y)=>shine(x+start,y));
}
finish('Walnut',bar,(x,y)=>shine(x,y+95));
const lip=planks(256,4,4,401,6);
lip.hline(0,255,0,wood[10]); lip.hline(0,255,2,wood[5]); lip.hline(0,255,3,wood[3]);
finish('RubbedEdge',lip,(x,y)=>[0,1.8*pool(x,y,39,1,51,5)+1.2*pool(x,y,227,2,32,7)]);

const pad=surface(46,27);
pad.rect(0,0,46,27,cloth[0]); pad.rect(1,1,44,24,cloth[2]);
pad.rect(2,2,42,22,cloth[1]); pad.rect(4,4,38,18,cloth[2]);
for(let y=4;y<22;y+=2) for(let x=4+y%4;x<41;x+=5) pad.hline(x,x+1,y,0x323c3e);
for(let x=3;x<42;x+=4) for(let y of [2,23]) pad.hline(x,x+1,y,0x706052);
for(let y=4;y<22;y+=4) for(let x of [2,43]) pad.vline(x,y,y+1,0x655748);
pad.rect(38,18,5,3,cloth[4]); pad.hline(39,41,19,cloth[5]);
paint('Room','ServiceMat',pad);
