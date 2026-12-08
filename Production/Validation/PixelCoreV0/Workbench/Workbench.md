# Reading and pouring at SURLHWA

The book, recipe leaf and dialogue strip are independent reading surfaces. The tool experiment uses the accepted Phase 4E physical workbench. Its largest change is replacing the sharply banded metal with wider cold and warm reflections while leaving the liquid aperture intact.

## Baselines and decisions

The first-night delivery worker dialogue, a fully known Codex page, the shelf at rest, an active pour, a fast stir and an open notebook were inspected from the original captures. The Codex uses small pale writing on a dark pane. In 4E the tilted vessel, hand, spout and receiver already carry much of the action. An overview may give the impression that the working glass is almost empty even when its ml label is present. The new glass and jigger preserve the interior. The focused readout is confined to an unused part of the workbench header. [Original survey](baseline-survey.jpg) · [4E independent acceptance](../../Evidence/UX_Renewal_Phase4E/FINAL_BARTENDING_ACCEPTANCE.md)

The two narrow glass edges and original alpha profile are important to hit testing. The dark, polished shaker is easier to distinguish from a glass at native size after adding the broad metal highlight. The first pass used strong ring-shaped light around both shelf lamps. The export now samples a continuous local falloff and keeps the mat deliberately quiet. The book's initial coupe illustration was replaced with a low rocks glass after checking the actual known Seolya record. [First pass](first-materials.png) · [Current source pixels](native-materials.png)

## Text and material ownership

The scene loads the original Q1 room and character meshes additively. It disables the campaign controller before its Start method and uses the existing Q1 view and documented seated Prince presentation for this fixture. Body text and speaker come from the ACT 7 bundle's sourced Prince entrance lines. The original TMP Korean typeface renders headings, dialogue, recipe quantities, control labels and the tooltip. These are editable component properties during Play Mode. Their stable text sources and current recipe knowledge remain in the production data. The only runtime state introduced by the reading sample is the open study page, selected fixture record and reading position.

The book offers the authored known Seolya seed and a second, initially unknown record. The unknown page hides identity and recipe details and explains what is missing. The illustration is a printed study, never the player's served glass. The recipe leaf reads disclosed ingredients and exact amounts through RecipeKnowledge.Project and formats ml for display. Its preparation wording is a B-only fixture for the known Seolya Stir record. The 4E notebook and inventory are left with their original owners.

The rye bottle keeps its existing ID, alpha silhouette and shelf location. The same constraint applies to the jigger, mixing glass, rocks glass, cocktail glass, shaker, spoon and ice. All RGB values were generated anew. During play the adapter switches instance texture references only. Every original shell dimension and every alpha byte matches for the eight interactive tool assets. The fill masks, fluid rendering, capacities, input mapping, gesture anchors, actual quantities and feedback are read from the original workbench. A missing local 4E assembly disables that study option. The display skin lives outside Unity Resources. [Per-shell alpha check](skin-mask-checks.json)

## Executed proof

Both supervised standalone Windows runs passed the same interaction. A mouse click opened the book. Two Tab presses and Enter opened the selected known recipe. The mouse opened the physical workbench, grabbed rye whiskey on the first shelf, contacted the jigger at 0 ml, tilted, then released it. The same nonzero volume persisted before and after changing the skin. The book used the original Seolya record (59.15, 29.57 and 29.57 ml at display precision). The Player also checked visible text-element/glyph pointers and TMP overflow for each captured reading page. Review the actual letter shapes and line breaks at full size. [720p receipt](720/checks.json) · [1080p receipt](1080/checks.json)

| Backbuffer | Accepted rye | Empty bench frame interval, original p50 / p95 | Skinned p50 / p95 | Peak process working set |
|---|---:|---:|---:|---:|
| 1280 × 720 | 9.50091 ml | 16.667 / 16.697 ms | 16.667 / 16.670 ms | 486.63 MiB |
| 1920 × 1080 | 9.50400 ml | 16.667 / 16.669 ms | 16.667 / 16.670 ms | 535.01 MiB |

Each measurement used 36 untouched idle frame intervals after eight warm frames on an RTX 3070/D3D11 Windows player capped at 60 fps. They describe this build and short idle scene only. The temporary two-scene build reported 129,484,718 bytes. The generated UI textures occupy 4,032 bytes as PNGs and the tool/material textures 37,735 bytes. Runtime memory includes both loaded scenes and original project assets. [Build identity](build-receipt.json) · [720p process](720/run.json) · [1080p process](1080/run.json)

