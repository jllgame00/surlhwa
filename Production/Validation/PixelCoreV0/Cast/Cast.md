# Character feasibility

**Keep the current cast. Use PixelCore for pose and motion planning.** The study can generate grounded, transparent frames for the existing character planes. At bar distance the current Prince has a clearer gaze and scarf, the bartender has a more distinct listening posture, and the visitor's outer coat reads more clearly.

[Native sheet](native-sheet.png) · [2.4-second motion sample](cast-motion.gif) · [720p texture comparison](comparison-720.png) · [1080p texture comparison](comparison-1080.png) · [Costume crops](costume-seat-crops.png) · [Unity seat and counter crops](unity-seat-crops.png)

PixelCore also rendered all 27 cells in its WebGL2 sheet viewer. The strict software WebGL capture at 864 × 336 returned zero console errors, exceptions, failed requests or GL errors. The transparent export contains 60 opaque colors. [WebGL2 capture](webgl-sheet.png) · [Atlas](../../../Unity/Assets/Surlhwa/VisualRenewalV0/Cast/CastStudy.png)

The PNG occupies 29,167 bytes on disk. Its uncompressed RGBA8 texel payload is 1,036,800 bytes before driver overhead. Unity samples a fixed texture. PixelCore figure generation runs offline. New cast members still need direction-specific hair, garment and seated shapes authored individually.

PixelCore's character round found all 27 actor boxes. Its lit sheet contained 40 distinct colors and 2.1% isolated single pixels against the skill's 1% target. The final-art handover gate remained open, including six unendorsed view and motion checklist items. The initial automatic-GPU capture timed out. A strict software-WebGL capture succeeded, and the subsequent review round reproduced its final pixels byte for byte.

## What the comparisons show

| Character | Retained in the study | Visible loss |
|---|---|---|
| Bartender | Rolled light sleeves, dark apron, swept brown hair and compact stance remain recognizable. The feet and lower apron occlude correctly at the counter. | The proposed quarter view turns screen-right while the guest sits to screen-left. The brighter planes around the eye and nose dominate the face. The current authored listening frame also has a purposeful hand clasp. |
| Little Prince | Blond head, ivory scarf, green coat and boots remain identifiable. One hand is at the side, one toward the knee. Both boots remain visible in the Q1 room. | The scarf narrows into the near hand. Parallel crown bands read as a swept cap. The darker profile and joined thigh shapes weaken the youthful expression and relaxed weight of the owner-accepted pose. The current source has a more distinct bent knee, bright cheek and uneven curls. |
| Anonymous visitor | No eyes or exposed skin. Five charcoal values hold a covered head, a high collar and a long coat. | From the back, the scarf merges with the torso and the second boot reads late. The current long scarf and staggered hems distinguish the visitor from the stool at full room distance. |

The two contact poses and passing pose are usable blocking references. The one-pixel seated breath, short blink and scarf movement respect the low activity of the scene. The shared shoulder construction and similar idle silhouette give the three figures less individual behavior than the authored set. The bartender's seated pose is exploratory. Existing production uses standing/listening at the counter.

## Sources, construction and scale

The ACT 1 original character sheet, the Q1 anonymous back-quarter original, and the accepted Prince redraw supplied design reference. The current 96 × 100 Prince texture retains a 56 × 76 opaque silhouette. The October 31 owner ruling accepts the separated hands, staggered boots, relaxed shoulder and screen-right perch. The soft quarter camera, 1.12× character presence, stool and contact anchor remain the spatial reference. [ACT 1 authored sheet](../../../SourceArt/Act1Production/Characters.png) · [Accepted Prince source](../../../SourceArt/PrinceSeatedCorrection/PrinceSeatedSource.png) · [Anonymous back-quarter sheet](../../../SourceArt/QuarterView/SeatedBackQuarterAtlasAnonymous.png) · [Owner ruling](../../Q1_OWNER_CONFIRMATION.md)

