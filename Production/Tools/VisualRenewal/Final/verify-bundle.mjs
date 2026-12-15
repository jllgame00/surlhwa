// Run the offline owner viewer through the same Chromium harness as the V0 review.
import assert from 'node:assert/strict';
import {access, mkdir, readdir, readFile} from 'node:fs/promises';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {launch} from '../../../../.agents/skills/pixelcore/scripts/harness.mjs';

const review=new URL('../../../Validation/review-visual-renewal.html',import.meta.url);
const folder=fileURLToPath(new URL('VisualRenewal/',review));
const walk=JSON.parse(await readFile(join(folder,'walk.json'),'utf8'));
const ledger=await readFile(join(folder,'REVIEW.md'),'utf8');
const timings=JSON.parse(await readFile(join(folder,'performance.json'),'utf8')).runs;
for(const height of [720,1080]) {
    const earlier=JSON.parse(await readFile(join(folder,'reference-'+height+'.json'),'utf8'));
    timings.push(earlier.earlierPlayer);
}
const captures=process.argv[2];
if(captures) await mkdir(captures,{recursive:true});
const browser=await launch({width:1280,height:800,autoServe:false,gpu:'swiftshader',rafCheck:'silent'});
try {
    await browser.goto(review.href);
    const inspect=()=>browser.eval(`(async()=>{
        const targets=new Set();
        const ids=chapters.flatMap(c=>c.entries.map(x=>x.id));
        if(ids.length!==new Set(ids).size||ids.some(id=>document.getElementById(id)))throw Error('Ambiguous fragment');
        const check=(ok,what)=>{if(!ok)throw Error(what+' at '+location.hash);};
        const inspect=()=>{
            check(document.documentElement.scrollWidth<=innerWidth,'Horizontal overflow');
            check(error.hidden,'Media failed');
            for(const a of document.querySelectorAll('a[href]')) {
                const u=new URL(a.href);
                if(u.hash) check(ids.includes(u.hash.slice(1)),'Dead chapter '+a.href);
                else targets.add(a.href);
            }
        };
        const load=async el=>{
            targets.add(el.src);
            if(el.readyState>=1)return;
            await new Promise((pass,fail)=>{
                el.addEventListener('loadedmetadata',pass,{once:true});
                el.addEventListener('error',()=>fail(Error('Cannot decode '+el.src)),{once:true});
                el.load();
            });
        };
        async function open(id) {
            if(location.hash==='#'+id)return;
            await new Promise(done=>{
                window.addEventListener('hashchange',done,{once:true});
                location.hash=id;
            });
        }
        {
            for(const id of ids) {
                await open(id);
                check(view.id===id,'Wrong view');
                if(!book.hidden){
                    const stars=book.querySelector('details');
                    stars.open=true;
                    for(const el of book.querySelectorAll('.local b, li span:lang(ko), .local code, li code'))
                        check(el.getClientRects().length===1&&el.scrollWidth<=el.clientWidth,'Broken command or button name');
                    for(const el of stars.querySelectorAll('img')){
                        await el.decode();
                        check(el.src===el.parentElement.href&&el.naturalWidth===1280&&el.naturalHeight===720,'Wrong memory view');
                    }
                    inspect(); stars.open=false; continue;
                }
                check(mobile.value===id&&items.querySelector('[aria-current]').hash==='#'+id,'Wrong index');
                if(!study.hidden) {
                    const report=${JSON.stringify(walk)};
                    for(const button of size.children) {
                        button.click();
                        await atlas.decode(); targets.add(atlas.src);
                        const {before,after}=report[height];
                        check(atlas.naturalWidth===height/360*56*8&&atlas.naturalHeight===height/360*72*16,'Atlas dimensions');
                        check(after.worst_changed_percent===0&&meta.textContent.includes(before.worst_changed_percent.toFixed(2)+'%'),'Walk readout');
                        zoom.click();
                        for(const plate of study.querySelectorAll('canvas'))
                            check(plate.width===height/360*56&&plate.clientWidth===plate.width&&plate.height===height/360*72,'Native crop');
                        zoom.click();
                        for(const [i,peak] of peakButtons.entries()){
                            peak.click(); check(+step.value===before.worst_pair[i]&&peak.getAttribute('aria-pressed')==='true','Wrong peak');
                        }
                        step.value=62; step.dispatchEvent(new Event('input'));
                        check(byId('counter').textContent==='62 / 62','Last sample');
                        slow.click(); check(step.value==='1'&&timer,'Replay start');
                        slow.click(); check(!timer&&paused,'Pause');
                        slow.click(); check(timer&&step.value==='1','Resume');
                        peakButtons[0].click(); check(!timer&&!paused,'Stop when scrubbing');
                        inspect();
                    }
                } else if(!movie.hidden){
                    await load(movie);
                    check(movie.videoWidth*9===movie.videoHeight*16&&movie.duration>view.marks.at(-1)[0],'Clip bounds');
                    check(movie.videoHeight===(view.asset.includes('1080')?1080:720),'Wrong height');
                    check(movie.muted===false&&movie.paused,'Unexpected playback');
                    check(original.href===movie.src&&jump.children.length===view.marks.length,'Bad film link');
                    movie.muted=true;
                    await new Promise((pass,fail)=>{
                        movie.addEventListener('playing',pass,{once:true});
                        movie.addEventListener('error',()=>fail(Error(movie.src)),{once:true});
                        jump.lastElementChild.click();
                    });
                    check(movie.currentTime>=view.marks.at(-1)[0]-.05,'Film seek');
                    movie.pause();
                    movie.muted=false;
                } else if(!sound.hidden) {
                    for(const el of sound.querySelectorAll('audio')){await load(el);check(el.duration===4,'Audition length');}
                } else {
                    for(const s of size.hidden?[null]:size.children){
                        s?.click();
                        for(let i=0;i<(reading.hidden?1:2);i++){
                            if(i)reading.click();
                            await now.decode(); targets.add(now.src);
                            if(!pictures.classList.contains('sheet'))check(now.naturalHeight===height&&now.naturalWidth*9===height*16,'Wrong raster');
                            check(original.href===now.src,'Wrong full image');
                            if(!ab.hidden) {
                                await old.decode(); targets.add(old.src);
                                check(old.naturalWidth===now.naturalWidth&&old.naturalHeight===now.naturalHeight,'Bad registration');
                                ab.children[0].click();
                                check(!old.hidden&&original.href===old.src,'Before');
                                ab.children[1].click(); split.value=23; split.dispatchEvent(new Event('input'));
                                check(!divide.hidden&&Math.abs(divide.offsetLeft-pictures.clientWidth*.23)<1,'Divider');
                                ab.children[2].click(); check(old.hidden&&compare.hidden,'Renewed');
                            }
                            zoom.click(); check(now.clientWidth===now.naturalWidth,'Wrong 1:1 width'); zoom.click();
                            inspect();
                        }
                        if(!reading.hidden)reading.click();
                    }
                }
                inspect();
            }
        }
        await open('prince'); size.children[0].click(); await now.decode(); await old.decode();
        return [...targets];
    })()`,{timeout:90000});
    await browser.setViewport(390,844);
    const narrow=await inspect();
    if(captures)await browser.shot(join(captures,'mobile.png'));
    await browser.setViewport(1280,800);
    const links=await inspect();
    assert.deepEqual(new Set(narrow),new Set(links));
    const navigation=await browser.eval('chapters.flatMap(c=>c.entries.map(x=>x.id))');
    for(const [,target] of ledger.matchAll(/\]\(([^)]+)\)/g)) {
        const url=new URL(target,new URL('VisualRenewal/REVIEW.md',review));
        if(url.hash) {
            assert.equal(fileURLToPath(url),fileURLToPath(review));
            assert.ok(navigation.includes(url.hash.slice(1)),target);
        } else if(!links.includes(url.href))links.push(url.href);
    }
    const table=await browser.eval(`[...document.querySelectorAll('#timing tbody tr')].map(r=>
        [r.dataset.run,...[...r.cells].slice(1).map(c=>c.textContent.replaceAll(',',''))])`);
    assert.equal(table.length,timings.length);
    for(const item of timings) {
        const m=item.unityFocused;
        assert.deepEqual(table.find(t=>t[0]===item.run),[item.run,String(m.count),
            ...[m.p50,m.p95,m.p99,m.worst].map(ms=>ms.toFixed(2)),String(item.hitchesAbove50ms.length),
            (item.peakWorkingSetBytes/1048576).toFixed(2)]);
    }
    const files=await readdir(folder,{recursive:true});
    const media=files.filter(x=>/\.(png|webp|mp4|wav)$/.test(x));
    const used=links.map(x=>fileURLToPath(x));
    assert.deepEqual(media.filter(file=>!used.includes(join(folder,file))),[]);
    const screenshot=async file=>{if(captures)await browser.shot(join(captures,file+'.png'));};
    await screenshot('room');
    const [x,y,w]=await browser.eval(`(()=>{
        ab.children[1].click();
        const r=pictures.getBoundingClientRect();
        return [r.left,r.top+60,r.width];
    })()`);
    await browser.mouse('down',x+w/2,y);
    // The harness's regular move reports no buttons held, which cancels a drag.
    await browser.send('Input.dispatchMouseEvent',{type:'mouseMoved',x:x+w*.32,y,button:'left',buttons:1});
    await browser.mouse('up',x+w*.32,y);
    assert.equal(await browser.eval('split.value'),'32');
    await screenshot('split');
    const show=async id=>browser.eval(`(async()=>{
        await new Promise(done=>{window.addEventListener('hashchange',done,{once:true});location.hash=${JSON.stringify(id)};});
        if(!study.hidden)await atlas.decode();
        else if(!book.hidden)return;
        else {await now.decode(); if(!ab.hidden)await old.decode();}
    })()`);
    await show('footing');
    await screenshot('walk720');
    await browser.eval('(async()=>{size.children[1].click(); await atlas.decode();})()');
    await screenshot('step');
    await browser.eval('peakButtons[1].click()');
    await screenshot('next');
    assert.equal(await browser.eval(`(async()=>{
        slow.click();
        while(timer)await new Promise(requestAnimationFrame);
        return step.value;
    })()`,{timeout:10000}),'62');
    await show('choice');
    await browser.eval('ab.children[1].click()');
    await screenshot('choice');
    await show('build-ready');
    await screenshot('build');
    await show('third');
    await screenshot('shelf');
    await show('partial');
    await browser.eval('(async()=>{reading.click(); await now.decode(); await old.decode();ab.children[1].click();})()');
    await screenshot('clue');
    await show('review');
    await screenshot('play');
    await browser.eval('book.querySelector("details").open=true;book.querySelector("details").scrollIntoView()');
    await screenshot('history');
    await browser.eval('byId("timing").scrollIntoView()');
    await screenshot('timing');
    await browser.setViewport(390,844);
    await browser.eval('window.scrollTo(0,0)');
    await screenshot('play-narrow');
    await browser.setViewport(320,640);
    assert.equal(await browser.eval('document.documentElement.scrollWidth'),320);
    await screenshot('play-small');
    assert.deepEqual(browser.errors,[]);
    for(const href of links) {
        const url=new URL(href);
        assert.equal(url.protocol,'file:');
        assert.ok(fileURLToPath(url).startsWith(folder)||fileURLToPath(url)===fileURLToPath(review));
        await access(fileURLToPath(url));
    }
    console.log('Verified',media.length,'media files and',links.length,'local targets.');
} finally {
    await browser.close();
}