All eight screenshots per size have their exact requested dimensions, opaque alpha and over 1,200 distinct RGB colors. An initial hidden-window run produced valid inputs but black frames. It was discarded and replaced by a visible game client with a content check per capture. The source board also rendered at 640 × 360 through PixelCore software WebGL2 with zero console, request or GL errors. Its look round measured 0.2% lone pixels. The skill's separate handover verdict remained open at minute 28 of its default 45 minutes, with a zero light-range finding on the deliberately unlit UI inspection sheet. The source export and the actual Unity captures have separate checks. [720p frame checks](720/frame-checks.json) · [1080p frame checks](1080/frame-checks.json) · [PixelCore authoring board](pixelcore-authoring.png)

| Compare | 720p | 1080p |
|---|---|---|
| Current Q1 dialogue, PixelCore room and reading layout, live Unity layout | [Overview](dialogue-review-720.jpg) · [Player](720/dialogue.png) | [Overview](dialogue-review-1080.jpg) · [Player](1080/dialogue.png) |
| Known Seolya recipe rendered in the current Codex and V0 | [Full-size pair](recipe-720p.png) · [Open book](720/codex.png) | [Full-size pair](recipe-1080p.png) · [Open book](1080/codex.png) |
| Phase 4E, PixelCore workbench layout and skinned Unity workbench | [Overview](workbench-review-720.jpg) · [Full-size pair](bench-720p.png) | [Overview](workbench-review-1080.jpg) · [Full-size pair](bench-1080p.png) |
| Same rye, same nonzero ml, original and replacement shell | [Jigger crop](settled-jigger-720.png) · [Active pour](720/pour-after.png) | [Jigger crop](settled-jigger-1080.png) · [Active pour](1080/pour-after.png) |

The middle dialogue comparison uses the environment study's PixelCore room. The middle workbench comparison lays out the generated backdrop and shells alongside the original 4E props retained by the live prototype. Reference captions are a separate Noto Sans KR proof layer. The Unity column contains live rendered native text, geometry and active game logic.

## Reproduce

From the repository root, run `node Production/Tools/VisualRenewal/Workbench/bake.mjs` using the installed PixelCore skill. It reads only alpha from the existing workbench shells and paints new materials with PixelCore PixelBuf, shape/form/paintSurface and its native UiBatch panel renderer. PNGs under the isolated Unity folder are the distributable source outputs. Add `--stage` for a self-contained authoring page under `Production/Temp/VisualRenewalV0/WorkbenchPage`. Its entry is `Production/Tools/VisualRenewal/Workbench/index.html`. The UI composition uses live Unity text to preserve Korean coverage. [Generation source](../../../Tools/VisualRenewal/Workbench/bake.mjs) · [Pre-art decisions](../../../Tools/VisualRenewal/Workbench/DECISIONS.md)

In the Production Unity project, choose **Surlhwa → Visual Renewal V0 → Open reading and workbench study** and enter Play Mode. Use the mouse, Tab/Shift-Tab, arrow keys and Enter to navigate. Esc backs out of a reading panel. F1 or the button in the reserved workbench header returns to dialogue. To reproduce the Windows sample, use the Unity execute method `Surlhwa.VisualRenewal.Editor.InterfaceStudy.Build`. Run the resulting temporary player with `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -v0-study-capture <absolute-output-directory>` and repeat at 1920 × 1080. The optional capture path exercises the visible controls via Input System keyboard and mouse events. The verification bridge only observes amounts and identity. A receipt is written after positive flow and stable release.

## Production decision

Retain the material prototypes and prioritize the book surfaces and empty glass shells for owner comparison. Extend the existing campaign UI with authored skins only after testing its full nine-page catalog, partially disclosed methods, larger text, high contrast, return focus after modal stacks, long dialogue and multi-speaker layouts. The sample covers two records and four authored lines. The native TMP components and their styling can be reused in that test. The existing settings and campaign focus behavior should remain the authority.

Keep the 4E input geometry and original masks while judging a skin. The 480 × 270 backdrop and authored shell sizes follow 4E's existing scaling at 720p. Use the supplied native sheet to distinguish original pixel structure from display resampling. The quiet mat, flatter rye label and jigger glints need an owner comparison in motion. Slow/fast stir readability, possible strainer overlap and repetitive contact sounds are existing 4E follow-up items. This experiment makes no change to their behavior. [4E remaining issues](../../Evidence/UX_Renewal_Phase4E/REMAINING_ISSUES.md)
