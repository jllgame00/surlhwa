// Node 22+. PixelCore's CPU painter is also the native-size sprite export path.
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {PixelBuf} from '../../../../.agents/skills/pixelcore/assets/engine/gfx/pixelbuf.js';
import {paintSurface} from '../../../../.agents/skills/pixelcore/assets/engine/paint/form-surface.js';
import {formFlat,formRound,formBevel} from '../../../../.agents/skills/pixelcore/assets/engine/paint/form-frame.js';
import {shapeRect,shapePoly,shapeEllipse,shapeMask} from '../../../../.agents/skills/pixelcore/assets/engine/paint/form-shape.js';
import {createUiBuffer} from '../../../../.agents/skills/pixelcore/assets/engine/ui/uimock.js';
import {panel} from '../../../../.agents/skills/pixelcore/assets/engine/ui/ui.js';
import {decodePNG,encodePNG} from '../../../../.agents/skills/pixelcore/scripts/lib/png.mjs';

const here=path.dirname(fileURLToPath(import.meta.url));
const assets=path.resolve(here,'../../../Unity/Assets/Surlhwa');
const out=path.join(assets,'VisualRenewalV0');
const bench=path.join(assets,'BartendingPrototype/Resources/WorkbenchArt');
const evidence=path.resolve(here,'../../../Validation/PixelCoreV0/Workbench');
const colors=s=>s.split(' ').map(x=>parseInt(x,16));
const silver=colors('252d36 425463 71858a a4ada7 e8d7b3');
const copper=colors('332e32 59433c 976946 c49060 ddba80');
const ice=colors('384b55 5e777d 93aaa6 b7c8b9 e1e1c5');
const glass=colors('293338 445751 687b74 99a69a d1cdb1');
const amber=colors('372824 59402f 79512e a16e3f bf905b');
const paper=colors('59493f 8f7357 b39b74 d0bb94 e0ceab');
const bark=colors('322b2c 443333 594033 6c4a38 865d44');
const blue=colors('222b36 2d3a47 394e5b 4e6471 6d8185');
const asImage=(w,h)=>({width:w,height:h,data:new Uint8Array(w*h*4)});
const save=(folder,name,img)=>fs.writeFileSync(path.join(folder,name+'.png'),encodePNG(img));
function sheet(w,h) {
  const pb=new PixelBuf(w,h);
  const draw=(s,r,kind='flat',step=Math.floor(r.length/2))=>{
    const f=kind==='round'?formRound({of:'cylinder',box:[s.x,s.y,s.w,s.h],bands:5,light:[-.85,-.35]}):
      kind==='bevel'?formBevel(s,{width:2}):formFlat();
    paintSurface(pb,s,f,{ramp:r,body:step,light:{unlit:true}},{ztest:false,shade:{light:[-.85,-.35],steps:1.5}});
  };
  const fill=(s,c)=>draw(s,[c]);
  return {pb,draw,fill,rect:(x,y,w,h,c)=>fill(shapeRect(x,y,w,h),c),
    poly:(pts,c)=>fill(shapePoly(pts),c),
    oval:(x,y,rx,ry,c)=>fill(shapeEllipse(x,y,rx,ry),c),
    image(){const im=asImage(w,h);for(let i=0;i<w*h;i++){
      im.data.set(pb.albedo.subarray(i*4,i*4+3),i*4);im.data[i*4+3]=pb.aux[i*4]?255:0;
    }return im;}};
}
function glassTool(name) {
  const original=decodePNG(fs.readFileSync(path.join(bench,name+'.png')));
  const {width:w,height:h}=original;
  const alpha=Uint8Array.from({length:w*h},(_,i)=>original.data[i*4+3]);
  const p=sheet(w,h), shape=shapeMask(alpha,w,h), a=p.rect,b=p.poly,e=p.oval;
  const normalized=(xy)=>xy.map((n,i)=>n*(i%2?h:w));
  const band=(x,y,ww,hh,c)=>a(Math.round(x*w),Math.round(y*h),Math.max(1,Math.round(ww*w)),Math.max(1,Math.round(hh*h)),c);
  const patch=(pts,c)=>b(normalized(pts),c);
  if(name==='jigger'||name==='shaker'){
    p.draw(shape,silver,'round');
    const waist=name==='jigger'?.52:.86;
    patch([.08,.07,.22,.11,.39,waist,.31,waist],silver[4]);
    patch([.22,.12,.32,.15,.47,waist,.39,waist],silver[2]);
    patch([.64,.11,.82,.08,.69,waist,.54,waist],silver[0]);
    patch([.84,.1,.92,.08,.78,waist,.69,waist],copper[3]);
    e(w*.5,h*.065,w*.446,h*.06,silver[1]);e(w*.50,h*.052,w*.435,h*.041,silver[4]);
    e(w*.515,h*.058,w*.35,h*.029,silver[0]);
    if(name==='jigger') {
      band(.27,.49,.47,.055,copper[2]);band(.31,.48,.38,.024,copper[4]);
      patch([.36,.56,.44,.57,.30,.95,.14,.92],silver[4]);
      patch([.56,.56,.65,.55,.83,.91,.69,.95],silver[0]);
      e(w*.5,h*.94,w*.38,h*.032,silver[2]);
    } else {
      band(.02,.16,.96,.02,silver[1]);band(.09,.185,.79,.012,copper[2]);
      patch([.14,.21,.19,.22,.32,.8,.27,.84],silver[3]);
      e(w*.5,h*.91,w*.30,h*.043,silver[0]);band(.26,.89,.48,.018,copper[3]);
    }
  } else if(name==='cocktail'){
    p.draw(shape,glass,'round');
    patch([.08,.075,.15,.095,.49,.48,.45,.49],glass[4]);
    patch([.86,.075,.92,.065,.54,.49,.51,.49],glass[3]);
    band(.485,.48,.022,.37,glass[4]);
    e(w*.5,h*.91,w*.28,h*.065,glass[2]);e(w*.5,h*.895,w*.22,h*.031,glass[4]);
    e(w*.5,h*.055,w*.47,h*.036,glass[4]);e(w*.5,h*.055,w*.41,h*.018,glass[1]);
  } else if(name==='mixing'||name==='rocks'){
    p.draw(shape,glass,'round');
    patch([.10,.12,.15,.13,.22,.73,.19,.82],glass[4]);
    patch([.78,.16,.82,.14,.77,.73,.74,.68],glass[3]);
    for(let i=0;i<4;i++) {
      const x=.16+i*.17;
      patch([x,.79,x+.065,.90,x+.12,.77,x+.07,.94],glass[2]);
    }
    e(w*.5,h*.065,w*.48,h*.048,glass[1]);e(w*.5,h*.057,w*.453,h*.029,glass[4]);
    e(w*.5,h*.058,w*.39,h*.017,glass[1]);band(.18,.91,.62,.028,glass[3]);
  } else if(name==='rye_whiskey'){
    p.draw(shape,amber,'round');
    band(.28,.02,.46,.105,0x354d46);band(.29,.12,.42,.035,copper[4]);
    band(.32,.17,.08,.13,amber[4]);patch([.16,.35,.26,.31,.22,.58,.15,.59],amber[4]);
    band(.11,.515,.78,.25,paper[1]);band(.13,.535,.72,.211,paper[3]);
    band(.13,.568,.72,.017,copper[2]);band(.13,.715,.72,.017,copper[2]);
    patch([.46,.68,.5,.59,.53,.59,.49,.68],0x425448);
    patch([.49,.65,.385,.61,.38,.58,.49,.62],0x425448);
    patch([.50,.64,.60,.58,.64,.58,.58,.64],0x425448);
    band(.18,.79,.053,.13,amber[4]);band(.74,.82,.04,.08,amber[2]);band(.23,.95,.52,.023,copper[2]);
  } else if(name==='spoon'){
    p.draw(shape,silver,'bevel');
    for(let n=0;n<11;n++) {const x=14+n*7;const y=h-11-n*4.9; a(x,y,3,2,n%3?copper[3]:silver[4]);}
    patch([.02,.93,.13,.85,.17,.84,.09,.94],silver[4]);
  } else {
    p.draw(shape,ice,'bevel');
    for (const [x,y,s] of [[.3,.03,.48],[.05,.39,.47],[.53,.36,.44]]) {
      patch([x,y+.10,x+s*.46,y,x+s*.85,y+.1,x+s*.36,y+.2],ice[4]);
      patch([x+s*.35,y+.20,x+s*.84,y+.11,x+s*.77,y+.35,x+s*.28,y+.48],ice[2]);
    }
  }
  const im=p.image();
  for(let i=0;i<w*h;i++) {im.data[i*4+3]=alpha[i]; if(!alpha[i]) im.data.fill(0,i*4,i*4+3);}
  return im;
}

