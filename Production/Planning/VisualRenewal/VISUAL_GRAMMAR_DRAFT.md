# V0 visual grammar

Read the small scene in this order: the guest's silhouette, the bartender's hands, the surface between them, then the surrounding snow. Leave the central shelf niche available to the story. A bench close-up reverses the first two priorities while the player holds a tool.

## Grid and movement

| Plane | Working scale | Sampling and placement |
|---|---|---|
| Environment reference | 640 × 360 | 2× for 720p, 3× for 1080p. Use native crops to judge marks at one source pixel. |
| World surface | Start at 32 texels/unit | Use grain along the physical board. Project the existing mesh through Q1 at pitch 38°, yaw −28°, half-height 4.85. Long strokes (roughly 7–28 texels) survive the pitched projection better than isolated knots. Native geometry, depth and interaction stay continuous. |
| Figures | Study cells 96 × 100, approved seated Prince source 56 × 76 | Align opaque foot/seat contacts. Measured production mesh density is 52 source pixels/unit for bartender and 70 for guests. Q1 character multiplier 1.12. Sprite importer PPU alone does not determine on-screen height. |
| Tools | Existing shell dimensions and sockets | Preserve the alpha silhouette, bottom/hinge, fluid aperture, hit area and hand contact. Draw an open bowl or empty shell first. Update fill, layers, ice and garnish separately from the brew state. |
| UI | 1280 × 720 logical reading layout, 320 × 180 underlying study grid | Try 12/16/24 px source icons. Keep items optically balanced in equal hit boxes. At 1080p use the native Canvas/SDF scale for text and controls. Avoid nearest-neighbour enlargement of lettering. |

Point filtering, sRGB for color and lossless alpha are the initial import settings. Use clamp for standalone sprites and tile wrapping only for tested seamless surfaces. Use native master pixels at integer enlargement for export comparisons. A pitched URP mesh does not project its UV grid onto integer screen pixels. The fixed camera and restrained texture frequency matter more than an importer checkbox here.

The full Prince 1080p capture has **no detectable global integer grid** in PixelCore refkit's 2–12 px search. Its strongest fractional candidate has strength 0.056. This combines geometry, particles, Korean text and actors. It explains why snapping the entire frame would be a poor diagnostic. For V2/V5, compare stationary rails, moving feet and focus transitions independently. Hold snow time constant when checking surface swimming. Test coarser patterns before changing the camera or snapping actor roots. [Measured grid](../../Validation/PixelCoreV0/Baseline/q1-grid.json) · [Current cast measurements](../../Validation/Evidence/UX_Renewal_Phase1/CHARACTER_PROPORTION_AUDIT.md)

In 19 frames of the approved ordinary arrival replay, the same 105 × 42 rear shelf patch remained byte-identical. Fourteen of the 18 horizontal actor steps were over 0.1 output pixel from an integer. At 720p one source guest texel projects to about 1.19 px, a bartender texel to 1.60 px. The moving cutout can therefore resample differently while a stationary shelf stays perfectly steady. This sample isolates the risk on moving characters; the effect during a camera transition still needs a separate measure. [Replay measurements](../../Validation/PixelCoreV0/Baseline/motion-grid.json)

## Color, material and light

The baseline palette sample assigns 41.6% of the complete Prince dialogue frame to a middle blue-grey near `#607580`. The warm orange family covers about 24%. Use the following as starting swatches. Each material may mix with its local lamp and cold ambient within its own ramp. [Measured swatches](../../Validation/PixelCoreV0/Baseline/measured-palette.png)

| Role | Dark → light | Surface treatment |
|---|---|---|
| Sky, distant fir, stone | #283B49 · #435667 · #607580 | Group deep silhouettes behind a quieter value band. Break a stone into broad planes with one snow cap. |
| Snow, drift, footprint | #57778A · #91ADB6 · #DCE2D3 | Low-contrast wind shelves and an interrupted footprint trail. Reserve the lightest plane for exposed ridges. |
| Floor and polished counter | #302633 · #583E3B · #895D4C · #BD8A65 | Matte floor pores follow planks. Give hand-worn rails long interrupted highlights and end grain at turns. |
| Aged steel and brass | #425463 · #71858A · #A4ADA7 / #73513F · #BB9266 | A thin glancing edge describes curvature. Leave a wider reflected dark band through the jigger. Brass belongs at fittings and small light catches. |
| Glass, liquid, ice | #293338 · #687B74 · #D1CDB1 / #5E777D · #B7C8B9 | Clear apertures, two broken rim highlights, shorter frosted edges. Keep actual ingredient hue and horizontal/gravity-relative surface. Offset ice facets so they separate from the rim. |
| Textile, skin, clothing | #403032 · #906455 · #D7A98C · #EDD0AA / #344B4B · #63816B | Soft grouped folds, a few face pixels and uninterrupted coat masses. Preserve ordinary guests at #1E2029–#50515A. |
| Paper, neutral UI and focus | #24252B · #453537 · #D1BE96 · #EEE0BD | Pair warm ink with quiet paper or pale lettering with charcoal. Use #BC9362 only in short focus marks and bindings. |
| Memory and interaction | Local object ramp plus one warm or cool lift | A star may catch a lamp. Do not light a dormant or unearned object. A handle or bracket can carry focus without changing the whole material. |

Broad external cool fill gives snow its value. Place the room's warm light at its fixtures, with an upper-left form key for close-up object studies. Let metal and glass catch small bright reflections, cloth retain wide middle values, and snow receive weak spill near the door. Furniture and feet need short contact shadows. A world albedo export contains structure and pigment. The final lit reference is a guide to recreating exposure; applying it as albedo can light a surface twice.

## Reading and input

Use one inset rule on a dialogue strip and a larger paper surface for a sustained reading task. Keep a clear margin of at least one text line between headings and neighboring controls. Start at the current 720p body sizes (dialogue 21, secondary 16–18 logical pixels) and inspect long Korean strings at normal and large text. Preserve line breaks and fallback glyph coverage in native text.

| State or element | Visible signal |
|---|---|
| Button, hover, keyboard focus | Solid hit area, local value shift on hover, persistent bracket/underline at keyboard focus. Press may recess one source pixel. |
| Selected tab and disabled option | Bookmark, underline or edge shape plus label. A disabled option keeps legible text and a reason where completion depends on it. |
| Icon and prompt | Single recognizable object and adjacent action or key. Align to the physical handle only while actionable. |
| Divider, corner and tooltip | Short rule between content groups. One corner treatment per panel family. Tooltips sit beside the subject and leave the target visible. |
| Transition | Brief settling motion with stable final positions. No input delay to finish a flourish. The existing UI owns modal focus, close/back behavior and accessibility settings. |
