import {createApp,withUrlEnv} from '../../../../.agents/skills/pixelcore/assets/engine/app/app.js';
import {setFrame} from '../../../../.agents/skills/pixelcore/assets/engine/core/scale.js';
import {bakeScene} from '../../../../.agents/skills/pixelcore/assets/engine/world/bake.js';
import {Z} from '../../../../.agents/skills/pixelcore/assets/engine/gfx/depth.js';
import {makeStyle} from '../../../../.agents/skills/pixelcore/assets/engine/gfx/batch.js';
import {registerPalette} from '../../../../.agents/skills/pixelcore/assets/engine/gfx/palette.js';
import {sheetEnv,actorBoxFrom,actorBoxes} from '../../../../.agents/skills/pixelcore/assets/engine/anim/sheet.js';
import {createUiTheme,uiText} from '../../../../.agents/skills/pixelcore/assets/engine/ui/ui.js';
import { buildFigure, members, poses } from './figures.mjs';

const width=864, height=336;
setFrame(width,height);
const figures=members.map((_,r)=>poses.map((__,c)=>buildFigure(r,c)));
const paper=0x8b807b;
const palette=new Set([paper,0x716764,0x29272b,0xeee4d6]);
for(const row of figures) for(const fig of row)
  fig.draw({rect(x,y,w,h,color){palette.add(color);}},0,0);
registerPalette('cast-study',[...palette]);
const style=makeStyle({z:Z.ACTOR,occ:0,shade:'flat'});
const theme=createUiTheme({text:0xeee4d6,ink:0x29272b});
const scene=app=>({
  camera:{x:0,y:0},
  enter(){
    const layers=bakeScene({seed:1,view:[width,height],size:[width,height],layers:[{name:'matte',z:Z.WALL,parallax:1}],
      stages:[{name:'paper',paint(ctx){
        const p=ctx.layers.matte;
        p.brush({z:Z.WALL,occ:0}); p.rect(0,0,width,height,paper);
        for(let r=0;r<3;r++)p.rect(0,r*112+96,width,16,0x29272b);
      }}]});
    app.renderer.setEnvironment(withUrlEnv({palette:'cast-study',...sheetEnv({key:[-.6,-.8]})}));
    app.renderer.preloadPalette('cast-study'); app.setLayers(layers);
  },
  render(r){
    r.batch.style(style);
    for(let row=0;row<3;row++) for(let col=0;col<9;col++){
      const f=figures[row][col],x=col*96+43,y=row*112+90;
      f.draw(r.batch,x,y);
      actorBoxFrom('figure:'+members[row]+'-'+poses[col],f,x,y,r.time);
    }
  },
  drawUi(ui){
    for(let row=0;row<3;row++) for(let col=0;col<9;col++)
      uiText(ui,poses[col],col*96+8,row*112+99,theme);
  },
  inspect:()=>({warnings:[],views:9,cells:27,figure:84,loop:2.4}),
  boxes:()=>actorBoxes()
});
const app=await createApp({canvas:document.getElementById('view'),width,height,seed:1,scenes:{main:scene},initial:'main'});
app.start();
