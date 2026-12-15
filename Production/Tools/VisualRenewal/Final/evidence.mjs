import {execFileSync} from 'node:child_process';
import {loadImage} from '../../../../.agents/skills/pixelcore/scripts/lib/image.mjs';
import assert from 'node:assert/strict';

// Retain every rendered pixel, including type and thin traces.
export function lossless(source,target) {
    const src=loadImage(source);
    assert.ok(target.endsWith('.webp') && source.endsWith('.png'));
    const run=args=>execFileSync('ffmpeg',['-nostdin','-v','error',...args],{maxBuffer:src.width*src.height*5,windowsHide:true});
    run(['-y','-i',source,'-frames:v','1','-c:v','libwebp','-lossless','1','-compression_level','6',target]);
    const decoded=run(['-i',target,'-frames:v','1','-pix_fmt','rgba','-f','rawvideo','pipe:1']);
    assert.ok(decoded.equals(Buffer.from(src.data)),source);
}
