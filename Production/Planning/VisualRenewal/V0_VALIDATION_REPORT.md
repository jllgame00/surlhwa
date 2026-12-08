# PixelCore V0 review record

**PIXELCORE_V0_READY_FOR_OWNER_REVIEW**

**Owner decision requested:** use PixelCore offline for bounded material and UI art alongside Unity, retain the existing authored cast, and prototype exterior depth before committing to a room-wide replacement. V0 delivers four studies and a production plan. The local [visual review](../../Validation/review-pixelcore-v0.html) lets the reader switch states and resolutions and inspect original pixels.

## Evidence and authority

Starting commit **567912814574f56e95f61c115acc91b52f2e5523** on `production-rebuild`. The local V0 checkpoint can be identified by `git log --diff-filter=A --format=%H -- Production/Validation/review-pixelcore-v0.html`. This identifies the original addition even after later review-page edits.

| Check | Result and scope |
|---|---|
| Current campaign | Launched the installed final Windows Player independently at 1280 × 720 and 1920 × 1080. The existing proof drove simulated Input System controls as far as the first service response. Each bounded run retained six native-resolution captures, used its own save/history and stopped intentionally. Executable SHA-256 begins 87f77539; presentation DLL begins 6cac3b1d. [720p identity](../../Validation/PixelCoreV0/Baseline/720/run.json) · [1080p identity](../../Validation/PixelCoreV0/Baseline/1080/run.json) |
| Original room and UI | Current-source Play Mode entered the actual Prince introduction using a copy of an earned checkpoint. Historical matched-state captures supplement the methods, late guests, settings, memories and ending. 4E's OS-pointer recordings are historical evidence from a different executable. |
| Engine and import | PixelCore's stock hardware self-test passed. The full A page rendered through SwiftShader after the hardware context failed during shader linking. The 188-color 640 × 360 output reproduced byte-for-byte. Albedo, normal, depth and computed-light outputs were captured independently. C/D CPU mask and atlas exports are distinct from full WebGL renders. [A checks](../../Validation/PixelCoreV0/Environment/checks.json) · [Capability audit](PIXELCORE_CAPABILITY_AUDIT.md) |
| A · Environment | Six texture maps assigned to ten material slots on eight existing meshes. Both layouts have 230 enabled renderers. Same source scene, camera matrix, session encoding and published checkpoint bytes. Only 22.45% of frame pixels changed at 720p. Wood treatment is integrated. Exterior and original procedural figures remain reference-only. [Same-frame record](../../Validation/PixelCoreV0/Environment/unity-context.txt) |
| B · Reader | Native Korean dialogue, small Codex and known recipe sheet in the isolated sample. Book entry through pointer and recipe selection through keyboard. The room is rendered by the real final-scene geometry. The sample disables the campaign controller before startup; the page fixture never opens its save store. |
| C · Physical workbench | Two presentations of the same real 4E workbench. Eight shells preserve original dimensions and every alpha byte. Real tool, liquid and receiving vessel share existing input and state. Input proofs are simulated events in an actual Windows Player. [Alpha checks](../../Validation/PixelCoreV0/Workbench/skin-mask-checks.json) · [720p interaction](../../Validation/PixelCoreV0/Workbench/720/checks.json) · [1080p interaction](../../Validation/PixelCoreV0/Workbench/1080/checks.json) |
| D · Cast | 27 poses in an 864 × 300 transparent atlas. 864 × 336 software WebGL2 model sheet. Eight Unity renderings on real character planes with two seated fixtures, current and proposed cast, both resolutions. Zero changed pixels outside the actor regions and zero opaque neighboring atlas samples. The motion sample is a prepared sheet comparison, separate from those static Unity fixtures. [Cast checks](../../Validation/PixelCoreV0/Cast/capture-checks.json) |
| Focused regressions | Unity 6000.3.7f1 compiled the local project. **30/30 Edit Mode cases passed** across WorkbenchAdapterTests, WorkbenchBowlTests and the named Q1 focus transition. The owner workbench's normalized-input seam and the study Player's simulated pointer provide different tiers. No new OS-level gameplay-input certification is inferred. [Local NUnit result](../../Validation/Evidence/pixelcore-v0-focused.xml) |

