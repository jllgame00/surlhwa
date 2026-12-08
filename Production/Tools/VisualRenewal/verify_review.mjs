// Exercise the review as a local file, including every state and resolution switch.
import assert from 'node:assert/strict';
import {access, writeFile} from 'node:fs/promises';
import {fileURLToPath} from 'node:url';
import {launch} from '../../../.agents/skills/pixelcore/scripts/harness.mjs';

const review = new URL('../../Validation/review-pixelcore-v0.html', import.meta.url);
const browser = await launch({width: 1280, height: 800, autoServe: false, gpu: 'swiftshader', rafCheck: 'silent'});
try {
    await browser.goto(review.href);
    const result = await browser.eval(`(async () => {
        const sizes = [];
        for (const view of document.querySelectorAll('[data-viewer]')) {
            const [variant, size] = view.querySelectorAll('select');
            const image = view.querySelector('img');
            for (let i = 0; i < variant.length; i++) {
                variant.selectedIndex = i;
                variant.dispatchEvent(new Event('change'));
                for (let j = 0; j < (size.disabled ? 1 : size.length); j++) {
                    size.selectedIndex = j;
                    size.dispatchEvent(new Event('change'));
                    await image.decode();
                    if (!size.disabled && (image.naturalWidth !== [1280,1920][j] || image.naturalHeight !== [720,1080][j]))
                        throw Error('Wrong dimensions: '+image.src);
                    sizes.push([view.dataset.viewer, variant.options[i].text, image.naturalWidth, image.naturalHeight]);
                }
            }
            const zoom = view.querySelector('button');
            zoom.click();
            if (!view.querySelector('.frame.full') || zoom.getAttribute('aria-pressed') !== 'true') throw Error('Zoom failed');
            zoom.click();
        }
        const links = [...document.querySelectorAll('a[href]')].map(a => a.href);
        for(const img of document.querySelectorAll('figure img')) {
            img.loading = 'eager';
            await img.decode();
        }
        return {sizes, links};
    })()`);
    assert.equal(new Set(result.sizes.map(row => row[0])).size, 4);
    for (const link of result.links) {
        const url = new URL(link);
        assert.equal(url.protocol, 'file:');
        await access(fileURLToPath(url));
    }
    assert.deepEqual(browser.errors, []);
    const output = {fileProtocol: true, links: result.links.length, consoleExceptions: browser.errors, views: result.sizes};
    await writeFile(new URL('PixelCoreV0/review-checks.json', review), JSON.stringify(output, null, 2) + '\n');
    console.log(`Verified ${result.sizes.length} image views and ${result.links.length} local links.`);
} finally {
    await browser.close();
}
