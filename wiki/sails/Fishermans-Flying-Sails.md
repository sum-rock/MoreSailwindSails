# Fisherman's Flying Sails

The Fisherman's Flying Sail is a four-corner trapezoid hoisted from the deck on
a physical mast, with an aft mast supplying support. It appears in the
shipyard's **Other** category and uses the physical mast's native sail slot.

This page covers **0.6.0**. The linked code is the source of truth.

## Prefab ID and fitting

| Identity             | Value                   |
| -------------------- | ----------------------- |
| Prefab sail ID       | **400**                 |
| Controller source ID | **110**                 |
| Display name         | Fisherman's Flying Sail |
| Category             | `SailCategory.other`    |

The [builder][prefab] registers the sail at `PrefabsDirectory.sails[400]` and
sets `Sail.prefabIndex` to 400. This is a saved sail identity, separate from
boat mast indexes. Registration rejects an occupied destination and runs after
optional Shipyard Expansion setup and before All Sails in All Shipyards caches
its inventory.

The [builder][prefab] clones the paired sheet and reef controllers from Brig Jib
**110** onto a [new sail](Sail-definitions-and-assets#sail-prefab-construction).
The [rig][rig] sets both closest angles to 0° so hauling either sheet reaches
the authored sheeted-in pose. The sail carries both halyard guides, so it can
fit a mast without native reef guides.

Select an active physical mast that accepts **Other** sails. Stay mounts and
square-only mounts are ineligible. The [rigging resolver][rigging] uses the
[fitted mast hierarchy](Boats#fitted-mast-sections) to group sections by their
supporting base, then selects the nearest distinct shaft aft of the selected
one. It compares fore-and-aft positions at a common boat-local height so rake
cannot turn a topmast into an aft support. The highest connected section on each
shaft supplies its masthead guide directly from the section transform. For
example, on a three-masted boat a sail on the foremast uses the mainmast while a
sail on the mizzen has no mast aft. The saved mount remains the selected
section. This works without a boat catalog entry or a preconfigured mast pair.
[Mast selection][selection]

Native fitting and collision checks still apply. Square sails can share the
forward physical mast, including a connected topmast. A Fisherman's Staysail
sharing its luff mast must have a separate luff interval. [Square-sail
fitting][square] ·
[Staysail fitting](Fishermans-Staysails#placement-and-coexistence)

## Shape and movement

At the default size, width `W` is **one third of donor 110's install height**.
The luff is `2 × W`, the head rises 20° aft, and the foot falls 20° aft, giving
an aft edge approximately `2.728 × W` long. New selections start at 100% native
scale; saved sizes are restored normally.

The luff pivot sits **0.4572 m (18 inches)** aft of the mast surface. Two ties
connect the animated throat and tack to the mast surface at each corner's
projected height. Neutral collision strips sweep around that pivot during
fitting. [Mast frame][frame] · [Luff ties][ties]

The rig poses a 24 × 32 quad panel from baked Blender animation. For each sheet
sample it measures the change in throat-to-peak heading from the first pose.
Those angles map hinge rotation to sheet ease on either tack. The final sample
sets maximum trim travel (about **46.2°** to either side in the current bake).
Tighter collision limits still apply. Apparent wind selects the tack. The rig
applies the baked rotation once, then adds visual flutter after locating the
rope attachments on the posed corners. The same flutter response drives the
sail's flap audio. [Animation sampler][animation] · [Rig][rig]

## Physics and hoisting

The authored `WindCenter` supplies the sensor's position and orientation under
the resize hierarchy. It follows fitting scale and hinge rotation while the
cloth animates independently. The force-direction patch uses the sensor normal
facing apparent wind. Sailwind calculates the magnitude and uses a separate
nine-point center-plane mesh and collider for wind shielding. The sail body
retains mass `0.1` and angular drag `1`. [Rig][rig] · [Native
integration][patches] · [Prefab][prefab]

At full deployment the sheet angle selects a set pose. As `currentUnroll` falls,
the rig blends the tight-sheet and eased-sheet striking sequences according to
current trim. Raising the sail plays that motion in reverse. Every positive
deployment uses the same animated panel. At zero the panel, corner knots, luff
ties and shared spans disappear. The lower sheets and halyard park at the
forward masthead, while active upper sheets still lead from the aft guide to
their controls. [Rope routes][routes] · [Rigging][rigging]

Flying Sails own cloned controls through the
[shared allocator](Controls#consumer-contract-and-ownership). Native candidates
come from the fitted physical mast's paired sheet arrays and reef array. If no
native position is available, sheets can use the boat's authored fallback pairs
and the halyard can use that fitted mast's physical-base fallback. The aft mast
and both guide sections must remain fitted, but the aft mast does not select the
halyard donor.

After native attachment updates, the [shared handoff][handoff] releases bindings
to managed sail controllers before invoking the [rigging adapters][rigging] to
restore their routes and travel limits. Physical mast arrays retain their native
controls. Owned clones and reservations are released when the sail is disabled
or destroyed.

The [rig][rig] supplies a neutral fitted width projected along boat-local Z for
[sheet fallback eligibility](How-winches-are-placed#fitted-span-and-fallback-eligibility).
Fitting scale and orientation affect that span; live trim, hoisting, and billow
do not.

## Assets and ownership

The editable mesh is [`assets/flying_sail/fishermans_flying_sail.blend`][asset].
The [Flying Sail extractor][extractor] uses the
[shared grid extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/sail_grid.py)
to export the cut's topology, UVs, authored `WindCenter` Empty (unparented,
unanimated, unconstrained, with unit scale) and three evaluated animation
channels. Each channel has six samples spaced 20 frames apart. **Sheet** uses
frames 100–200, **ReefIn** (tight sheets) uses 500–600, and **ReefOut** (eased
sheets) uses 250–350. Both reef channels run from set to struck. The
[serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/flying_sail/flying_sail_serializer.py)
writes the grid channels and rest corners. Frame 100 supplies the prefab surface
as well as the first sheet sample. Preserve the grid's vertex order across all
three sequences so the sampler interpolates corresponding points. [Frame
definitions][authoring]

From the repository root, bake an edited asset and check the generated data
with:

```sh
./mss assets bake flying_sail
./mss assets bake flying_sail --check
```

The
[bake directory](https://github.com/sum-rock/MoreSailwindSails/tree/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/Bakes)
contains `FishermansFlyingSailBakedMesh.g.mesh` and `FishermansFlyingSail.png`.
The
[sail record](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/FishermansFlyingSail/Configuration/FishermansFlyingSail.sail.yaml)
links both to ID 400. All three animation channels belong to this one mesh.
There is no separate struck bake.

The inactive prefab container owns the template sail, wind-shadow and extracted
knot meshes. Each fitted rig animates a private mesh copy and destroys it on
removal. A disabled Cloth and its renderer supply the references native sizing
and recoloring expect. The visible panel uses the native recolored material,
initially palette **11**, with the authored canvas texture. The
[Shipyard Expansion integration](Sail-definitions-and-assets#shared-settings-and-struck-sails)
restores this texture after pattern changes. [Rig][rig] ·
[Appearance][appearance]

Custom sheet routes, shared spans, and fixed ties follow the game's
`Settings.clothRopes` option. [Routed ropes][ropes] use six-sided tubes with a
borrowed native material when enabled, otherwise flat lines. Each rope owns and
releases its reusable tube mesh. Corner knots are extracted once from a private
baked copy of the native knot geometry; the original donor mesh and materials
are retained.

## Implementation reference

- [Animated mesh, flutter, hoisting, and mesh ownership][rig]
- [Mast frame and luff pivot][frame]
- [Native integration: force direction, controls, fitting, and
  registration][patches]
- [Canvas and recoloring][appearance]
- [Corner-knot extraction][knots] and [asset paths][authoring] and
  [grid validation](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/validators/grid_validator.py)
- [Fisherman's Staysails](Fishermans-Staysails) for the stay-mounted family

[prefab]:
  https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailPrefab.cs
[rigging]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailRigging.cs
[asset]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/assets/flying_sail/fishermans_flying_sail.blend
[ropes]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Ropes/RoutedRope.cs
[rig]:
  https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailRig.cs
[frame]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailFrameGeometry.cs
[patches]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/FlyingSailSailwindPatches.cs
[appearance]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailAppearance.cs
[knots]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailKnots.cs
[authoring]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/flying_sail/FishermansFlyingSail.bake.yaml
[handoff]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/ControlsSailwindPatches.cs
[extractor]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/flying_sail/flying_sail_extractor.py
[selection]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailMastInstallationGeometry.cs
[ties]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailLuffTies.cs
[routes]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailSupportLine.cs
[animation]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailAnimation.cs
[square]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastLuffCompatibility.cs
