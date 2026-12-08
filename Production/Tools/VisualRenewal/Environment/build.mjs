import {cpSync, mkdirSync, writeFileSync} from 'node:fs';
import {dirname,resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {makeMaps,image} from './surfaces.mjs';
import {encodePNG} from '../../../../.agents/skills/pixelcore/scripts/lib/png.mjs';

const here=dirname(fileURLToPath(import.meta.url)),root=resolve(here,'../../../..');
const out=resolve(root,'Production/Temp/VisualRenewalV0Environment');
const assets=resolve(root,'Production/Unity/Assets/Surlhwa/VisualRenewalV0/Environment');
mkdirSync(assets,{recursive:true}); mkdirSync(out,{recursive:true});
for(const [name,pixels] of Object.entries(makeMaps()))
    writeFileSync(resolve(assets,name+'.png'),encodePNG(image(pixels)));
// Serve a workspace-local staging directory containing only the procedural page and its engine.
const engine='.agents/skills/pixelcore/assets/engine';
cpSync(resolve(root,engine),resolve(out,engine),{recursive:true});
for(const name of ['index.html','surfaces.mjs','room.mjs','lighting.mjs'])
    cpSync(resolve(here,name),resolve(out,name));
console.log(out);
