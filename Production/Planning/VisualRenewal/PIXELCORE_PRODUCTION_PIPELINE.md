# Reproducing V0

Use the repository root as the working directory on Windows. The production scene, physical bench, approved cast and earned-checkpoint evidence provided the references. V0 stores the editable sources in `Production/Tools/VisualRenewal`, the imported assets in `Production/Unity/Assets/Surlhwa/VisualRenewalV0` and review media in `Production/Validation/PixelCoreV0`.

## Prepare and identify the inputs

1. Inspect Git HEAD and status, the installed skill lock and the actual Unity project version. This study used Unity 6000.3.7f1 and PixelCore 0.2.0 at the pin in the [capability audit](PIXELCORE_CAPABILITY_AUDIT.md). If the local skill is absent, copy the `skills/pixelcore` directory from that exact upstream revision to `.agents/skills/pixelcore` and retain the upstream license. The large untracked owner skill and local workbench remain local prerequisites.
2. Read the study's `DECISIONS.md` before changing the render. The sources specify landmarks, framing, sampling, colors, pose cells or interaction masks. The [environment brief](../../Tools/VisualRenewal/Environment/DECISIONS.md), [reading and tools brief](../../Tools/VisualRenewal/Workbench/DECISIONS.md) and [cast brief](../../Tools/VisualRenewal/Cast/DECISIONS.md) identify the separate art decisions.
3. Reuse the current final campaign executable for baseline runs. The isolated physical workbench needs the owner's local 4D/4E source and resources. The Q1 environmental Play Mode comparison needs the existing earned Prince intro checkpoint. The cast integration fixture needs only the project assets. Python review helpers use Pillow. Node scripts use the installed skill and standard library. FFmpeg is available for short clips. No web runtime enters the Unity Player.

## Render, import and check

```powershell
$env:CHROME = 'C:/Program Files/Google/Chrome/Application/chrome.exe'
node .agents/skills/pixelcore/scripts/selftest.mjs --out Production/Temp/pixelcore-v0-selftest
python Production/Tools/VisualRenewal/capture_baseline.py 720
python Production/Tools/VisualRenewal/capture_baseline.py 1080
python Production/Tools/VisualRenewal/inspect_grid.py
node Production/Tools/VisualRenewal/Environment/build.mjs
node Production/Tools/VisualRenewal/Workbench/bake.mjs
node Production/Tools/VisualRenewal/Cast/export.mjs
& Production/Tools/VisualRenewal/run_environment.ps1
```

* **Room.** The source projects world positions onto the Q1 reference grid and draws layered surfaces with defined form, material and seeded variation. Inspect the 640 × 360 WebGL reference, albedo and light before looking at the 2×/3× nearest exports. The six independent UV maps are a separate output. The current Unity substrate uses a bounded baked warm pool on fixed wood. Renderers receive the maps in existing material slots through property blocks. Dynamic actors, snow, lamp state, occlusion and earned memories stay in Unity. The capture helper opens the real final scene and compares one simulation frame with the same save in Play Mode. It never saves the production scene. [Environment run notes](../../Validation/PixelCoreV0/Environment/Environment.md)
* **Controls and glassware.** The tool painter adopts the existing alpha/hit silhouettes and constructs shell pixels with PixelCore shapes/forms. The UI buffer produces separate text-free art. Keep shell textures readable where the workbench samples alpha. Keep panels non-readable. Import both with point filtering, unchanged NPOT size, no compression, clamp and no mipmaps. Actual fill, movement and labels remain native. The Unity menu **Surlhwa → Visual Renewal V0 → Open reading and workbench study** opens the isolated entry. The batch method `Surlhwa.VisualRenewal.Editor.InterfaceStudy.Build` builds the review Player once. Launch it with `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -v0-study-capture <absolute-output-folder>`, then use 1920 × 1080 with a different output folder. [Workbench run notes](../../Validation/PixelCoreV0/Workbench/Workbench.md)
* **Cast.** Edit the figure kit construction, light ramps and pose parts. The atlas export keeps its own occupancy alpha and rejects figures crossing a cell or duplicate poses. The Unity batch entry `Surlhwa.VisualRenewalV0.Editor.CastStudy.Capture` uses the production Q1 scene and actual character renderers for two controlled seated fixtures. The texture atlas has no built-in Unity animation. Existing runtime mesh, contacts and movement remain authoritative. [Cast run notes](../../Validation/PixelCoreV0/Cast/Cast.md)
* **Presentation media.** Keep original lossless PNGs and shorter motion evidence. Derive nearest-integer enlargements and mark their source size. Render the Unity targets independently at both sizes. A contact sheet gives an overview; use its full-size PNGs to judge edges, alpha and legibility.

## What becomes a production asset

Modular albedo, mask-matched shells, matte backgrounds, small UI marks and cloth-motion studies are reproducible outputs. Validate a seamless surface at both repeat edges on the actual target UV before approving it for tiling. Static surfaces can carry fixed lamp color locally. A lamp that changes during a story event requires a separate mask or Unity light and a comparison at both intensities. A generic scene `light` or `normal` capture has no automatic Unity material interpretation.

Keep hand-authored faces, the accepted Prince posture, motion contacts and Korean text in their present pipelines. ImageGen was not used for V0. It could supply source alternatives under the project's existing provenance process when a new shape needs art direction. Never substitute its flattened output for liquid level, text, cast state or a memory receipt.