// The window, cabinetry and serving mat use the existing 4E stage and mouth coordinates.
function counter() {
  const p=sheet(480,270),r=p.rect,b=p.poly,e=p.oval;
  r(0,0,480,270,bark[0]);r(0,26,480,68,bark[1]);
  r(134,23,212,74,blue[3]);r(136,26,208,24,blue[1]);r(136,50,208,15,blue[2]);
  b([135,82,161,63,175,69,195,53,218,73,242,64,264,76,295,58,324,69,345,59,345,95,135,95],0x536a73);
  b([135,87,167,73,180,75,208,64,223,76,247,72,270,80,297,68,331,81,345,76,345,96,135,96],0x677a7a);
  for(const [x,y,h] of [[146,56,33],[154,70,23],[182,60,27],[271,69,20],[318,53,39],[333,61,31]]) {
    r(x,y+5,2,h,blue[1]);for(let j=1;j<=4;j++) b([x,y+(j-1)*h/6,x-j*1.75,y+j*h/5,x+j*1.7,y+j*h/5],blue[1]);
  }
  for(const x of [135,185,237,289,341]){r(x,24,4,70,bark[0]);r(x+3,25,1,69,0x9b7960);}
  r(134,54,211,3,bark[1]);r(132,92,216,4,bark[3]);
  for(const [l,rr] of [[4,126],[353,478]]) {
    r(l,30,rr-l,60,0x30292a);r(l+4,33,rr-l-8,4,bark[0]);r(l+3,75,rr-l-7,3,bark[4]);r(l+3,78,rr-l-7,4,bark[0]);
    for(const [dx,base,w,h,col] of [[7,74,6,18,0x4b5850],[16,74,8,23,0x71583d],[29,74,7,15,0x52655b],[41,74,10,24,0x75583f],[63,74,6,20,0x4e5b50],[75,74,9,17,0x7c5d49],[89,74,8,23,0x47594f]]) {
      const x=l+dx;r(x+w/2-1,base-h,3,5,col);b([x+w/2-1,base-h+4,x+w/2+2,base-h+4,x+w,base-h+8,x+w,base,x,base,x,base-h+8],col);
      r(x+2,base-h+8,1,5,0xa58d67);r(x+1,base-6,w-2,3,0x978569);
    }
  }
  for(const x of [112,363]) {
    r(x,21,2,18,copper[1]);b([x-2,38,x+4,38,x+10,49,x-8,49],copper[2]);r(x-7,49,16,2,copper[4]);r(x-3,51,7,2,0xf0d29d);
  }
  r(0,96,480,174,bark[2]);r(0,97,480,3,copper[2]);
  let seed=741;const rand=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
  for(let row=0;row<9;row++){
    const y=102+row*18;r(0,y+15,480,2,bark[1]);
    for(let j=0;j<11;j++){const x=Math.floor(rand()*475),yy=y+Math.floor(rand()*13);
      const length=8+Math.floor(rand()*23);r(x,yy,length,1,j%4?bark[3]:bark[1]);r(x+length,yy+1,4,1,bark[3]);}
  }
  b([64,103,417,103,453,178,27,178],0x292d2e);b([65,104,415,104,448,175,32,175],0x424a46);
  b([66,106,414,106,446,173,34,173],0x303936);
  for(let i=0;i<40;i++)r(68+i*8.7,106,3,1,0x777467);
  for(let i=0;i<53;i++)r(36+i*7.6,172,3,1,0x777467);
  r(0,181,480,3,bark[0]);
  // Window bevels, two patches of drift, and a long crescent catching the cold light.
  for(const x of [137,187,239,291]){r(x,29,41,1,0x52646b);r(x,30,1,19,0x52646b);}
  e(219,40,5,5,0xcac2a3);e(221,38,5,5,blue[1]);
  for(const [x,y,w] of [[143,78,5],[164,73,6],[175,76,4],[216,74,5],[254,74,4],[278,77,6],[298,73,8],[332,80,4]])r(x,y,w,1,0x9faba2);
  for(const [x,y] of [[146,37],[158,46],[199,31],[213,49],[246,38],[266,34],[313,36],[324,44]])r(x,y,2,1,0x93a6a4);
  for(const x of [2,127,347,475]){r(x,26,3,68,0x221f25);r(x+2,29,1,45,0x805e49);}
  for(const x of [112,363]){
    r(x-1,33,4,3,copper[3]);b([x-2,38,x+1,38,x-3,47,x-6,47],copper[4]);
    r(x-3,52,7,2,0xf3d89d);r(x-1,54,3,1,0xd2a061);
  }
  for(const [x,y,w] of [[24,79,10],[82,78,8],[279,94,23],[370,80,13],[428,79,9]]){
    r(x,y,w,1,0x9d7957);r(x+2,y+1,w-4,1,0x594637);
  }
  // Left folds on the towelling occupy the space between the fixed bucket and jigger.
  b([77,150,96,147,103,157,81,160],0x455653);
  for(let i=0;i<3;i++) b([79+i*5,151,80+i*5,150,85+i*5,158,84+i*5,159],0x718079);
  const im=p.image();
  for(let y=0;y<im.height;y++)for(let x=0;x<im.width;x++){
    const v=(y*im.width+x)*4;
    const left=Math.exp(-(((x-112)/41)**2+((y-60)/37)**2));
    const right=Math.exp(-(((x-363)/47)**2+((y-64)/40)**2));
    const moon=Math.exp(-(((x-220)/43)**2+((y-48)/29)**2));
    const shade=Math.min(1,Math.hypot((x-245)/290,(y-110)/200));
    const delta=left+right;
    for(const [i,gain,cold] of [[0,44,2],[1,27,6],[2,9,9]])
      im.data[v+i]=Math.max(0,Math.min(255,Math.round((im.data[v+i]+delta*gain+moon*cold)*(1-.17*shade))));
  }
  return im;
}

