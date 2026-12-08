import {
    createApp, setFrame, buildPalette, registerPalette, hexToLinear,
    rampFrom, mixRamps, keyLight, mergeEnv, withUrlEnv, bakeOcclusion
} from '../../../../.agents/skills/pixelcore/assets/engine/pixelcore.js';
import {project, renderRoom, paletteRamps} from './room.mjs';
import {oak,snow} from './surfaces.mjs';

setFrame(640,360);
const amber=hexToLinear(0xffbc75);
const lamps=[
    ['west wall',-4.15,1.36,3.02, -7,33,1.05],
    ['east wall',4.15,1.36,3.02, -7,33,1.05],
    ['tallow candle',-3.38,1.00,1.55, -10,18,.68],
    ['approach west',-5.25,-.09,-2.51, -7,15,.32],
    ['approach east',5.25,-.09,-2.51, -7,15,.32]
].map(([name,x,y,z,dy,radius,intensity])=>{
    const [px,py]=project(x,y,z);
    return {name,x:px,y:py+dy,radius,intensity,color:amber,kind:'point',soft:true,gi:.5};
});
const materialColors=buildPalette({ramps:[
    ...paletteRamps,
    rampFrom([0x231e21,0x56331f,0xa16a3b,0xce9b66],27),
    rampFrom([0x33495a,0x66778e,0x8d9caa,0xc1d0ca],21),
    rampFrom([0x41566b,0x536e83,0x6f8798,0x8a9cab,0xabbabb],32),
    rampFrom([0x775750,0x9d7869,0xc49b83,0xe4c2a1,0xf9deb8],18),
    ...mixRamps([oak,snow],[[.41,.26,.16],[.78,.49,.27]],{fill:[.29,.29,.31],steps:9})
]});
registerPalette('Q1 V0',materialColors);
const env=withUrlEnv(mergeEnv({
    palette:'Q1 V0', ambient:{near:[.14,.15,.19],far:[.21,.24,.30],form:.36},
    gi:{sky:[.025,.035,.05],emissiveGain:.6}, lights:{k:2.2,wobble:.05,dither:.01},
    fog:{density:0}, bloom:{halo:0,intensity:.18,threshold:.85,radius:3},
    grade:{dither:.008,saturation:1,shoulder:.84,exposure:.94}, actorLight:[.15,.13,.10],
    frame:{enabled:false}
},keyLight({azimuth:125,elevation:55,face:.72,color:[.86,.93,1],intensity:.86,length:14,caster:8})));
const scene=app=>({
    camera:{x:0,y:0},
    enter(){
        const pixels=renderRoom();
        bakeOcclusion(pixels,{reach:2,contact:.36,gap:5});
        app.renderer.setEnvironment(env);
        app.renderer.preloadPalette('Q1 V0');
        app.setLayers([pixels.toLayer('Q1 cutaway',.46)]);
    },
    render(r){for(const lamp of lamps) r.addLight(lamp);},
    boxes:()=>[
        {name:'bartender',x:312,y:139,w:26,h:51},{name:'prince',x:247,y:197,w:34,h:49},
        {name:'west shelf',x:239,y:52,w:82,h:66},{name:'porcelain pitcher',x:426,y:168,w:27,h:27},
        {name:'west pine',x:126,y:0,w:44,h:86}
    ],
    inspect:()=>({warnings:[],lamps:lamps.length,paletteEntries:materialColors.length})
});
const app=await createApp({canvas:document.querySelector('canvas'),width:640,height:360,
    scenes:{main:scene},initial:'main',seed:891});
if(globalThis.__px) globalThis.__px.lights=()=>lamps;
app.start();
