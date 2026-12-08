import assert from 'node:assert/strict';
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { createImage } from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import { encodePNG } from '../../../../.agents/skills/pixelcore/scripts/lib/png.mjs';
import { buildFigure, members, poses, cell } from './figures.mjs';

const atlas = createImage(poses.length*cell.width, members.length*cell.height, [0,0,0,0]);
for (let row=0;row<members.length;row++) {
  const fingerprints=new Set();
  for (let col=0;col<poses.length;col++) {
    const figure=buildFigure(row,col), ox=col*cell.width, oy=row*cell.height;
    const rectangles=[];
    figure.draw({ rect(x,y,w,h,color) {
      assert(x>=ox && y>=oy && x+w<=ox+cell.width && y+h<=oy+cell.height,'Figure crosses its cell');
      rectangles.push([x-ox,y-oy,w,h,color]);
      for (let cy=y;cy<y+h;cy++) for(let cx=x;cx<x+w;cx++) {
        const i=(cy*atlas.width+cx)*4;
        atlas.data.set([color>>16,(color>>8)&255,color&255,255],i);
      }
    }},ox+43,oy+90);
    fingerprints.add(JSON.stringify(rectangles));
  }
  assert.equal(fingerprints.size,poses.length,members[row]+' has duplicate frames');
}
const output=new URL('../../../Unity/Assets/Surlhwa/VisualRenewalV0/Cast/CastStudy.png',import.meta.url);
writeFileSync(output,encodePNG(atlas));
console.log(fileURLToPath(output));