The 27 proposed frames are original procedural figures drawn with PixelCore 0.2.0's `createFigure` API. Hand-authored polygons, ellipses and tapered capsules describe the garments, boots, head and hair. PixelCore generates form tones, the silhouette and the display list from those shapes under one upper-left key. The same list supplies the RGBA atlas and the WebGL sheet. Only the comparison scripts open source art. The source path uses deterministic integer rasterization and no generated image input. [Art direction and palette](../../../Tools/VisualRenewal/Cast/DECISIONS.md) · [Pose source](../../../Tools/VisualRenewal/Cast/figures.mjs)

The first render aligned both feet in the quarter view, reduced the scarf to a thin tip and gave the seated Prince a frontal stare. The revised figures separate the boots, vary the head outline by view, turn the Prince's profile outward, split the scarf tip, and add a near trouser/knee plane. At 3× these changes improve the joint and foot read. They leave the authored cast ahead in expression and silhouette.

The native sheet uses 96 × 100 cells. The paired texture plates match opaque height in each pair. The sitting guest is 89 display pixels at 720p and 135 at 1080p, using a masked nearest-neighbour fit against the accepted Q1 capture. The standing study uses a round 100/150-pixel comparison height. The separate Unity plates provide the actual full-scene scale for both.

## Unity evidence

The isolated batch fixture opened `Bar_Q1_Final.unity` in edit mode, drew the current bartender and a single seated guest, then applied atlas UVs using a renderer property block. It kept the Q1 camera, meshes, world transforms, original material shader, depth write and contact geometry. Each proposed opaque silhouette was mapped to the current texture's centre, lower edge and height. The 864 × 300 RGBA texture imports at native dimensions with point filtering and no mipmaps. The fixture saves PNGs and leaves the scene file untouched. [Capture fixture](../../../Unity/Assets/Surlhwa/VisualRenewalV0/Editor/CastStudy.cs)

| Fixture | 1280 × 720 | 1920 × 1080 |
|---|---|---|
| Current Prince + bartender | [Q1 render](unity-prince-current-1280.png) | [Q1 render](unity-prince-current-1920.png) |
| Proposed Prince + bartender | [Q1 render](unity-prince-pixelcore-1280.png) | [Q1 render](unity-prince-pixelcore-1920.png) |
| Current visitor + bartender | [Q1 render](unity-visitor-current-1280.png) | [Q1 render](unity-visitor-current-1920.png) |
| Proposed visitor + bartender | [Q1 render](unity-visitor-pixelcore-1280.png) | [Q1 render](unity-visitor-pixelcore-1920.png) |

The Prince pair changed 8,677 pixels at 720p and 19,461 at 1080p. The visitor pair changed 9,263 and 20,868. Every changed pixel fell within the two actor regions at both resolutions. Native UV checks found zero opaque samples from neighboring cells and zero silhouette overhang beyond the old texture footprint for all three bindings. The cropped Unity renders show both guests' boot ends. The bartender remains hidden below the existing counter rim. [Measurements](capture-checks.json)

## Reproduction

From the repository root, run `node Production/Tools/VisualRenewal/Cast/export.mjs`, then `python Production/Tools/VisualRenewal/Cast/review.py` with Pillow. The former writes the single atlas and checks cell bounds, distinct poses and dropped draw spans. For Unity verification run a disposable Unity 6000.3.7f1 batch Editor with `-projectPath Production/Unity -executeMethod Surlhwa.VisualRenewalV0.Editor.CastStudy.Capture -quit`, then rerun the Python review to compare all eight full-frame outputs. [Export program](../../../Tools/VisualRenewal/Cast/export.mjs) · [Review and checks](../../../Tools/VisualRenewal/Cast/review.py)

The GIF shows model-sheet motion. The eight Unity frames are static fixtures. Campaign timing, runtime animation transitions, final expression, art adoption and owner sign-off remain outside this proof.