## Cost of the room sample

On the RTX 3070, a 32-sample offscreen camera submission with a synchronized one-pixel readback after eight warmup submissions yielded the following elapsed times. The original preceded the revised treatment in one held simulation frame. The cost includes Editor and driver synchronization. It does not identify a statistically reliable speedup.

| Size | Original p50 / p95 | Revised p50 / p95 |
|---|---|---|
| 1280 × 720 | 1.925 / 10.236 ms | 2.036 / 8.658 ms |
| 1920 × 1080 | 3.090 / 14.399 ms | 2.763 / 11.886 ms |

Six environment PNGs occupy 16,144 bytes compressed, 414,776 bytes as RGBA texels and an estimated 731,234 bytes across Unity texture objects. The working set from an isolated B/C review Player includes Unity, the room, fonts and the capture harness. Its process receipts report the actual observed peak at each resolution. [720p process](../../Validation/PixelCoreV0/Workbench/720/run.json) · [1080p process](../../Validation/PixelCoreV0/Workbench/1080/run.json)

## Internal comparison

At 720p the pointer moved **9.501 ml of rye whiskey** into the jigger, starting from 0 ml on contact. At 1080p the independent run moved **9.504 ml**. Both kept the amount and ingredient through release and the original/revised skin switch. Visible Korean TMP text was checked for overflow and missing glyph references in the three study pages. The first hidden Player run produced transparent screenshots despite successful input. Those frames were rejected. The final interactive runs verified actual rendered content and captured both empty and filled states.

The 36 capped idle frame intervals per skin had a 720p p95 of 16.697 ms before / 16.670 ms after and a 1080p p95 of 16.669 / 16.670 ms. Process peaks were about 487 MiB and 535 MiB. These short, capped samples detect a gross stall in the study and do not measure a campaign-wide speed difference.

Each cell is **current / PixelCore study / Unity-integrated sample**. The three values rate the same criterion. **1** means unusable in this role, **2** substantial rework, **3** usable with visible or technical limits, **4** a strong bounded fit and **5** fully demonstrated in the representative context. For performance and production cost, higher means lower expected burden. These two rows use the observed rendering path, asset sizes and actual iteration burden; an offline concept receives at most 3 for runtime cost without a like-for-like Unity measurement. Scores express a production judgment, not an owner ruling or benchmark.

| Criterion | A · Room | B · Reader | C · Tools | D · Cast |
|---|---|---|---|---|
| SURLHWA identity | 5 / 4 / 5 | 4 / 4 / 4 | 4 / 4 / 4 | 5 / 3 / 3 |
| Overall visual quality | 4 / 3 / 4 | 3 / 4 / 4 | 4 / 3 / 4 | 5 / 3 / 3 |
| Composition | 5 / 4 / 5 | 3 / 4 / 4 | 4 / 4 / 4 | 4 / 3 / 4 |
| Pixel consistency | 3 / 4 / 3 | 3 / 4 / 4 | 3 / 4 / 3 | 4 / 4 / 3 |
| Palette consistency | 4 / 4 / 4 | 4 / 4 / 4 | 4 / 4 / 4 | 5 / 4 / 3 |
| Material readability | 3 / 4 / 4 | 2 / 4 / 4 | 3 / 4 / 4 | 4 / 3 / 3 |
| Lighting coherence | 4 / 3 / 3 | 4 / 3 / 4 | 3 / 4 / 4 | 4 / 3 / 3 |
| Emotional atmosphere | 5 / 3 / 4 | 3 / 4 / 4 | 3 / 4 / 4 | 5 / 2 / 3 |
| Gameplay readability | 4 / 3 / 4 | 4 / 3 / 4 | 4 / 3 / 4 | 4 / 3 / 3 |
| Unity integration practicality | 5 / 3 / 4 | 5 / 3 / 4 | 5 / 3 / 3 | 5 / 3 / 4 |
| Reproducibility | 4 / 5 / 4 | 4 / 5 / 4 | 4 / 5 / 4 | 4 / 5 / 4 |
| Performance burden | 4 / 3 / 4 | 4 / 3 / 3 | 4 / 3 / 3 | 4 / 3 / 4 |
| Production cost | 4 / 3 / 4 | 3 / 4 / 4 | 4 / 4 / 3 | 4 / 2 / 3 |

