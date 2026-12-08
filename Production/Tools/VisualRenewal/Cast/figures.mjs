import { createFigure } from '../../../../.agents/skills/pixelcore/assets/engine/anim/figure.js';

export const members = ['Bartender', 'Little Prince', 'Winter visitor'];
export const poses = ['Stand', 'Quarter', 'Side', 'Seated', 'Breath', 'Settle', 'Contact A', 'Passing', 'Contact B'];
export const cell = { width: 96, height: 100 };

const leather = [0x211b20,0x403032,0x654742,0x906455,0xa97d5d];
const wool = [0x1e2029,0x292a34,0x343640,0x41424b,0x50515a];
const linen = [0x6d5d58,0xa18a76,0xc9b298,0xead9bd,0xf3e5d2];
const skin = [0x925d50,0xbb8470,0xd7a98c,0xedd0aa,0xf2d7b6];
const green = [0x283641,0x344b4b,0x466256,0x63816b,0x84957a];
const brass = [0x70513b,0x936b46,0xbb8a4f,0xdfb976,0xf0d094];
const blond = [0x8a5337,0xb57945,0xdea05d,0xf0bb72,0xf9d796];
const bark = [0x241c22,0x35272c,0x4d3939,0x644a44,0x7b5950];
const apron = [0x211f27,0x322c32,0x44383a,0x58453f,0x70574b];
const lining = [0x563a39,0x765045,0x98664f,0xb57e57,0xcf9f72];

