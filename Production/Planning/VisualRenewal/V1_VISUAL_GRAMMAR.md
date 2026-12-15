# The room and the page

The guest reads first in the wide shot. The bartender's hands and the place for a glass make the next connection. Keep open air around the bar and a little dark wood between memory objects. When the view changes to preparation, let liquid and contact edges take the lead. Names and words stay in Korean TMP.

[720p reference](../../Validation/VisualRenewal/grammar-720.png) · [1080p reference](../../Validation/VisualRenewal/grammar-1080.png) · [Editable ramps](../../Tools/VisualRenewal/Final/palette.mjs) · [Art direction](../../Tools/VisualRenewal/Final/DECISIONS.md)

These are matched native crops from the accepted Q1 family. The moving visitor is the aligned final-scene replay. The Prince, bartender and earned star are Play Mode loads of the first Prince and paired introduction. Metal, ice, glass and type are the opening Windows campaign captures kept with V0. The samples show source appearance alongside the target ramps. V0 expansion approved the direction. The six individual ramp choices still need the owner's eye.

## Projection and materials

The camera remains at pitch 38°, yaw −28°, vertical half-size 4.85, then 28° / 0° / 3.7 at the worktop. The 640 × 360 art guide gives 2× and 3× marks at the two review sizes. The world and type render at output resolution. At 32 texels per metre the wide view gives 2.32 and 3.48 output pixels per unforeshortened world texel, before pitch and yaw. Long marks, low local contrast and a fixed camera keep the oblique planes calm.

| Family | Light and fitting | Binding and sampling |
| --- | --- | --- |
| Winter | Cool diffuse field. Group firs behind the side margins. Uneven blue shadow sits under a thin windward lip. Leave the approach legible. | Native outdoor mesh and animated precipitation. Clamp bespoke UVs. Repeat only on a verified tile. |
| Walnut | Amber from real fixture positions, soft reflected bands on hand-worn edges. Cut 7–28 texel grain strokes with the run. | Fixed unlit UVs may include their own local lamp falloff. No second light pass on a baked map. Leave dynamic marks in Unity. |
| Cloth | Group folds in a middle value, one warmer stitch and a dark turn-under. Keep the jigger foot visible against the mat. | No transparency on opaque joinery or work mat. Retain the existing mask on folded service cloth. |
| Glass and ice | Two broken highlights, cool heel and open mouth. Keep facets shorter than the rim and preserve the angle of the liquid surface. | Live vessel boundaries own fill. Keep alpha, pivots, garnish and stem clearances. |
| Metal | Upper-left silver, dark reflected band and one warm edge. Show the receiving lip when pouring. | Tool shells stay in the original sockets. Keep the literal alpha bytes of any OS hit-test mask and its read access. |
| Memories | Small value change against the local support. Only the correct earned variant can glow. Leave calm space for a later object. | Existing receipt-driven geometry, animation and lighting clocks. Keep dormant objects invisible. |

New standalone colour maps use sRGB, point filtering, no mipmaps or compression, native NPOT dimensions and clamp on both axes. Coverage is straight alpha. Mask data alone is linear if exported separately. World cutouts retain their existing alpha thresholds and depth writes. Soft UI edges use normal uGUI blending. Keep the artwork on independent textures or leave at least two duplicated edge texels of gutter around each point-sampled atlas region. Never sample a neighboring cell. Archive unchanged imported actors, tools and font settings as exceptions rather than silently changing their sampling.

## Cast and type

Keep all character poses, costumes, face and blink frames. The bartender is authored at 52 pixels per metre, visitors at 70, Q1 multiplier 1.12. Preserve physical roots, soles and seated pelvis, the Prince's side-quarter binding, the lovers' two seats and one glass. Only moving artwork receives the measured half-output-pixel correction. Preserve stillness when the scene calls for it.

One logical canvas unit is one pixel at 720p. Use 4-unit spacing, 12–24 units of inset for sustained text and short 2-unit rules. Leave at least a line's own height in the heading area. Keep 16-unit marks beside a written action, 12 for small tabs and 24 for the title binding. Preserve every existing hotkey, focus restoration and active rectangle. In compact groups use the current controls' narrowest bounds as the floor. Use a persistent shape for selection and another for focus. Pressed feedback stays within the original hit box.

Retain the 17-unit speaker and 21-unit body as lower bounds for dialogue at regular scale, with warm light on dark cloth. Read long passages on a quiet field. Use dark ink on paper for the collection, with large and high-contrast variants checked against actual Korean lines. Numbers, actual ingredients, Unknown, Partial and Known stay projected by their existing owners. Keep a single intentional action associated with the current line.

## Reproducibility

[Initial GUID inventory](../../Validation/VisualRenewal/initial-guids.csv) covers 327 unique IDs in the final scene, all 13 FinalArt files and their serialized dependencies. This includes two Unity built-in identifiers, four package assets and generated JSON references in the imported project. There are 216 distinct direct scene references and 34 direct FinalArt references. The [inventory script](../../Tools/VisualRenewal/inventory.py) rejects missing identities, duplicate project GUIDs, V0 bindings and prototype dependencies. Run it after Editor import with an output CSV path.

Load the final scene with the command in [the resume record](V1_V6_RESUME.md). Add `-renewalCheckpoints` pointing to the earned `rc-performance-1080-20261121-01/checkpoints` folder and `-renewalGallery prince-intro-First,act7-intro-17-0,act7-intro-24-0,act7-intro-25-0,act7-intro-28-0,act7-intro-33-0,act7-intro-37-0,act7-intro-42-0,act7-complete`. The gallery uses fresh review storage, the standard load and Continue, and verifies file bytes, state and camera on each sampled pair. Its UI is hidden to expose the room. Use the real Windows Player for type and controls. Run `node Production/Tools/VisualRenewal/Final/swatches.mjs <gallery-dir> <walk-dir>` on the V1 captures to reproduce the reference sheets.
