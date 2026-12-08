# PixelCore on this workstation

The installed skill is `.agents/skills/pixelcore/SKILL.md`, version **0.2.0**. The pre-existing project lock identifies `xikhar/pixelcore` at **d6ed15e496217985402e6ef0f6c37bb6d35d7b42** and records content hash `8e444b7b3e7c7ed7417aa3eaa4dd3542426abb6f3bdc2c64f806c199a4dd097a`. This was an existing local installation. Restoration can use the pinned upstream skill directory; avoid an unversioned upgrade halfway through an asset set. [Upstream pinned README](https://github.com/xikhar/pixelcore/blob/d6ed15e496217985402e6ef0f6c37bb6d35d7b42/README.md)

The upstream software is MIT, copyright 2026 Shikhar. Distributing a copy or substantial portion of the engine requires the notice and license. The installed skill directory does not include the upstream root LICENSE. Keep that license with any future vendored copy. V0 project sources reference the separately installed package. Gallery material includes external-to-this-project engine examples and generated styles. No gallery illustration, character, palette or scene was imported as a SURLHWA asset. Existing project art, names and font rights retain their separate provenance. [Pinned license](https://github.com/xikhar/pixelcore/blob/d6ed15e496217985402e6ef0f6c37bb6d35d7b42/LICENSE) · [Project credits](../../../Docs/CREDITS.md)

## Executed

Reviewed the local self-test's CLI, harness process launch, loopback-only test server, scripts for reference measurement, PNG codec and capture path before use. The official tools use built-in Node libraries. The self-test exercises a temporary browser profile, local fixture, keyboard and mouse delivery, float render targets, PNG capture and repeated-time capture. It does not operate Unity or the user's normal Chrome profile.

* Node 24.13.0 meets the 22+ harness requirement. FFmpeg 8.1.1 was available. No dependency installation was required.
* Automatic Windows Chrome discovery failed. Explicitly setting `CHROME=C:/Program Files/Google/Chrome/Application/chrome.exe` resolved the issue. WebGL2 hardware rendering used ANGLE/D3D11 on an NVIDIA RTX 3070. EXT_color_buffer_float and RGBA16F passed.
* The test captured a nonblank 800 × 450 image with 6,446 colors and a 320 × 180 final/depth pair. Keyboard, mouse, deterministic time seek and console checks passed. Two warnings measured approximately 164–165 Hz against the script's 60 Hz assumption. These are fixture checks; use the Unity measurements for integration cost.
* Refkit measured color and spatial lattice on the project's own Prince capture. The CPU painter, figure parts and UI buffer offer deterministic exports without a browser for appropriate assets. The normal, depth, light and final outputs encode different quantities; never infer Unity tangent-space normal compatibility from a debug display.

## Deployment fit

| Capability | V0 production use | Limitation |
|---|---|---|
| A. Procedural art | Original geometry, painted masks, forms, seeded material variation | Repetition and pose design remain visible at 1×. A seed is not an artistic specification. |
| B. UI composition | Paper, dark panels, brass marks, icon studies and reusable textures | Ship text, focus, scrolling, state disclosure and interaction in Unity. Browser text/layout does not establish Korean readability. |
| C. Reference-driven composition | Measure approved framing, compare landmark positions, sample palette and infer useful grid sizes | A captured perspective scene does not reconstruct mesh topology, occlusion or actual hit targets. |
| D. Textures | Export selected albedo planes or targeted two-dimensional material patches. Reapply to existing UVs. | A cropped flat render is not inherently seamless or aligned to the production mesh. |
| E. Lighting | Explore exterior fill, localized wood warmth and reflective steps. Compare source, lit reference and Unity result. | Final color depends on Unity material and shader. In particular, the current unlit surfaces do not gain real lamp falloff from a base-map replacement. |
| F. Characters | Construct small views from integer-coordinate posed parts, export frames and compare to accepted cast | Identity, natural posture and contact require authored judgment. |
| G. Capture | Lossless PNG, alpha from authored occupancy where defined, nearest-neighbor review sizes and frame sequences | Alpha cannot be recovered reliably from a lit opaque composition. Render independent elements with a defined mask. |
| H. Verification | Reference grid, palette, actual PNG dimensions, repeatability, pose/cell bounds and Unity paired frames | No automated metric scores emotional appeal or approves tuned interaction. |
| I. Unity | PNGs enter through ordinary texture import, native mesh material slots, live UI and scoped workbench texture bindings | No official Unity integration was identified. The shipped game requires no Chromium, JS engine, Node or PixelCore runtime. |