**A.** Long, quieter planks give figures room to read. The front panels repeat and the baseline has more convincing wear and lamp spill. The Q1 camera and memory composition remain preferable to the flatter standalone study. **B.** The book separates index, ingredients and amounts clearly. It uses more opaque screen area than the current recipe window and covers fewer knowledge states. **C.** The jigger's broad highlights separate warm and cool metal; the empty mixing glass is deliberately quiet. Simplifying the rye label costs some bottle individuality. Original input skins remain valuable because their alpha doubles as interaction geometry. **D.** The proposed Prince loses scarf separation, the bartender's gaze turns away and the visitor's dark masses merge. The generated atlas proved an export route and lost the artistic comparison.

| Subsystem | Recommendation |
|---|---|
| Offline deterministic surface masters and color studies | **ADOPT_PIXELCORE** |
| Room, furniture and prop materials on existing geometry | **ADOPT_HYBRID_PIPELINE** |
| Snow, distant scenery, environmental animation and dynamic lighting | **INVESTIGATE_FURTHER** |
| Native Korean interface, paper, icons and states | **ADOPT_HYBRID_PIPELINE** |
| Tool shells, glass, work surface, ice art | **ADOPT_HYBRID_PIPELINE** |
| Liquid volume/layers, recipe/ingredient, input and result truth | **KEEP_EXISTING_PIPELINE** |
| Cast masters, seat contacts and directional runtime | **KEEP_EXISTING_PIPELINE** |
| Earned memory visibility and animation triggers | **KEEP_EXISTING_PIPELINE** |
| Title, transitions and ending art | **INVESTIGATE_FURTHER** |

## Package and preservation

The local HTML review passed 44 decoded view/size combinations and 49 file links, including the 1:1 pixel controls. Independent checks resolved all 32 non-built-in serialized dependencies in the isolated study scene, checked 29 texture imports and decoded the distinct filled, empty, dialogue, index and recipe frames. [Page checks](../../Validation/PixelCoreV0/review-checks.json) · [Asset checks](../../Validation/PixelCoreV0/asset-checks.json)

The review page and its evidence occupy **36.5 MiB**. Source, documentation, imported assets and the review together occupy **36.9 MiB** before Git compression. The usable local Windows review build with its build/run logs occupies another **124.7 MiB** under ignored Temp. This checkout lacked a Production Unity Library at preflight. Importing and building populated the single project's ignored cache to **1.79 GiB**. Compact temporary capture logs and the two environment checkpoint copies add approximately 2 MiB. No duplicate project, worktree, engine Library, historical evidence deletion or raw motion dump was required.

Unity reserialized 36 previously clean materials/font assets while importing/building. Each file was restored to the independently protected SHA-256, and the generated URP setting was isolated in Temp. All **1,718** files in the prior production protection manifest matched again, including 148 local workbench files and the two unstaged owner source edits. V0 adds a separate study scene. The original scene list and campaign assets remain on their existing paths. [Preservation result](../../Validation/PixelCoreV0/preservation.json)

The PixelCore art-review gates remained open on the flat/unlit UI plate, the room's low light variation and isolated pixels, and character-sheet details. These are reasons to review specific assets selectively. The [limitations ledger](V0_DEBT_AND_LIMITATIONS.md) distinguishes current defects, untested cases and owner decisions. The [renewal plan](VISUAL_RENEWAL_PLAN.md) schedules production adoption after review.
