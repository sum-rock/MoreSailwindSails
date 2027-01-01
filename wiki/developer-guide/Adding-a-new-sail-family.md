# Adding a new sail family

Start with one complete cut. This guide follows [Spencer Mk.A](Spencer) from the
Blender scene to an installed sail. It uses a physical mast, two sheets, a reef
line and a separate roll when struck. The sections below also cover center
sheets, stays and sails that disappear when lowered.

This guide covers 0.6.0 at
[revision `152fc3c`](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/MoreSailwindSails.csproj).
Use the linked code as the source of truth for each example. For a shape change
that keeps the same fitting, animation and controls, follow
[adding a cut](Sail-definitions-and-assets#trace-a-cut-from-blender-to-the-shipyard).

| Task              | Start here                                                                                                                                                                                                                                           |
| ----------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Author the scene  | [Meshes and texture coordinates](Adding-a-new-sail-family#1-build-the-blender-scene) · [Animation](Adding-a-new-sail-family#2-author-the-animation)                                                                                                  |
| Export assets     | [Bake manifest](Adding-a-new-sail-family#3-define-the-bake-manifest) · [Baker](Adding-a-new-sail-family#4-implement-the-asset-baker)                                                                                                                 |
| Define the family | [Module and YAML](Adding-a-new-sail-family#5-lay-out-the-module-and-runtime-definitions) · [Registration](Adding-a-new-sail-family#6-decode-resources-and-register-the-family)                                                                       |
| Implement the rig | [Mast fitting and controls](Adding-a-new-sail-family#7-fit-the-rig-and-connect-controls) · [Rope caching](Adding-a-new-sail-family#8-cache-rope-routes) · [Animation and physics](Adding-a-new-sail-family#9-animate-apply-force-and-release-assets) |
| Check the result  | [Automated checks](Adding-a-new-sail-family#10-cover-the-implementation-with-automated-checks)                                                                                                                                                       |

## 1. Build the Blender scene

Create a directory under `assets/` for the family. Start with a deployed
`.blend` for cut A. Add a second `.blend` if the struck sail has its own model.
Use the
[Spencer sources](https://github.com/sum-rock/MoreSailwindSails/tree/f95bfb0bb48e051993e63ced37f33e28282e430f/assets/spencer)
and
[extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/spencer_extractor.py)
together. Use the manifest to map stable roles to Blender names. Check the
family's definition validator for the required roles before renaming scene
objects.

### Meshes, frames and attachment points

| Define in Blender             | What the implementation needs                                                                                                                                                                             |
| ----------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Rest cloth for each panel     | Surface area, winding, normals, triangles, UVs, corner indexes and the edges that must stay pinned. Keep the vertex count, order and faces identical across poses of a panel.                             |
| Reference mast and rig origin | Mast axis and radius, throat and tack heights, pivot offset, positive directions and units. Keep the reference mast out of the rendered hardware.                                                         |
| Moving hardware               | Separate rigid groups for parts that move independently, such as a boom, gaff, swivel, blocks or rings. Give each its own pivot and rest transform.                                                       |
| Fixed and sliding fittings    | Separate mast collars, pinrails, hoops and deck fittings from swinging parts. Record the radius, height and reference frame needed to fit each one.                                                       |
| Lines                         | Mark sheet and reef attachments, guide eyes, pins and sheaves. For authored curves, identify each point's supporting object or cloth vertex, route order, diameter, material and whether the line closes. |
| Wind sensor                   | Define where force acts and how to orient the sensor for each active panel combination. Decide which poses the baker samples and which axes the rig computes.                                             |
| Struck state                  | Define the final animated pose, visible bundle, lashings, stowed hardware and parked rope endpoints. If the sail disappears, define which lines remain visible and where they end.                        |

Use one documented frame for each group. For example, Spencer measures its
standing hardware from the shaft, moving cloth from the swivel and deck fittings
from the deck plane. The
[mesh helper](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/mesh.py)
converts Blender Z-up to Unity Y-up, reverses winding and transforms normals.
Apply that conversion once. Store attachment points in the same frame as the
part that will carry them.

For a concrete topology, Spencer has **17 columns × 16 rows of vertices**. The
throat, peak, tack and clew are vertices 0, 16, 255 and 271. The
[shaft and cloth geometry](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerGeometry.cs)
and the
[struck extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/spencer_struck_extractor.py)
use those same indexes. The manifest specifies **16 × 15 quads**. The extractor
derives the four corner indices from that grid. If the grid changes, check the
definition and serializer validators, reader, interpolator and collision
geometry together.

### Materials and texture coordinates

- Give the cloth a canvas material with a connected surface shader and a usable
  Base Color. The
  [canvas baker](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/canvas.py)
  samples that color relative to the base cloth so the PNG retains weave, seams
  and patches when the player changes dye.
- Define panel coordinates for animation and separate texture coordinates when
  needed. Spencer uses `ClothUV` for flutter weights and projects
  [canvas UVs](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/canvas.py)
  from the rest mesh. A per-vertex UV array can hold only one coordinate per
  vertex. Keep the layout continuous wherever the extractor expects it.
- Map every hardware submesh to a material the C# reader recognizes. For a baked
  palette, list the Blender material names and provide the Principled BSDF
  inputs read by `mesh.finish`. Keep metal, wood and cord separate from the
  fabric that takes dye.
- Give the roll its own texture layout. For overlapping folds, the
  [Spencer roll baker](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/struck_canvas.py)
  bakes a flat strip using the same `Canvas layout` bounds as the folded mesh.

## 2. Author the animation

Decide what each control moves before choosing frames. Sample the **evaluated**
scene, including constraints and simulated cloth. Preserve the rest mesh for
area and clearance. Advance simulations in frame order from their starting frame
even when exporting only a few samples.

| Motion                         | What to author                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| ------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Reefing a loose-footed sail    | A fully set pose, intermediate poses and the final gathered shape. Animate the moving clew, tack, hanks and any spar that travels with the cloth. [Spencer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/spencer/Spencer.bake.yaml) keeps its gaff raised. [Spritsails](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/loose_foot_spritsail/LooseFootedSpritsail.bake.yaml) move the sprit.                                                                                                                     |
| Reefing panels in stages       | Give each stage a name, frames and fraction range. [Gaffs](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/topsail_gaff/TopsailGaff.bake.yaml) gather the optional ringtail first, then the topsail and main. Include the matching spar poses, visibility boundaries and any holds between stages.                                                                                                                                                                                                                                                                     |
| Changing cloth shape with trim | Author a `sheet` channel from tight to eased. If striking changes with trim, also author `reefIn` and `reefOut` from set to struck at those two extremes. Match the first reef corners to the corresponding sheet pose. [Staysails](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/staysails/FishermansStaysail.bake.yaml) use three sheet and seven samples per reef channel. The [Flying Sail](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/flying_sail/FishermansFlyingSail.bake.yaml) uses six per channel. |
| Trimming by hinge alone        | Let the runtime hinge rotate the rig. A Spencer needs only the reef channel. Baking the hinge turn into the cloth as well would turn it twice.                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| Billow, flutter and flap sound | Define pinned edges, free edges and panel coordinates. The [shared flutter utilities](https://github.com/sum-rock/MoreSailwindSails/tree/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Flutter) respond to live wind and shadowing. These effects need no Blender animation track.                                                                                                                                                                                                                                                                                                                             |

The
[channel parser](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/animation.py)
accepts ordered positive frame numbers. Fractions must increase from 0 to 1
across the channel. For reefing, 0 means fully set and 1 means fully taken in.
Runtime deployment runs the opposite way, so `reef = 1 - currentUnroll`. With
only two fraction endpoints the parser interpolates by frame number. For a
deliberate hold, give the same pose two distinct fractions where the family
permits repeated frames. Spritsail Mk.D uses frame 150 at 0.20 and 0.25. Gaff
stages require unique frames.

### Worked example of a reef stroke

In `spencer-mkA.blend`, animate `Sail.anim` relative to `Spencer Controls`. Its
`Reef` property must agree with the manifest at each sample. The
[extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/spencer_extractor.py)
checks the four animated corners against their controls within 1 cm.

| Frame | Reef fraction | What the bake uses                                                                           |
| ----- | ------------- | -------------------------------------------------------------------------------------------- |
| 588   | 0             | Set vertices, eight hank positions and `WindCenter.anim`                                     |
| 636   | 0.5           | Half-reefed vertices, hanks and wind center                                                  |
| 684   | 1             | The extractor checks the pose. The separate struck source supplies the final grid and hanks. |

In `spencer-struck.blend`, **Reef target** is the grid the animated panel
approaches. **Canvas roll** is the detailed visible replacement. The
[struck reader](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerStruck.cs)
expects both, plus ties and eight hank positions. This explains why the deployed
binary contains only two poses. The final grid must still meet the raised gaff.

For a fixed sensor, use the
[grid extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/sail_grid.py)
as a reference for a static, unparented, unconstrained unit-scale `WindCenter`
Empty. A topsail can require `WindCenterMain` and a ringtail can also require
`WindCenterMainTop`. Spencer instead samples positions during reefing and
defines orientation in the rig.

## 3. Define the bake manifest

Copy
[the version 3 template](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/example.bake.yaml)
into `assets/<folder>/<Family>.bake.yaml`. It starts with a Flying Sail grid.
Use the
[complete Spencer manifest](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/spencer/Spencer.bake.yaml)
for the moving swivel and struck target. Here is an excerpt showing how the
animated object, its rest mesh and a measured dimension fit together.

```yaml
version: 3
family: Spencer
kind: spencer

defaults:
  cloth:
    main:
      object: Sail.anim
      rest: Sail
      animationOrigin: swivel
      grid:
        - 16
        - 15
  animation:
    reef:
      frames:
        - 588
        - 636
        - 684
  resources:
    - kind: object
      role: swivel
      name: Spencer Controls
      type: EMPTY
    - kind: measurement
      role: sheaveRadius
      source: sheave
      attribute: dimensions
      axis: y
      factor: 0.5

cuts:
  A:
    source: spencer-mkA.blend
    asset: SpencerMkABakedAsset
```

The excerpt omits required entries, including the `sheave` object, materials,
canvas dimensions and other rigging. Work from the full file. Keep shared
settings in `defaults`, name a `variant` on cuts that need one and override only
the fields that differ. The [merge rules](Asset-pipeline#define-the-inputs)
explain why overriding one resource preserves its other fields while replacing a
frame list discards all inherited samples.

Give `family` the name of the C# module directory, keep cut A as the default,
and give every cut its own local source and unique asset stem. For a shared
roll, declare a separate top-level `struck` entry with its own source, asset,
cloth, canvas, materials and resources. It has no animation. If the deployed
command is `spencer`, the static command is `spencer_struck`.

## 4. Implement the asset baker

**First check whether you can reuse a kind.** If an existing extractor can read
the new scene and the matching serializer produces all the sections your C#
reader needs, reuse that `kind`. Set a unique `command` on the new family so
both families can expose cut A. For example, `kind: staysail` and
`command: another_stay` reuse the grid implementation and expose
`./mss bake another_stay`. The
[shared-kind test](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/PythonChecks/test_bake_catalog.py)
covers both deployed and struck command resolution. Continue with runtime
registration even if the bake needs no new Python.

For a new kind, work backwards from the fields your C# reader needs. Keep the
[asset model](Asset-pipeline#the-asset-model) as the interface between the two
Python environments.

1. **Define the extraction contract.** Under
   `tools/assets/extraction/families/<package>/` add a `validation.py` with a
   `Validator(DefinitionValidator)` class implementing `validated()`. Check the
   required scene roles, panel layout and channels without importing Blender.
   See
   [Spencer's definition validator](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/validation.py).
2. **Register the extractor.** In
   [ExtractorFactory.families](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/extractor_factory.py)
   map the kind to the package and class name. The factory imports
   `<package>_extractor.py`. Inherit from
   [BaseExtractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/base_extractor.py),
   override `collect_cloth()`, `collect_hardware()` or `collect()` as needed,
   and use `super().collect()` for the common assembly pass. The inherited
   `extract()` packages the result as an `Asset`. Check live modifiers, topology
   and attachment alignment while Blender can evaluate them.
3. **Supply the PNG.** The
   [Blender entry point](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/extract.py)
   uses the grid exporter for an animated main grid with top-level `UV`. Other
   deployed extractors provide `CanvasUV` and a family `canvas.py` with
   `export(definition, uv, path)`. Use `struck_canvas.py` with
   `export(definition, path)` for a static assembly.
4. **Register the serializer.** Under
   `tools/assets/serializer/families/<package>/` implement a
   [BaseSerializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/base_serializer.py)
   subclass, set its `kind` and add it to
   [SerializerFactory.serializers](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/serializer_factory.py).
   In `encode(self, writer)` use `self.asset` to emit the exact names, types and
   counts the reader uses. For example, the
   [Spencer serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/spencer/spencer_serializer.py)
   writes `reef` and `ReefPoses.0.Hanks`. The base class finishes the binary.
5. **Register runtime checks.** Implement each check as a
   [BaseValidator](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/validators/base_validator.py)
   subclass. In `validated()` inspect `self.asset` and raise `ValueError` with
   the affected role on failure. Extend `BaseSerializer.validator_types` with
   the shared and family validator classes. See
   [Spencer's deployed and struck validators](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/spencer/validators/spencer_validator.py)
   and the [validation loop](Asset-pipeline#validate-and-serialize).
6. **Match wire IDs.** Give a new format the same unused numeric ID in
   [Python KINDS](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/writer/format.py)
   and
   [C# BakeKind](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/src/Utils/BakedMeshResource.cs).
   Keep existing IDs stable and leave retired ID 6 unused. For a separate struck
   model, register `<kind>_struck` in both factories and both ID mappings. Put
   its `<package>_struck_extractor.py` and struck serializer alongside the
   deployed implementations in their respective family directories.

Bake and compare each output from the repository root. These examples use the
existing Spencer commands. Substitute the new command and add `--cut` for
multi-cut families.

```sh
./mss bake spencer
./mss bake spencer_struck
./mss assets inspect src/Sails/Spencer/Internal/Bakes/SpencerMkABakedAsset.g.mesh
./mss bake spencer --check
./mss bake spencer_struck --check
```

[Inspection](MSS-command#inspect-a-mesh) checks the binary structure. `--check`
reruns extraction and compares both mesh and PNG. Keep the source, manifest and
matching generated files together when submitting changes.

## 5. Lay out the module and runtime definitions

Use
[Spencer](https://github.com/sum-rock/MoreSailwindSails/tree/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Spencer)
as a directory example. Keep patches at the module root, runtime records in
`Configuration/` and implementation in `Internal/`. The
[project](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/MoreSailwindSails.csproj)
embeds the runtime YAML, meshes and PNGs by filename. Use unique names across
families. Keep version 1
[runtime YAML](Sail-definitions-and-assets#runtime-yaml) separate from the
version 3 bake manifest. Rebuild the DLL after editing a definition.

```text
src/Sails/Spencer/
  SpencerSailwindPatches.cs
  Configuration/
    Spencer.family.yaml
    SpencerMkA.sail.yaml
  Internal/
    Bakes/
      SpencerMkABakedAsset.g.mesh
      SpencerMkA.png
      SpencerStruckBakedAsset.g.mesh
      SpencerStruck.png
    SpencerReader.cs
    SpencerStruck.cs
    SpencerPrefab.cs
    SpencerRig.cs
    SpencerGeometry.cs
    SpencerCloth.cs
    SpencerHalyard.cs
    SpencerSheave.cs
```

Keep the reader, geometry and prefab builder in the family. Import
`MoreSailwindSails.Sails.Utils.Resources` for the shared
[resource lifecycle](https://github.com/sum-rock/MoreSailwindSails/tree/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources).
Each builder receives one `SailResources` object per cut. It manages the
template container, canvas, private materials and meshes. The family decides
which geometry the installed rig will need.

### Per cut

Every registered cut needs one
[sail record](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Spencer/Configuration/SpencerMkA.sail.yaml).

```yaml
version: 1
family: Spencer
prefabIndex: 416
displayName: Spencer Mk.A
asset: SpencerMkABakedAsset
texture: SpencerMkA.png
```

Use an unused positive `prefabIndex` for a new cut. **416 belongs to Spencer
Mk.A.** The ID persists in saves. Keep it stable even if the display name or
shipyard order changes. Match the family exactly, omit `.g.mesh` from `asset`
and include `.png` in `texture`. The
[registry](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/SailRegistry.cs)
rejects every record sharing a duplicate ID.

### Per family

Put settings shared by all cuts of a mast sail in `<Family>.family.yaml`. Use
one top-level `version`. When migrating an older layout, move `hardware`,
`sheet` and `halyard` into `rig` and drop the separate rig file and its version.
Keep the cut IDs, names and deployed assets in their `.sail.yaml` files.

Here is the complete
[Spencer family record](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Spencer/Configuration/Spencer.family.yaml).

```yaml
version: 1
family: Spencer
category: gaff
struckAsset: SpencerStruckBakedAsset
struckTexture: SpencerStruck.png
balance:
  priceMultiplier: 1.25
  powerMultiplier: 0.85
  upwindEfficiencyMultiplier: 1.0
  massPerSquareMeter: 40.0
fitting:
  baseHeightMultiplier: 1.0
  maximumSheetAngle: 70
controls:
  initialSheetTrim: 0.2
rig:
  hardware:
    sheetAttachment:
      name: SheetLineAttachment
      parent: ClothBone
    reefAttachment:
      name: ReefLineAttachment
      parent: Gaff
  sheet:
    name: clew tie
    parent: SheetAttachment
  halyard:
    name: Spencer halyard
    material: Reef
    visibility: ReefBound
    anchors:
      - ReefController
      - MastGuide
      - ReefAttachment
      - SheetAttachment
```

- `category` accepts `gaff` or `other`. Choose the shipyard category
  independently of the sheet arrangement.
- Set positive finite balance values. Price and power express totals after
  native category factors. Upwind efficiency scales the donor's value. Installed
  mass uses fitted area. Only spritsails currently accept `badTackMultiplier`.
- Set a positive base height multiplier and a maximum sheet angle of 1–90
  degrees. Optional paired-sheet trim ranges from 0 to 1. A value of 0.2 starts
  both controllers at length 0.8.
- This loader requires a struck mesh and PNG. For a stay-mounted bundle without
  mast balance settings, see
  [StruckDefinition](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/StruckDefinition.cs)
  and the
  [staysail bundle builder](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/FishermansStaysail/Internal/FishermansStaysailBundle.cs).
  A family with no bundle can follow the Flying Sail registration path without a
  family record.

### Connect the rig to the controls

[FamilyDefinition.Load](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/FamilyDefinition.cs)
validates the family version and shared settings. Load the layout lazily from
the same filename with
[`DefinitionReader.ReadRig<T>`](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/DefinitionReader.cs).
The first read uses `FamilyRig<object>` for shared settings. The second reads
the full document as `FamilyRig<T>` and returns its required `rig` section.
Choose `T` to match how the sheet works. When adding a field, declare it on the
corresponding C# type and use its camelCase name in YAML. Mark mandatory fields
`required` and check domain rules in the layout or family validator.

**Paired sheets.** Register the family filename and spar in
[LooseFootedLayout](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/LooseFooted/LooseFootedLayout.cs).
Here `rig.sheet` names the clew attachment used by both controllers. Parent the
sheet attachment to `ClothBone` and the reef attachment to the moving spar.
Spencer uses `Gaff` and the
[spritsail](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/LooseFootedSpritsail/Configuration/LooseFootedSpritsail.family.yaml)
uses `Sprit`. The
[standard halyard](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/Utils/LooseFooted/LooseFootedRopes.cs)
ends at `ReefAttachment`.
[Spencer's halyard](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/Spencer/Internal/SpencerHalyard.cs)
continues around two sheaves to `SheetAttachment`. When adding an anchor, update
both the layout validator and the code that resolves its position.

**Center sheet.** In the
[Topsail Gaff family](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/TopsailGaff/Configuration/TopsailGaff.family.yaml),
`rig.sheet` describes a rope. Write `rig.sheet.anchors` in the order of the
`MainSheet` curve points. The
[Blender exporter](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets/extraction/families/topsail_gaff/rigging.py)
stores each point in the local frame of `Boom` or `SheetBlock`. End the list
with `AngleController`. The
[runtime](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/TopsailGaff/Internal/TopsailGaffRopes.cs)
uses the live winch position for that last point.
[TopsailGaffLayout.Validate](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/TopsailGaff/Internal/TopsailGaffLayout.cs)
expects one anchor per baked point plus that endpoint. After changing the frame
order, rebake each affected cut so its coordinates match the new frames.

## 6. Decode resources and register the family

1. Implement a typed asset reader with
   [BakeReader](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Utils/BakeReader.cs).
   Read each part's vertices, normals, UVs, submesh triangles and materials,
   plus any rest transforms, bounds, markers and animation arrays used by the
   rig. Validate counts, corner indexes, palette labels and agreement between
   deployed and struck attachments.
   [SpencerReader](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerReader.cs)
   uses `ReadShared` for the common roll. For baked parts, derive from
   [`SailMeshPart<TMaterial>`](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources/SailMeshPart.cs)
   and set `Key = (r.Resource, name)` in the reader. Use the section name within
   the bake. Two static parts with the same key share one Unity mesh, even
   across cuts.
2. In
   [SailRegistry](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/SailRegistry.cs),
   declare a `SailFamily<T>` with the prefab builder. Pass the family name when
   loading a full family definition. Add the family-to-kind mapping in
   `Resource`. Add a factory that takes a `BakedMeshResource`, constructs the
   reader and calls `Create()`. Keeping the reader local to the factory lets
   registration release its decoded data. For a full family definition, also
   extend `FamilyDefinition.Validate` to select the new struck kind. Its current
   default selects the spritsail roll.
3. Build the prefab in a
   [family builder](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Spencer/Internal/SpencerPrefab.cs).
   Accept `SailResources resources` as the fourth argument. Return the existing
   prefab when it matches and reject occupied slots. Validate the native sources
   for the controllers, materials and settings the family needs. Follow the
   [shared construction sequence](Sail-definitions-and-assets#sail-prefab-construction).
   Call `SailPrefab.Create` under the inactive parent from
   `resources.CreateContainer` with the cut's saved ID, display name and sheet
   layout. Configure physics before binding the controllers. Load the cut PNG
   with `resources.LoadCanvas` and register each new material with
   `resources.Own`. Assign the category, base scale, area, wind sensor, cloth,
   attachments and collision checker. Call `SailControllers.Validate` before
   enabling the template and publishing it in the directory. On failure, log the
   error and return `null`. The
   [registration scope](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources/SailResources.cs)
   destroys the unfinished container and its pending meshes. Meshes committed by
   earlier cuts remain available.
4. Group
   [Harmony patches](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/SpencerSailwindPatches.cs)
   by target. Register at `PrefabsDirectory.Start` after Shipyard Expansion and
   before All Sails in All Shipyards. Call
   [AddToShipyard](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Definitions/SailFamily.cs)
   at `Shipyard.Awake` and on `ActivateDocuments` as a fallback. It skips
   prefabs already listed.
   [Plugin.Awake](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Plugin.cs)
   applies assembly patches. Review separately installed optional integrations.

### Choose what survives registration

Call `definition.CreateAsset()` in the builder and assign `definition.Runtime`
the data needed for fitting, animation, collision and reefing. If the same
object holds construction inputs, derive it from
[`SailBake<T>`](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources/SailBake.cs)
and put those inputs in `Build`. Registration clears `Build` on success. Spencer
keeps its poses and attachment points, while its finish palette and canvas UVs
live in `Build`.

Choose
[`MeshUsage`](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources/SailMeshPart.cs)
by checking which arrays the rig reads after registration. Unity mesh
readability and the decoded arrays are separate. For example, the
[spritsail](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailPrefab.cs)
keeps the sprit's decoded vertices for fitting even though Unity can discard its
CPU copy of the rendered mesh.

| `MeshUsage`                 | Unity mesh          | Decoded geometry kept for the rig                |
| --------------------------- | ------------------- | ------------------------------------------------ |
| `Readable` (default)        | Readable            | All arrays. Use when later access is uncertain.  |
| `RenderOnly`                | Shared, render only | None. Use for rigid hardware or a finished roll. |
| `RenderWithFittingVertices` | Shared, render only | Vertices for fitting or collision.               |
| `AnimatedCloth`             | Readable            | Vertices, submesh triangles and cloth UVs.       |
| `AnimatedClothWithoutUV`    | Readable            | Vertices and submesh triangles.                  |

For example,
[Spencer Mk.A](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Spencer/Internal/SpencerPrefab.cs)
uses separate UVs for drawing the canvas and computing flutter. Its struck roll
moves as a unit.

```csharp
var data = definition.CreateAsset();
definition.Runtime = data;

var clothMesh = resources.GetMesh(
    name: "Spencer cloth",
    part: data.Sail,
    usage: MeshUsage.AnimatedCloth,
    canvasUV: data.CanvasUV
);
var bundle = resources.GetMesh(
    name: "Gathered Spencer",
    part: data.Struck.Sail,
    usage: MeshUsage.RenderOnly
);
```

Finish calculating with construction arrays before returning the prefab.
Registration releases unneeded mesh arrays after each successful cut and keeps
shared material assignments until the family finishes. For generated geometry,
`resources.CreateMesh` gives you a readable mesh. For a shared static mesh,
follow the
[staysail bundle](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/FishermansStaysail/Internal/FishermansStaysailBundle.cs)
and call `resources.GetStaticMesh` with a stable key and a builder that creates
and finishes the mesh only on a cache miss.

## 7. Fit the rig and connect controls

Choose the sheet layout when calling `SailPrefab.Create`. The
[controller builder](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Prefabs/SailControllers.cs)
binds the selected controllers to the sail. The rigging adapter connects them to
winches when the sail is fitted.

| Rig                           | Reuse                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| ----------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Paired sheets on one mast     | [LooseFootedDonor](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/LooseFooted/LooseFootedDonor.cs) configures the two sheets from `SailControllers.Paired`. Spencer uses Brig Jib 110 controllers and Full Gaff 15 for sizing and upwind efficiency. Derive from [LooseFootedRig](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/LooseFooted/LooseFootedRig.cs). |
| Center sheet and reef control | [Topsail Gaff](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/TopsailGaff/Internal/TopsailGaffPrefab.cs) uses `SailControllers.Center` with Full Gaff 15 and the native mast winches.                                                                                                                                                                                                                                               |
| Inter-mast stay               | Resolve [InterMastStay](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Boats/Rigging/InterMastStay.cs). A Fisherman's Stay owns its controls. For another qualifying stay, see [FittedStayControls](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Controls/FittedStayControls.cs). Implement `IFittedSheetSpan` on the sail and call `Attach` with the resolved supports.               |
| Mast with aft support         | Follow [Flying Sail rigging](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailRigging.cs) for guide selection, support lifetime and paired controls.                                                                                                                                                                                                                                |

### Mast fitting

Use the
[shared fitting utilities](https://github.com/sum-rock/MoreSailwindSails/tree/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Fitting)
for mast-mounted families. A boat-specific table cannot describe the currently
fitted shaft, its rake or which upper sections are active.

1. Measure the neutral origin, axis and radius with `MastMeasurement`. Use
   `MastSurface` for the visible diameter at each collar or jaw. Fall back to
   the collider and authored radius when needed. Fit rigid hardware
   independently of cloth width.
2. Resolve upper sections and deck anchors with `MastFittingSections`. Keep
   fixed hardware in the mast frame and rotating hardware in the hinge frame.
   Set the connected anchor in the rigidbody's local frame. See
   [SpencerRig.Refresh](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerRig.cs).
3. Use `MastSailFitting` for preview and scaling. Report the full scaled rise
   above the throat, including support hardware. Wire the concrete rig into
   [MastLuffCompatibility](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Fitting/MastLuffCompatibility.cs)
   for rise and any square-sail sharing rules. The
   [shared patches](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Fitting/MastFittingSailwindPatches.cs)
   use this information for movement, height and overlap.
4. Sweep the deployed shape including projecting spars and panels. Refit after
   parent, size, height, shaft or support changes. Preserve saved clearance
   limits. For a loose-footed rig implement `Family`, `Layout`, `TopsailRise`,
   `CanRoute`, `Refresh`, `RefreshPose` and `SyncColor`. Override
   `CreateHalyard` for a different line path.

### Winch ownership

Use
[LooseFootedRigging](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/LooseFooted/LooseFootedRigging.cs)
for paired mast controls. For a custom adapter, follow the
[consumer contract](Controls#consumer-contract-and-ownership). Supply the owner,
boat, required supports, native source policy, controllers and neutral fitted
width projected onto boat-local Z through
[SailControlGeometry](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Controls/SailControlGeometry.cs).
Live trim, billow and reefing must leave that span unchanged.

Keep the physical mast's native arrays intact. Let the allocator reserve both
sheets together and place the halyard independently. Hide unavailable routes,
release inactive requests and dispose of owned clones and detached controllers
on removal. Add a [boat profile](Boats#optional-boat-registration) only for
boat-specific fittings or fallbacks.

## 8. Cache rope routes

Create lines and bind their anchors once per live rig. Rebuilding a tube for
every piece of standing rigging on every frame repeats work even when only the
boat moved. Use
[RoutedRope](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Ropes/RoutedRope.cs)
for custom lines so flat and tubular rendering follow `Settings.clothRopes`.

**Local details.** For a pendant, hoop or support whose points share a parent
frame, set the material, width, point count and loop flag before `AttachLocal`.
Retain the returned rope. Here is a two-point open route.

```csharp
// Once, after creating the LineRenderer on the live rig.
line.positionCount = 2;
line.loop = false;
support = RoutedRope.AttachLocal(line: line);
```

```csharp
// During refresh, supply points in the line's own frame.
support.Local.SetPosition(index: 0, position: eyeLocal);
support.Local.SetPosition(index: 1, position: pinLocal);
support.Local.Visible = showSupport;
support.RefreshLocal();
```

Use `SetPosition` so
[LocalRopeRoute](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Ropes/LocalRopeRoute.cs)
can detect changes. Writing into `Points` directly bypasses that check. A
changed point or diameter invalidates the posed tube. Hiding a line, switching
renderers or moving the whole boat can reuse it. Call `RefreshLocal` even when
no fitting moved so graphics changes take effect. The
[spritsail fittings](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailFittings.cs)
separate pose changes from this inexpensive refresh.

**Live world routes.** For a line from a boat winch through a guide to a
swinging spar, use `RoutedRope.Attach` on a world-space line.
[BoundRope](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Ropes/BoundRope.cs)
resolves named anchors to position functions once and samples them on `Draw`.
For a custom path around a sheave, reuse a point buffer as in
[SpencerHalyard](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerHalyard.cs).
Update visibility when winches, guides or panels disappear. World routes reuse
buffers but still need new geometry when their endpoints move.

## 9. Animate, apply force and release assets

For a `LooseFootedRig`, serialize references that must survive prefab cloning.
In `Awake`, call `Initialize()` and retrieve the registered cut through
[`SailFamily.Runtime`](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Definitions/SailFamily.cs).
For example,
[SpencerRig](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerRig.cs)
calls `SailRegistry.Spencers.Runtime(prefabIndex: Sail.prefabIndex)`. Treat the
shared data as immutable. Create private cloth and rope buffers without decoding
the bake again. If fitting changes vertex positions, copy those positions first
as in
[`FittingCopy`](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/FishermansStaysail/Internal/FishermansStaysailMeshData.cs).

Mark fitting dirty on enable. In `LateUpdate`, refresh the fit and controls
before posing the sail, updating fittings and drawing lines. Physics can run
before the visual update, so keep `RefreshPose` safe to call from
`PrepareSailing` as well. Use `UpdateBodyMotion` when connecting to the ship so
the sail follows its rigidbody mode and velocity. Call `Release()` alongside
family-specific cleanup in `OnDestroy`.

- **Pose.** Interpolate the baked vertices and rigid transforms into instance
  buffers. Move the sheet, reef attachments and sensor from that pose. At the
  struck boundary switch the cloth, hardware, lines and sound together. Keep the
  transition consistent with the family's force cutoff.
- **Render.** Clone the dynamic cloth mesh once per instance. Reuse vertex
  arrays, update normals and bounds, and keep tied points pinned. Use
  `SailBillow`, `SailFlutter`, `TopsailFlutter` where applicable and
  `SailFlutterAudio`.
  [SpencerCloth](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Spencer/Internal/SpencerCloth.cs)
  keeps visual offsets separate from the physical pose.
- **Color.** Apply the cut PNG with
  [SailTexture](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/SailTexture.cs).
  Use
  [StruckTextures](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/StruckTextures.cs)
  for a shared roll. Preserve per-sail dye through recoloring and save loading.
  Check
  [Shipyard Expansion texture handling](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Compatibility/ShipyardExpansionTexturesPatch.cs)
  and
  [SailInfo names](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Compatibility/SailInfoNamesPatch.cs)
  for concrete type checks.
- **Physics.**
  [FamilySailRig patches](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/FamilySailwindPatches.cs)
  cover fitted area, scaled height, price, installed mass and sheet travel.
  Implement the family's power adjustment separately. If projected area controls
  reef power, account for native deployment once. For example, Spencer divides
  remaining area fraction by positive deployment and returns zero when struck.
  The
  [loose-footed patches](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/LooseFooted/LooseFootedSailwindPatches.cs)
  refresh force before physics and use `PrepareSailing` to clear stale force
  while fitting, closed or missing sheets.
- **Lifetime.** Destroy only the rig's private meshes and recolored materials
  when removing a sail. The
  [directory owner](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources/SailResourceOwner.cs)
  releases registered meshes at teardown. The
  [template container](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/src/Sails/Utils/Resources/SailCanvas.cs)
  owns the cut canvas and its private materials. Leave borrowed donor assets
  intact. Silence flutter and hide controls on disable. Each routed rope
  releases its own tube mesh.

## 10. Cover the implementation with automated checks

| Suite                                                                                                                                                | Cases to add                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| ---------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| [Python and Blender](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/PythonChecks/test_spencer.py) | Resolve every cut, compare mesh and PNG output, check pose topology, markers and struck alignment. Exercise invalid manifests and stale outputs.                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| [GeometryChecks](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/GeometryChecks/SpencerChecks.cs)  | Check fitted dimensions, clearance, reef boundaries, area, wind center, pinned points and rope paths. Include new pure geometry dependencies in the [test project](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/GeometryChecks/GeometryChecks.csproj).                                                                                                                                                                                                                                                                                                             |
| [AssemblyChecks](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/AssemblyChecks/SpencerChecks.cs)  | Verify registration, donor references, controller wiring, force hooks and cleanup. Include the family in [definition checks](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/AssemblyChecks/Shared/DefinitionChecks.cs), [mesh coverage](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/AssemblyChecks/Shared/BakedMeshChecks.cs) and applicable [balance checks](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/AssemblyChecks/Shared/FamilyBalanceChecks.cs). |

Add the family to
[SailPrefabChecks](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/tests/AssemblyChecks/Shared/SailPrefabChecks.cs).
Cover its sheet layout, local rope endpoints and validation before activation.
If a native controller gains a serialized object reference, decide where that
reference should point on the new rig before updating the expected fields.

Test the serializer with a hand-built `Asset` before launching Blender. The
[serializer tests](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tests/PythonChecks/test_asset_serializer.py)
cover registration order, early failure and operation without YAML or Blender.
Then check the actual scene and both output files.

Extend
[MeshLifecycleChecks](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/GeometryChecks/Utils/MeshLifecycleChecks.cs)
with a real cut. Exercise fitting or reefing after construction inputs are
released. Check that shared parts survive a later cut's failure and that
teardown releases each owned mesh once. In
[DefinitionChecks](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/AssemblyChecks/Shared/DefinitionChecks.cs),
test missing rig data, invalid parents and incorrect anchor order. Check that
errors identify the family file and failing field. Verify the builder uses the
shared resource methods and the rig never calls `CreateAsset()`.

Call the new checks from the
[geometry](https://github.com/sum-rock/MoreSailwindSails/blob/f95bfb0bb48e051993e63ced37f33e28282e430f/tests/GeometryChecks/Program.cs)
and
[assembly](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/tests/AssemblyChecks/Program.cs)
entry points. Run the
[Release build and both suites](Building-and-contributing#build-and-check-the-plugin)
in the pinned shell, plus the Python checks for baker changes.
