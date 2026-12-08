# Q1 bar environment study

The live comparison supports another pass on the dark floor and the spacing of its long grain clusters. The amber pools recover the separation between the shelf and the two figures. The current production counter still has the richer worn finish. The eight panel bays repeat visibly, and the small shelf objects lose some individuality at 720p. This is a material study for owner review.

## Look at the same moment in Unity

| Actual Q1 Play Mode | 1280 × 720 | 1920 × 1080 |
|---|---|---|
| Existing materials | [World](unity-before-1280.png) · [Dialogue](unity-before-dialogue-1280.png) | [World](unity-before-1920.png) · [Dialogue](unity-before-dialogue-1920.png) |
| V0 on the existing meshes | [World](unity-after-1280.png) · [Dialogue](unity-after-dialogue-1280.png) | [World](unity-after-1920.png) · [Dialogue](unity-after-dialogue-1920.png) |
| Native-pixel detail pairs | [Niche, rail and stool](unity-detail-1280.png) | [Niche, rail and stool](unity-detail-1920.png) |

The first trial gave the boards a rose tint and erased the original pooled light. The second pass lowered the floor and rear wall values, reduced seam frequency, preserved the material tint and added a source-local amber field on wood near each fixture. The software test checks a single held composition. It leaves motion shimmer, dialogue timing, scene-wide finished art and minimum-hardware performance for later review. [First trial crop](unity-first-pass-detail.png)

The Unity capture resumes the Prince introduction from an earned checkpoint copy and makes both submissions on the same simulation frame. Ten renderer material slots on eight existing meshes receive six new point-filtered, mip-free PNGs. Local UVs carry the lamp falloff for the existing unlit Unity materials. The exterior, trees, shelves, props, live character art, camera, service anchors and UI are the shipping scene's own. The camera matrix, encoded session and on-disk checkpoint matched before and after. Both treatments counted 230 enabled renderers. Changed pixels cover 22.445% of the 720p frame and 22.457% at 1080p. [Capture record](unity-context.txt)

The six PNGs total 16,144 bytes on disk and 414,776 bytes as raw RGBA texels. Unity reported 731,234 bytes across the six texture objects. The RTX 3070 Editor timings include CPU submission and synchronized one-pixel readback, with 32 samples after eight warmups. At 720p, median and p95 were 1.925 / 10.236 ms before and 2.036 / 8.658 ms after. At 1080p the pairs were 3.090 / 14.399 ms and 2.763 / 11.886 ms. These measurements apply to this offscreen editor harness and machine. [Raw timings](unity-context.txt) · [Floor texture](../../../Unity/Assets/Surlhwa/VisualRenewalV0/Environment/Floor.png) · [Rear wall texture](../../../Unity/Assets/Surlhwa/VisualRenewalV0/Environment/Rear.png) · [Counter panels](../../../Unity/Assets/Surlhwa/VisualRenewalV0/Environment/Panels.png)

## PixelCore reference

The standalone study reconstructs the existing camera projection and room footprint from Q1. It paints a walking approach through blue snow, clustered spruce boughs, carved panels, a raised rear shelf, an empty memory niche and the Prince perched outside the counter. Surface normals, emissive wicks and per-pixel depth feed PixelCore's WebGL2 renderer. The five point sources belong to the wall sconces, the candle and the approach lamps.

| Render | Evidence |
|---|---|
| Native artwork | [640 × 360](pixelcore-native.png) · [Detail at 1× and 2×](pixelcore-detail.png) |
| Integer display sizes | [1280 × 720, 2×](pixelcore-1280.png) · [1920 × 1080, 3×](pixelcore-1920.png) |
| Material, illumination and form | [Albedo](pixelcore-native_albedo.png) · [Light](pixelcore-native_light.png) · [Normals](pixelcore-native_normal.png) · [Depth](pixelcore-native_depth.png) · [Before palette snap](pixelcore-native_prelut.png) |

The standalone figures and shelves are original procedural silhouettes. They provide scale and occlusion for this environment study. The live Unity pair is the evidence for whether the surfaces fit the actual Production cast. The point-sampled display exports repeat each of the native pixels exactly two or three times along each axis. The actual Q1 shots use the original oblique camera and local mesh UVs, so their angled board edges have a different sampling pattern.

The final six-pass capture reported zero console errors, exceptions, failed requests or WebGL errors. A fresh Chrome process rendered the same native PNG byte for byte. Its output contains 188 RGB colors. The PixelCore visual checklist remained open when this bounded study was frozen at minute 27 of its default 45-minute round. Its image analysis found 1.5% isolated pixels against its 1% guideline, a 0.9-stop light range across the play plane and a 0.07-stop range on the far snow band. Some thin snow and shelf highlights could still be grouped more tightly. A final trial with stronger snow relief made broad bands compete with the room. The retained frame keeps the quieter exterior. [Verification and image hashes](checks.json) · [PixelCore look result](pixelcore-look.txt)

## Reproduce

From the repository root, build the six Unity textures and a temporary localhost page, then start the bundled loopback-only server.

```powershell
node Production/Tools/VisualRenewal/Environment/build.mjs
node .agents/skills/pixelcore/scripts/serve.mjs --port 8417 --root Production/Temp/VisualRenewalV0Environment --detach
$env:CHROME = 'C:/Program Files/Google/Chrome/Application/chrome.exe'
$env:PX_PORT = '8417'
node .agents/skills/pixelcore/scripts/shot.mjs http://127.0.0.1:8417/index.html --out Production/Validation/PixelCoreV0/Environment/pixelcore-native.png --view final,albedo,light,normal,depth,prelut --t 0 --scale 1 --timeout 120000 --strict --gpu swiftshader
node .agents/skills/pixelcore/scripts/shot.mjs http://127.0.0.1:8417/index.html --out Production/Temp/vr-A-repeat.png --t 0 --scale 1 --timeout 120000 --strict --gpu swiftshader
node .agents/skills/pixelcore/scripts/serve.mjs --stop --port 8417
.\Production\Tools\VisualRenewal\run_environment.ps1
python Production/Tools/VisualRenewal/Environment/review.py Production/Temp/vr-A-repeat.png
```

The Node build uses the installed PixelCore engine and its PNG codec. The sheet script uses Pillow and Segoe UI. Chrome hardware mode lost the graphics context while linking the composite pass on this machine. Software WebGL2 completed the render. The Unity capture used NVIDIA hardware separately. The working study is based on Production at `5679128`. [Frame specification](../../../Tools/VisualRenewal/Environment/DECISIONS.md) · [Q1 owner ruling](../../Q1_OWNER_CONFIRMATION.md) · [Original Q1 composition](../../Evidence/q1-final-prince-04/Q1_Prince_Composition_1280.png) · [Gate 3 dialogue reference](../../Evidence/gate3-final-rc-20261121-01/SURLHWA_Gate3_RC/Media/PNG_Originals/A02_prince_in_bar.png)
