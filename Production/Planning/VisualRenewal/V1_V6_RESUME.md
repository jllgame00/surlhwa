# Visual renewal handoff · 2026-12-08

Owner paused work during preflight. V0 is approved for expansion. Resume on the owner's instruction, intended from 2026-12-11 KST. Branch `production-rebuild`, HEAD `c952907e2759beec8af0b5cf5a19ca3413334f39`. This is the reviewed V0 commit.

The current worktree contains one unfinished renewal change: a pair of 720p/1080p cases in `Production/Unity/Assets/Surlhwa/Tests/EditorIntegration/CampaignMotionTests.cs`. They describe a candidate fix for fractional movement of guest artwork. They have not run. The production renderer has not changed. V1–V6 remain open. No build or Unity test was launched in this pass.

The two owner edits in `ServiceEvaluation.cs` and `SliceInputAdapter.cs` predate this pass, as do the untracked PixelCore skill, skill lock and standalone bartending prototype. Preserve these files and any later owner changes. The ignored `Production/Temp/VisualRenewalFinal/Guard` folder holds the preflight owner-file hashes and copies of files the Editor reserialized during V0. Compare against a fresh baseline before making any restoration.

At restart, inspect Git status and recent commits first. Read the approved [renewal plan](VISUAL_RENEWAL_PLAN.md). Run the new walking test against the existing renderer and inspect a real walk at both display sizes before applying a presentation change. The environment, interface and bartending audits can then continue from the V0 evidence. Build the actual final campaign scene into a separate review output so the historical RC Player remains available for comparison.

## Resumed 2026-12-15 KST · V1 movement checkpoint

On `production-rebuild`, the 414 local files in the earlier guard still matched. Fresh protected hashes are in the ignored `Production/Temp/VisualRenewalFinal/Guard/dec15-start.json`. Preserve the owner's two edits, prototype, skill and lock uncommitted. Only the renewal test and this handoff from the starting changes belong to this series. Work in `Production/Unity` only. Preserve the historical Player, evidence and frozen RC1. No new worktree, push, reset, clean or stash. Reuse the single Library, stream short clips and count the review and build separately. The plan contains V0 measured sizes but no numerical storage ceiling.

Owner ruling for V1–V6 rejects **every** generated cast candidate. Preserve authored artwork, identity, seated Prince, contacts, Q1, content, input, saves and normal campaign. Use PixelCore selectively for surfaces, controls and props. The standalone physical bench stays separate from campaign routing.

* The original draft failed both cases on the original renderer (x 247.216568 and 370.82486). Unity Edit Mode results live in `Production/Validation/Evidence/vr-v1-walk-before.xml`. Inspected real Play Mode arrivals at both output sizes before changing the renderer.
* Only a moving cutout is aligned in screen space. The enhanced motion, cast, chair, presentation and Q1 set passed **65/65** in `vr-v1-projection.xml`. All 47 slots were projected in both directions at each size. The [matched replay](../../Validation/VisualRenewal/walk.json) uses isolated Play Mode, 62 moving samples from the native path per height and an extra no-guest submission per sample. Counting differences over 2 RGB levels on jointly visible guest pixels, median and worst changes in 55 held-mesh pairs fell to zero at each size. Foot positions match. This replay does not measure frame rate. The Editor search index logged an unrelated startup exception in batch capture, outside game code.
* Reproduce via `Surlhwa.Editor.RenewalCapture.Run` with `-batchmode -force-d3d11 -renewalOutput <fresh-dir> -campaignSaveRoot <fresh-dir>/save -campaignHistoryRoot <fresh-dir>/history` and no `-quit`. Compare runs using `Production/Tools/VisualRenewal/compare_walk.py`. The local run folders are `walk-before` (initial live inspection), `walk-reference` and `walk-aligned` below `Production/Temp/VisualRenewalFinal/Runs`.

Next complete the V1 GUID inventory, material and Korean type fixtures. Then implement V2–V6 in plan order. A visible dark rectangle in front of the bartender is the reserved workbench mat. Inspect the approach to the stool and foreground snow during V2/V5. Validate the real final campaign with a separate build, then bundle one owner review.

### V1 complete · 2026-12-15

Movement checkpoint `673687b`. [Grammar and reproduction](V1_VISUAL_GRAMMAR.md) links the 327-ID inventory and both 1:1 sheets. The new gallery ran in Unity Play Mode against nine earned checkpoints from first Prince through completed coda, spanning 0–7 memories at both sizes. See `Runs/gallery-base/rooms.tsv` and the 18 reference images locally. All captured camera, state and published-byte checks passed. Review comparisons use these references, the original V0 Windows campaign captures and the earlier Q1 ruling. No generated character is eligible.

Next V2. Preserve `C_ReservedWorkbenchMat` as a usable surface. Validate cap and stool depth at guest scale. Investigate the second empty shell visible in the completed gallery with V4 service visibility. Editor import produces known material, dynamic-font and URP-setting churn. Check actual diffs against fresh starting hashes and isolate only verified generated bytes. The prior stored guard alone cannot distinguish new owner edits.

### V2 interior · 2026-12-15

V1 closed at `a4abbcc`. The first 28 material references in the final scene use 17 new maps (564,160 bytes at RGBA32). Regenerate with Node on `Production/Tools/VisualRenewal/Final/walnut.mjs` and `shelves.mjs`. The first also accepts `--ambient` for the comparison, so always run the normal bake last. PixelCore paints the local surfaces and new glasses. The old `Act1Assets/ProductionArt/ShelfBottles.png` supplies the individual bottle profiles, necks and labels. The existing leather tops, lanterns, costume and prop masters remain intact.

In Play Mode compare the two heights in local `Runs/v2-ambient`, `v2-lamp`, `v2-shelves` and `v2-interior`. Local warmth, a shorter floor shadow, lower stemware and a clear swing background won the comparison. The last set also advances `brew-act7-intro-18-0` to the real focused view. The optional `brew-` prefix expects a no-choice introduction and only moves the isolated copy. `python Production/Tools/VisualRenewal/check_room.py` verifies the V0 scene difference, importer values, references, coverage and both coplanar joins. The two top maps match the shared counter texels exactly. Empty shells and tool clarity still belong to V4.

Next complete winter, the seven memory checks, walk replay and automated V2 regressions. Keep original Q1 marks, seat line and breathing room. Run the final performance probe in V6 before claiming the material budget.
