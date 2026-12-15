import {readFileSync} from 'node:fs';
import {decodePNG} from '../../../../.agents/skills/pixelcore/scripts/lib/png.mjs';
import {clamp,hex,mix,paint,root,surface} from './paint.mjs';
const master=name=>decodePNG(readFileSync(root+'/Act1Assets/ProductionArt/'+name+'.png'));
const pine=master('SnowPine'), pair=master('DistantPines');
const needles=hex('111927 172131 1d2b3e 25354a 344659 465a70 637990 8198ad a1b7c3 becdd0');
function tree(b,s,cx,base,w,h,haze,flip) {
    for(let x=0;x<w;x++) for(let y=0;y<h;y++) {
        const u=Math.floor((x+.5)*s.width/w),v=Math.floor((y+.5)*s.height/h);
        const n=(v*s.width+(flip?s.width-1-u:u))*4;
        if(s.data[n+3]<105) continue;
        const tone=clamp((s.data[n]*.36+s.data[n+1]*.55+s.data[n+2]*.09)/26-.4,0,9);
        const a=mix(needles[Math.floor(tone)],needles[Math.ceil(tone)],Math.round(tone%1*2)/2);
        b.put(cx-(w>>1)+x,base-h+y,mix(a,0x526d89,haze));
    }
}
// The near trunk keeps the old pivot, height and width. The new mesh is wider on
// the exposed side only. The soft silhouettes are behind the foreground needles.
for(const west of [true,false]) {
    const b=surface(268,210);
    if(west) {
        tree(b,pair,74,182,143,147,.65,true);
        tree(b,pine,121,199,102,184,.4,true);
        tree(b,pine,208,210,108,196,.05,false);
        tree(b,pine,52,197,62,97,.32,false);
    } else {
        tree(b,pair,188,180,142,150,.63,false);
        tree(b,pine,137,194,113,192,.35,true);
        tree(b,pine,60,210,96,176,.06,false);
        tree(b,pine,210,189,66,103,.44,true);
    }
    paint('Room',(west?'West':'East')+'GroveAlpha',b,true);
}
const far=surface(104,122);
tree(far,pair,52,122,104,122,.41,false); paint('Room','FarFirsAlpha',far,true);

const lantern=master('Lantern'), b=surface(48,100);
const bronze=hex('221921 33221f 533726 754123 8e5125 b96e32 d7964a eeb461 ffdb8c ffefbc');
// The frame reaches a planted foot at the near corners. Keep the wall lamps bare.
b.rect(13,49,10,49,bronze[0]); b.rect(15,70,4,24,bronze[3]);
b.rect(4,92,29,7,bronze[0]); b.rect(7,90,23,5,bronze[1]);
b.hline(7,17,92,bronze[4]); b.hline(6,16,98,0x8e99a0);
for(let y=0;y<87;y++) for(let x=0;x<48;x++) {
    const i=(Math.floor(y*lantern.height/87)*lantern.width+x)*4;
    if(lantern.data[i+3]<110) continue;
    const t=Math.min(9,Math.round((lantern.data[i]*.4+lantern.data[i+1]*.6)/25));
    b.put(x,y,bronze[t]);
}
b.hline(5,15,21,0x92a8b8); b.hline(7,18,20,0xb1c2cc); b.hline(17,24,19,0x8fa5b7);
paint('Room','SnowLanternAlpha',b,true);
const rock=master('SnowRocks'), east=surface(rock.width,rock.height);
for(let y=14;y<rock.height;y++) for(let x=0;x<rock.width;x++) {
    const i=((y-14)*rock.width+rock.width-x-1)*4;
    if(rock.data[i+3]<108 || x<y*.27) continue;
    const k=clamp(Math.floor(rock.data[i+1]/25),0,9);
    east.put(x,y,mix(needles[k],0x5e7891,.24));
}
paint('Room','BuriedStoneAlpha',east,true);