const toolNames=['rye_whiskey','jigger','mixing','rocks','cocktail','shaker','spoon','ice'];
for(const name of toolNames) save(path.join(out,'ToolsArt'),name,glassTool(name));
save(path.join(out,'ToolsArt'),'workbench',counter());
const drop=sheet(36,30);
drop.draw(shapePoly([18,2,22,12,29,19,28,24,23,28,15,28,9,24,9,20]),amber,'round');
drop.poly([14,18,17,14,15,22,12,23],copper[4]);
save(path.join(out,'ToolsArt'),'liquid-material',drop.image());

const uiOut=path.join(out,'Interface');
function surface(w,h,render){
  const u=createUiBuffer(w,h);u.clear(0,0);render(u);return {width:w,height:h,data:u.data};
}
const glyphs={
  book:['......xx....','..xxx.x.xxx.','.x...x....x.','.x...x....x.','.x...x....x.','.x...x....x.','.xxxx.xxxxx.','.....x......'],
  glass:['.xxxxxxxxxx.','..x......x..','...x....x...','....x..x....','.....xx.....','.....xx.....','.....xx.....','...xxxxxx...'],
  turn:['......xx....','.......xx...','........xx..','..xxxxxxxxx.','..xxxxxxxxx.','........xx..','.......xx...','......xx....']
};
for(const [name,rows] of Object.entries(glyphs))save(uiOut,'icon-'+name,surface(12,8,u=>{
  rows.forEach((s,y)=>[...s].forEach((bit,x)=>{if(bit==='x')u.px(x,y,0xe3c79c);}));
}));
save(uiOut,'cloth-strip',surface(160,46,u=>{
  panel(u,0,1,160,45,{fill:0x24292b,frame:0x84694e,frameLo:0x1a1f23,cut:2});
  u.rect(3,2,154,1,0x4c4841);u.rect(4,5,2,35,0x5f574a);
  for(let x=10;x<150;x+=7)u.rect(x,42,3,1,0x474942);
  u.rect(1,9,3,9,0xae865c);u.rect(1,10,2,6,0xd2af7e);
}));
save(uiOut,'ledger',surface(264,142,u=>{
  panel(u,0,3,264,139,{fill:0x443436,frame:0x735343,frameLo:0x25272a,cut:2});
  panel(u,4,4,255,135,{fill:0x9e8669,frame:0x604d40,frameLo:0x685440,cut:1});
  u.rect(6,5,251,129,0xcbbc97);u.rect(7,3,249,129,0xd2c19e);
  u.rect(8,2,120,127,0xd8c7a5);u.rect(129,1,126,129,0xd1bd97);
  for(const [x,c] of [[124,0xcfba95],[126,0xbfa782],[128,0xa18868],[129,0x8c7056],[130,0xaf9874],[132,0xc5ae88]])u.rect(x,4,2,124,c);
  for(let n=0;n<5;n++) {u.rect(129,15+n*24,2,4,0x795f4c);u.rect(130,16+n*24,1,2,0xd6c89f);}
  u.rect(221,1,8,13,0x56675e);u.rect(221,14,3,2,0x56675e);u.rect(226,14,3,2,0x56675e);
  for(let i=0;i<3;i++){u.rect(11+i*2,131+i*2,110-i*4,1,0xb6a07d);u.rect(137+i,130+i*2,115-i*3,1,0xb19a76);}
  u.rect(12,8,7,1,0xba9b77);u.rect(12,8,1,7,0xba9b77);
}));
save(uiOut,'recipe-leaf',surface(176,124,u=>{
  panel(u,3,4,173,120,{fill:0x7a6757,frame:0x89735a,frameLo:0x483b36,cut:1});
  panel(u,0,0,173,120,{fill:0xd6c4a2,frame:0xb39a75,frameLo:0x837054,cut:2});
  u.rect(7,5,1,108,0xb5a17c);u.rect(10,6,1,105,0xc9b18a);
  for(let y=20;y<110;y+=20){u.rect(5,y,3,2,0x94795c);u.rect(5,y,2,1,0x6e594a);}
  u.rect(136,0,9,13,0x52665c);u.rect(136,13,3,2,0x52665c);u.rect(142,13,3,2,0x52665c);
}));
for(const state of ['idle','focus','pressed','selected','disabled']){
  save(uiOut,'control-'+state,surface(53,14,u=>{
    const low=state==='pressed'?1:0;
    const frame=state==='focus'?0xe4c68b:state==='selected'?0xb68d60:0x746756;
    panel(u,0,low,53,14-low,{fill:state==='pressed'?0x23292b:state==='disabled'?0x353738:0x3c3c38,frame,frameLo:0x27292a,cut:1});
    if(state==='focus'){u.rect(1,1,6,1,0xf0dfb3);u.rect(1,1,1,5,0xf0dfb3);u.rect(46,12,6,1,0xe1c28b);}
    if(state==='selected'){u.rect(4,2,3,7,0xdfb77b);u.rect(5,9,1,1,0xdfb77b);}
    if(state==='disabled'){u.rect(4,7,5,1,0x969282);}
  }));
}
// Hatching is printed on the recipe page, distinct from the dynamic glass on the mat.
save(uiOut,'rocks-study',surface(64,60,u=>{
  const p=sheet(64,60);
  p.oval(33,50,23,3,0xb4a080);p.poly([9,12,55,12,51,46,47,50,15,50,12,46],0x5d7068);
  p.poly([11,13,53,13,49,44,46,47,17,47,14,43],0xc7bd98);
  p.poly([13,25,52,25,49,43,46,46,17,46,15,42],0xae7651);
  p.oval(32,25,19,3,0xc49764);p.oval(32,12,23,5,0x5b695f);p.oval(32,12,20,3,0xcabe9a);
  p.poly([13,17,16,17,19,39,17,42],0xe4d4ae);
  for(let i=0;i<4;i++){let x=19+i*7;p.poly([x,37,x+3,43,x+6,36,x+4,45],0x8f7358);}
  p.poly([44,17,46,16,43,34,41,36],0x667a71);p.rect(18,47,28,1,0xe2cc9f);
  const im=p.image();u.data.set(im.data);
}));
const manifest={source:'PixelCore PixelBuf / shape / form / paintSurface and software UiBatch',collisions:{}};
for(const name of toolNames){
  const before=decodePNG(fs.readFileSync(path.join(bench,name+'.png'))),after=decodePNG(fs.readFileSync(path.join(out,'ToolsArt',name+'.png')));
  let changed=0;for(let i=3;i<before.data.length;i+=4)if(before.data[i]!==after.data[i])changed++;
  if(changed||after.width!==before.width||after.height!==before.height)throw Error(name+' input silhouette changed');
  manifest.collisions[name]={width:after.width,height:after.height,changedAlphaPixels:changed};
}
fs.writeFileSync(path.join(evidence,'skin-mask-checks.json'),JSON.stringify(manifest,null,2)+'\n');
if(process.argv.includes('--stage')){
  const stage=path.resolve(here,'../../../Temp/VisualRenewalV0/WorkbenchPage');
  const page=path.join(stage,'Production/Tools/VisualRenewal/Workbench');
  fs.mkdirSync(page,{recursive:true});
  fs.cpSync(path.resolve(here,'../../../../.agents/skills/pixelcore/assets/engine'),path.join(stage,'.agents/skills/pixelcore/assets/engine'),{recursive:true});
  for(const file of ['index.html','study.mjs','DECISIONS.md'])fs.copyFileSync(path.join(here,file),path.join(page,file));
  for(const folder of ['Interface','ToolsArt']){
    const dest=path.join(stage,'Production/Unity/Assets/Surlhwa/VisualRenewalV0',folder);
    fs.mkdirSync(dest,{recursive:true});
    for(const f of fs.readdirSync(path.join(out,folder)).filter(f=>f.endsWith('.png')))fs.copyFileSync(path.join(out,folder,f),path.join(dest,f));
  }
  console.log(stage);
}