export function buildFigure(member, pose) {
  const prince = member === 1, visitor = member === 2;
  const seated = pose >= 3 && pose <= 5, walking = pose >= 6;
  const side = pose === 2, front = pose === 0, back = seated && visitor;
  const passing = pose === 7;
  const lift = pose === 4 || passing ? -1 : 0;
  const stride = pose === 6 ? 7 : pose === 8 ? -7 : 0;
  const suit = prince ? green : visitor ? wool : apron;
  const hair = prince ? blond : visitor ? wool : bark;
  const face = visitor ? [0x181820,0x1c1b24,0x22222b] : skin;
  const cloth = visitor ? [0x2c2b35,0x373741,0x45464f,0x51515b] : linen;
  const parts = {
    pantsFar:{ramp:prince ? linen : apron,dim:1}, pants:{ramp:prince ? linen : visitor ? wool : apron},
    bootFar:{ramp:visitor ? wool : leather,dim:1}, boot:{ramp:visitor ? wool : leather},
    cuff:{ramp:prince ? brass : visitor ? wool : leather}, coat:{ramp:suit},
    flap:{ramp:suit,seam:false}, lapel:{ramp:suit,base:3,seam:false},
    lining:{ramp:prince ? lining : suit}, shirt:{ramp:cloth}, sleeveFar:{ramp:member === 0 ? linen : suit,dim:1},
    sleeve:{ramp:member === 0 ? linen : suit}, scarf:{ramp:cloth}, scarfFold:{ramp:cloth,base:1,seam:false},
    skin:{ramp:face,base:visitor ? 1 : 3}, hand:{ramp:face}, hair:{ramp:hair}, locks:{ramp:hair,seam:false},
    crown:{ramp:hair,base:3,flat:true,seam:false}, brow:{ramp:hair,base:1,flat:true,seam:false},
    eye:{ramp:[0x342931],flat:true,seam:false}, eyeLight:{ramp:[0xd5c5a7],flat:true,seam:false},
    detail:{ramp:prince ? brass : visitor ? wool : leather,base:2,seam:false},
    glint:{ramp:prince ? brass : linen,base:3,flat:true,seam:false},
    mouth:{ramp:[0xab7767],flat:true,seam:false}
  };
  const fig = createFigure({size:[96,104],root:[44,94],parts,outline:visitor ? 0x1c1b23 : 0x352a2c,
    light:[-0.6,-0.8],selout:true,maxRects:2600});
  fig.begin({});
  // Coordinates are measured from the crown down, around the same contact line for every pose.
  let dx = 0, dy = 0, width = 1, tilt = 0;
  const projectX=(x,y)=>x*width+dx+(30-y)*tilt;
  function poly(mat, ...xy) {
    const xs=[], vs=[];
    for (let i=0;i<xy.length;i+=2) { xs.push(projectX(xy[i],xy[i+1])); vs.push(84-xy[i+1]-dy); }
    fig.poly(xs,vs,xs.length,fig.part[mat]);
  }
  function cap(mat,x1,y1,x2,y2,ra,rb=ra) {
    fig.capsule(projectX(x1,y1),84-y1-dy,projectX(x2,y2),84-y2-dy,ra,rb,fig.part[mat]);
  }
  function oval(mat,x,y,rx,ry) { fig.ellipse(projectX(x,y),84-y-dy,rx*width,ry,fig.part[mat]); }
  function leg(near) {
    const sign = near ? -1 : 1;
    const hip = sign*(front ? 5 : 3), foot = seated ? (near ? 13 : 23) : hip + (walking ? sign*stride : sign*(side ? 0 : 1));
    const floor = seated ? (near ? 84 : 79) : 84-(near ? 0 : 2)-(passing && !near ? 4 : 0);
    const knee = seated ? (near ? 14 : 22) : hip+(walking ? sign*stride/2 : 0);
    const kneeY = seated ? (near ? 61 : 57) : 69;
    const trouser = near ? 'pants':'pantsFar', shoe = near ? 'boot':'bootFar';
    cap(trouser,hip,53,knee,kneeY,5.4,4.7);
    cap(trouser,knee,kneeY,foot-1,floor-11,4.7,3.4);
    poly(shoe,foot-5,floor-13,foot+2,floor-14,foot+2,floor-9,foot+4,floor-5,foot+7,floor-3,
      foot+8,floor-1,foot+5,floor,foot-3,floor-1,foot-4,floor-4);
    if (prince) poly('cuff',foot-5,floor-14,foot+3,floor-15,foot+2,floor-12,foot-4,floor-11);
  }
  leg(false); leg(true);
  dy = (seated ? 8 : 0) + lift;
  const breadth=front ? 1 : side ? 0.73 : 0.87;
  const b=prince ? 13 : visitor ? 14 : 11, shoulder=b*breadth;
  const swish = walking ? -Math.sign(stride)*2 : 0;
  if (prince) {
    const trail=front ? 1 : -1;
    poly('scarf',-trail*4,29,trail*9,32,trail*13,40,trail*21,46,trail*28+swish,47,trail*26+swish,52,
      trail*29+swish,55,trail*25+swish,54,trail*25+swish,58,trail*21,56,trail*17,54,trail*10,46,trail*3,38);
    poly('scarfFold',trail*10,36,trail*15,44,trail*25+swish,52,trail*20+swish,51,trail*12,45,trail*5,36);
    if(seated) poly('scarf',-6,32,-10,40,-16,48,-23,52,-25,57,-22,56,-20,59,-18,55,-14,54,-7,44);
  }
  const farX=shoulder+2;
  cap('sleeveFar',farX-2,34,farX+1,43,4.8,3.8);
  cap('sleeveFar',farX+1,43,farX+(seated ? 6 : 2)-swish, seated ? 48 : 50,3.8,3.3);
  if(!back) oval('hand',farX+(seated ? 7 : 2)-swish,seated ? 48 : 53,3.0,3.3);
  if (visitor && !seated)
    poly('coat',-shoulder,32,2,30,shoulder,32,shoulder-1,45,shoulder+6,67,6,70,
      1,67,-6,71,-shoulder-4,68,-shoulder+1,49);
  else
    poly('coat',-shoulder,33,-3,29,4,30,shoulder,33,shoulder-1,43,shoulder+1,52,
      3,57,-7,55,-shoulder-2,52,-shoulder,42);
  if (prince) {
    const hem = seated ? 56 : 68;
    poly('lining',-4,46,-9,hem-3,-18,hem-1,-15,57,-12,45);
    poly('flap',-10,43,3,45,4,53,-4,hem-6,-15,hem,-15,hem-4);
    poly('detail',-9,53,-8,54,-12,hem-2,-16,hem,-15,hem-3);
    poly('shirt',2,32,8,32,9,44,7,51,0,52,1,43);
    poly('lapel',-8,32,-2,30,4,34,3,41,-3,39,-2,36);
    poly('detail',-7,35,-2,36,1,37,0,39,-5,38);
    poly('detail',-8,46,8,45,8,48,-7,49);
    if(!side) { oval('glint',2,41,1.35,1.3); oval('detail',2,44,1.35,1.1); }
    if(seated) {
      poly('lining',0,47,5,47,13,50,14,53,11,55,4,53,-1,52);
      poly('pants',7,52,10,51,14,51,16,53,16,57,13,59,8,58,6,56);
    }
  } else if (!visitor) {
    poly('shirt',-5,31,3,30,8,32,5,41,1,44,-2,39);
    poly('lapel',-9,33,-5,30,-1,35,2,44,-5,40,-5,37);
    poly('coat',5,33,8,32,10,34,5,42,2,43);
    poly('detail',-4,32,1,33,4,32,4,35,1,35,-1,37,-4,35);
    const hem=seated ? 58 : 66;
    poly('flap',-10,47,9,46,11,hem-2,3,hem,-4,hem-1,-10,hem-2);
    poly('detail',-10,46,9,45,10,47,-10,49);
    poly('lapel',-7,52,2,51,2,54,-4,55,-7,54);
    if(!side) { oval('detail',2,41,1,1.3); oval('detail',2,45,1,1.3); }
  } else {
    const hem=seated ? 56 : 68;
    poly('flap',-8,33,-3,32,2,39,0,50,2,hem-2,-9,hem,-13,hem-2,-9,50);
    if (!back) poly('lapel',1,33,8,32,7,40,3,44,4,37);
    else poly('lapel',-9,34,3,32,9,35,5,37,-4,38);
  }
  const elbow=-shoulder-(seated ? 2 : 3), handX=seated ? (prince ? -9 : -2) : elbow+1+swish;
  const handY=seated ? 49 : 53;
  cap('sleeve',-shoulder+1,35,elbow,43,4.6,3.8);
  cap('sleeve',elbow,43,handX,handY-2,3.8,3.2);
  if (!visitor) {
    if (member===0) poly('shirt',handX-4,handY-6,handX+3,handY-7,handX+4,handY-4,handX-3,handY-2);
    if (prince) cap('cuff',handX-.6,handY-3,handX+.2,handY-.9,3.5,3.5);
    cap('hand',handX,handY,handX+(seated ? 2 : 0),handY+3,2.9,2.4);
  } else cap('sleeve',handX,handY,handX+1,handY+2,3.3,2.6);
  dx=side ? 2 : seated ? 2 : 0;
  if(!visitor) cap('skin',1,27,2,32,4,3.9);
  if(prince || visitor) {
    poly('scarf',-12,26,-7,27,-1,30,7,29,11,26,12,31,8,34,0,36,-7,34,-12,31);
    poly('scarfFold',-8,31,0,33,8,31,5,34,-1,35,-7,33);
    if(visitor && !back) poly('scarfFold',2,33,7,33,6,40,7,47,3,49,2,46,0,48,1,40);
    if(visitor && back) {
      const end = pose===5 ? -2 : 0;
      poly('scarfFold',-2,33,3,33,1,42,-1+end,47,-3+end,45,-5+end,47,-4,40);
    }
  }
  dy += seated ? -.4 : 0;
  width=side ? .87 : 1;
  tilt=seated && !back ? .12 : front ? -.035 : side ? .065 : 0;
  const faceX=front ? 0 : side ? 5 : prince && seated ? 6 : 3;
  const headWidth=side ? 13.7 : 15.0;
  oval('hair',-1,16,headWidth+1,13.4);
  if(!back) {
    poly('skin',faceX-12,14,faceX-5,10,faceX+7,11,faceX+11,16,faceX+10,19,
      faceX+(side?14:12),22,faceX+10,23,faceX+8,27,faceX+4,30,faceX,31,
      faceX-5,29,faceX-9,26,faceX-11,21);
    if(!visitor) oval('skin',faceX-10,22,2.3,2.9);
  }
  // Three irregular lock groups and their directional crown planes give each cut its own silhouette.
  if(prince) {
    poly('hair',-16,19,-19,18,-15,13,-18,14,-15,9,-11,6,-11,3,-6,4,-2,2,-3,-1,
      2,2,8,1,11,4,15,5,14,8,18,9,16,12,19,13,15,17,12,18,9,22,6,19,8,15,
      3,18,-2,23,-3,19,-8,25,-11,24,-15,27,-15,23,-19,23);
    poly('crown',-16,14,-12,8,-7,6,-5,4,-1,4,-5,7,-10,10,-11,13);
    poly('locks',-5,14,-2,8,4,4,9,4,4,8,1,12,-5,17);
    poly('crown',3,13,7,7,11,7,14,10,10,9,7,12,4,16);
    poly('locks',-15,18,-10,13,-7,12,-10,18,-14,22,-17,22);
    if(seated) {
      poly('locks',-15,17,-10,13,-11,17,-8,16,-10,21,-8,20,-10,24,-13,26,-13,23,-17,24,-15,21,-18,21);
      poly('crown',-15,15,-13,12,-9,10,-10,13,-14,17);
      poly('locks',1,17,4,15,7,14,5,17,3,20,1,21);
      poly('skin',faceX+7,18,faceX+10,18,faceX+11,20,faceX+13,22,faceX+10,23,faceX+8,22);
    }
    if(side) poly('locks',2,12,9,8,15,10,15,13,10,14,5,20,4,17,0,21);
  } else if (!visitor) {
    poly('hair',-15,22,-19,20,-16,17,-18,16,-16,12,-18,12,-15,8,-10,6,-8,3,
      -5,3,0,1,5,2,7,-1,8,3,13,5,16,8,16,11,19,12,15,16,14,20,11,23,
      10,18,7,16,6,12,3,16,0,17,-2,20,-3,15,-7,18,-9,22,-11,25,-13,22,-15,26);
    poly('crown',-15,13,-12,8,-7,6,0,4,-4,8,-8,9,-11,13);
    poly('locks',-8,16,-3,10,3,6,6,5,4,8,-1,12,-5,17);
    poly('locks',5,10,8,6,12,8,16,12,14,15,11,12);
  } else {
    poly('hair',-15,20,-18,20,-16,16,-19,15,-15,12,-17,11,-13,8,-12,5,-8,6,
      -5,3,0,3,2,1,6,4,10,4,11,6,15,9,14,11,17,12,14,17,13,20,10,22,
      9,19,6,18,4,14,1,18,-3,21,-6,23,-7,20,-10,25,-13,25,-13,22,-15,25);
    poly('crown',-13,12,-8,7,-3,6,1,4,4,5,-2,8,-6,10,-10,14);
    if(back) {
      oval('hair',0,19,13,10);
      poly('locks',-12,22,-8,17,-6,22,-2,18,4,15,2,21,8,18,11,20,9,25,4,26,0,29,-5,27,-8,28);
    }
  }
  if(side && !visitor) {
    oval('skin',-3,22,2.5,3.0);
    poly('locks',-10,13,-3,11,1,14,-2,18,-5,23,-7,23,-6,19,-10,20);
    poly('skin',faceX+8,18,faceX+11,20,faceX+14,21,faceX+13,23,faceX+9,24);
  }
  if(!visitor) {
    const eyes=side || (prince && seated) ? [faceX+5] : front ? [-6,6] : [faceX-4,faceX+7];
    for(const x of eyes) {
      const y=prince ? 21 : 22;
      cap('brow',x-1,y-3,x+1.4,y-3.6,.62);
      if(pose===5) cap('eye',x-1,y+.6,x+1.1,y+.5,.69);
      else {
        cap('eye',x,y-.4,x+.2,y+1.5,1.2,1.05);
        if(!side) oval('eyeLight',x-.25,y-.65,.52,.50);
      }
    }
    cap('mouth',faceX+(side?8:3),27,faceX+(side?9:5),26.8,.52);
  }
  fig.finish();
  const stats=fig.stats();
  if(stats.dropped || stats.w<24 || stats.h<68) throw new Error(JSON.stringify({member,pose,stats}));
  return fig;
}
