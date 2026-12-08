// Authoring inspection only. Native Korean text, hit testing and ingredient truth belong to Unity.
import {createApp,setFrame,PixelBuf,createUiTheme,uiText} from '../../../../.agents/skills/pixelcore/assets/engine/pixelcore.js';
const W=640,H=360;
setFrame(W,H);
const colors=createUiTheme({text:0xe6d6b7,shadow:null});
const root='../../../Unity/Assets/Surlhwa/VisualRenewalV0/';
const pixels=new PixelBuf(W,H);
pixels.brush({z:.5,mat:{unlit:true}});
pixels.rect(0,0,W,H,0x292d30);
const rows=[];
async function place(folder,key,x,y){
    const image=new Image();image.src=root+folder+'/'+key+'.png';await image.decode();
    const sample=document.createElement('canvas');sample.width=image.width;sample.height=image.height;
    const ctx=sample.getContext('2d');ctx.drawImage(image,0,0);
    const data=ctx.getImageData(0,0,image.width,image.height).data;
    for(let j=0;j<image.height;j++)for(let i=0;i<image.width;i++){
        let at=(j*image.width+i)*4;if(!data[at+3])continue;
        let bg=pixels.colorAt(x+i,y+j),a=data[at+3]/255;
        const mix=(v,b)=>Math.round(v*a+b*(1-a));
        pixels.put(x+i,y+j,(mix(data[at],(bg>>16)&255)<<16)|(mix(data[at+1],(bg>>8)&255)<<8)|mix(data[at+2],bg&255));
    }
    rows.push({name:key,x,y,w:image.width,h:image.height});
}
for(const [key,x,y] of [['ledger',16,29],['recipe-leaf',300,33],['rocks-study',501,52],['cloth-strip',361,279]])
    await place('Interface',key,x,y);
for(const [i,key] of ['idle','focus','pressed','selected','disabled'].entries())
    await place('Interface','control-'+key,16+i*65,326);
for(const [key,x,y] of [['rye_whiskey',20,230],['jigger',74,245],['mixing',121,198],['rocks',204,245],
    ['cocktail',277,222],['shaker',369,179],['spoon',448,174],['ice',574,232]])
    await place('ToolsArt',key,x,y);
const app=await createApp({canvas:document.querySelector('canvas'),width:W,height:H,seed:741,initial:'proof',
    scenes:{proof:a=>({
        camera:{x:0,y:0},enter(){a.setLayers([pixels.toLayer('source',.5)]);},
        drawUi(ui){uiText(ui,'SURLHWA  /  READING SURFACES',16,10,colors);uiText(ui,'TOOL SHELLS',16,180,colors);},
        boxes:()=>rows,inspect:()=>({warnings:[],materials:8,controls:5})
    })}});
app.start();
