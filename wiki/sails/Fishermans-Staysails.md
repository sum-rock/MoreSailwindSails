# Fisherman's Staysails

Mk.A, Mk.B, and Mk.C share one rig and differ in their authored sail cut. At the
shipyard, select a fitted stay whose ends meet two distinct physical masts, then
choose a cut under **Staysails**. The same fitting rules apply to custom
Fisherman's Stays and to qualifying native or modded stays. A boat with a
suitable stay can carry the sail without a catalog entry.

This page covers **0.6.0**. The linked code is the source of truth.

## Prefab IDs and fitting

| Sail         | Prefab sail ID | Luff length | Foot direction toward the aft mast |
| ------------ | -------------- | ----------- | ---------------------------------- |
| [Mk.A][mk-a] | **401**        | `W`         | Falls at 20°                       |
| [Mk.B][mk-b] | **402**        | `W`         | Level                              |
| [Mk.C][mk-c] | **403**        | `1.5 × W`   | Rises at 40°                       |

Here `W` is the cut's width, and the foot directions are measured in the
forward-mast frame before shipyard scaling. “Level” means perpendicular to that
mast, so the foot follows a raked mast's frame rather than remaining
world-level.

These are `Sail.prefabIndex` / `PrefabsDirectory.sails` identities saved by
Sailwind. They are separate from the
[stay mount indexes](Fishermans-Stay#mount-identity-and-brig-example) starting
at 128. Keep existing prefab IDs stable when changing the implementation.

The [builder][prefab] creates a
[new sail](Sail-definitions-and-assets#sail-prefab-construction) for each cut
and clones the paired sheet and reef controllers from Brig Jib **110**. The
[rig][rig] connects both sheets to one clew attachment and routes the halyard
through two new guides to the aft head.

Registration refuses an occupied destination slot and runs after optional
Shipyard Expansion setup and before All Sails in All Shipyards caches its
inventory. New shipyard selections start at **50% width and height** through
native `Sail.LoadScale`. Existing saved sizes use the native restoration path.

## Shape and movement

The shared [mesh fitter][fitting] scales each baked cut and adjusts its head to
the stay slope. The source cut has a 20° head. The [installation
geometry][installation] limits the fitted rise to **0–30°** above the plane
perpendicular to the forward mast. This gives an interior head-to-luff angle of
**90–120°**. The cut must retain positive luff and leech lengths. The luff
follows the forward mast's axis, including on raked masts.

[Authored animation][animation] supplies the sail's sheeting and reefing shapes.
The rig interpolates baked sheet poses and reef sequences for tight and eased
sheets, then adapts the surface to the fitted width and head slope. Sheet ease
comes from the current hinge angle relative to its permitted travel. Apparent
wind selects the tack with a deadband and a smoothed transition between sides.

The sampler precomputes the difference between the authored middle sheet pose
and the average of the two extremes. That correction fades out over the first
25% of reefing. Changing trim alone reuses the reef surfaces. With deployment,
ease and tack blend unchanged, the rig can reuse the whole authored pose and
still update flutter and rope attachments each frame.

The runtime updates the visible mesh directly. The builder adds a disabled
`Cloth` component for native sizing and color references and omits `WindCloth`.
Visual flutter is layered over the authored surface without moving the corner
rope attachments or wind center. A separate sample mesh and collider support
native wind shielding.

### Placement and coexistence

The [stay resolver][resolver] reads the ends of an active staysail-only mount
and matches each end to a fitted, upright mast shaft. A stay ending on deck or
on a bowsprit fails this test. Lower and upper sections linked by fitted mast
requirements count as one physical mast. The ends must land on different masts
and span at least 25 cm perpendicular to the forward shaft. The stay, its
supporting parts, and their explicit prerequisites are protected while the sail
is fitted. An unselected topmast is not a prerequisite merely because it
references a base mast. [Fitted mast sections](Boats#fitted-mast-sections)

[Fitting][installation] reserves 15 cm below the forward stay attachment and 15
cm ahead of the aft attachment. The luff can extend down to the bottom of the
lowest connected forward section. Boat-specific
[stay configuration](Fishermans-Stay#fitting-conditions) adds shipyard options.
For example, [Sh'ba's fittings][shba] include both a foremast-to-mainmast stay
and a topmast-to-topmast variant.

Square sails can share any connected section of the forward physical mast. For
other sails with a luff on that mast, the shipyard projects both fitted luffs
onto the mast axis. Even touching endpoints count as overlap. This applies to
installed and pending sails in either fitting order, including two Fisherman's
Staysails on different stays and a Flying Sail mounted on the forward mast. With
separated luffs, a gaff or sprit can cross the staysail cloth. An ordinary jib
on its own stay is outside this shared-mast test. [Luff compatibility][luff]

## Physics and reefing

Each cut exports an authored `WindCenter` position and orientation. Fitting
scales and adjusts the marker position to the stay slope while retaining its
authored axes. The sensor sits beneath the sail's resize hierarchy, so resizing
and live hinge rotation carry it with the sail. Its local pose stays fixed
through sheeting animation, reefing, tacking, and flutter; it is not recomputed
from animated corners. The [force-direction patch][patches] faces the sensor's
normal toward apparent wind while native Sailwind calculates force magnitude.

Reefing gathers the authored panel upward toward its head. Every positive
`currentUnroll` uses the animated panel, including partial reefing. At zero
deployment, the [authored furled bundle][reefing] is drawn along the physical
stay over the fitted sail span. The donor's reef animation is not sampled or
played at runtime.

The halyard runs to a guide on the forward face of the aft shaft, one shaft
radius above the stay attachment, capped at masthead height. From there it runs
to the sail's peak, which follows the authored sheet pose. Native rope rendering
uses separate attachment transforms. When fully furled, the sheet and halyard
attachments meet the aft end of the bundle. [Halyard routing][rigging]

A custom Fisherman's Stay owns its allocated controls. On a qualifying stay
without a mount-owned allocator, the [fitted sail][controls] registers its own
sheet and reef controls, requesting native positions from the stay mount. The
forward and aft supports supply the sheet and halyard placement context,
respectively. The [rig][rig] supplies the neutral fitted width projected along
boat-local Z so
[sheet fallbacks](How-winches-are-placed#fitted-span-and-fallback-eligibility)
remain aft of the fitted span. Resizing can invalidate a placement; live trim,
reefing, and billow do not change the span. While fitted geometry is
unavailable, authored sheet fallbacks are deferred.

## Assets and ownership

Editable cuts live in `assets/staysails/fishermans_staysail_mka.blend`,
`fishermans_staysail_mkb.blend`, and `fishermans_staysail_mkc.blend`. The [cut
catalog][authoring] maps these files to mesh resource names and lists the
animation sample frames. Blender X points aft and Z points up; the base panel
lies at Y = 0. Edit the existing Blender assets to change their shapes.

The
[shared grid extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/sail_grid.py)
validates the 24 × 32 quad grid, applied object transforms, and seam-free
`ClothUV` layer. Animation samples must retain the same topology. It evaluates
the authored simulation sequentially to export sheet poses at frames 60, 90 and
120 and seven samples for each reef sequence. The [staysail
extractor][extractor] checks that the first reef pose agrees with the
corresponding sheet pose at all four corners. The
[grid validator](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/validators/grid_validator.py)
checks the corner indices and requires 825 vertices in every pose. The
[serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/staysail/staysail_serializer.py)
writes the corner indices, foot measurements and reef fractions. The [rig][rig]
uses the baked UVs when fitting the panel.

Each asset must also contain a `WindCenter` Empty with a finite transform and
unit scale, without a parent, animation, or constraints. Its position and
orientation are exported with the mesh and animation data. This marker is the
authoring control for the native wind sensor.

From the repository root, bake one edited cut and check its generated data with:

```sh
./mss assets bake staysail --cut A
./mss assets bake staysail --cut A --check
```

Use `B` or `C` for the other cuts. Each produces a binary mesh and a PNG. Use
`./mss bake staysail_struck` for changes to the shared
`fishermans_staysail-struck.blend`. The
[bundle owner](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailBundle.cs)
loads one mesh and texture per prefab directory. The [renderer][reefing] aligns
the roll with the fitted head and scales its local Z axis to span the two
endpoints.

The [prefab builder][prefab] owns its template meshes beneath an inactive
container. Each fitted instance owns its fitted cloth and shadow mesh copies and
destroys them when removed. Animation updates vertices without replacing
topology or rewriting bind poses.

New sails start at palette **11**. The deployed cloth and bundle use separate
canvas textures with the same dye color. See
[material handling](Sail-definitions-and-assets#shared-settings-and-struck-sails)
for Shipyard Expansion compatibility.

## Implementation reference

- [Shared rig: fitting, wind sensor, animation, and rendering][rig]
- [Tack selection][fixed-head] and [visual flutter][flutter]
- [Native integration: fitting, force direction, scaling, and
  registration][patches]
- [Canvas and recoloring][appearance]
- [Fisherman's Flying Sails](Fishermans-Flying-Sails) for the deck-hoisted
  family

[mk-a]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Configuration/FishermansStaysailMkA.sail.json
[mk-b]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Configuration/FishermansStaysailMkB.sail.json
[mk-c]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Configuration/FishermansStaysailMkC.sail.json
[authoring]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/staysails/FishermansStaysail.bake.yaml
[extractor]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/staysail/staysail_extractor.py
[fitting]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailMeshFitting.cs
[animation]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailAnimation.cs
[installation]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailInstallationGeometry.cs
[luff]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastLuffCompatibility.cs
[reefing]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailReefing.cs
[prefab]:
  https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/FishermansStaysail/Internal/FishermansStaysailPrefab.cs
[rig]:
  https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/FishermansStaysail/Internal/FishermansStaysailRig.cs
[fixed-head]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailFixedHead.cs
[flutter]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailFlutter.cs
[appearance]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailAppearance.cs
[patches]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/StaysailSailwindPatches.cs
[resolver]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/Rigging/InterMastStay.cs
[shba]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/FishermansStay/Configuration/Boats/ShBaStays.cs
[rigging]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Internal/FishermansStaysailRigging.cs
[controls]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/FittedStayControls.cs
