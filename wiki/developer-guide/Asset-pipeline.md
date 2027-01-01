# Asset pipeline

A bake turns an authored Blender scene into two files the plugin can embed, a
`.g.mesh` binary and a dyeable canvas PNG. Blender evaluates the rig and cloth.
The game reads the resulting geometry and poses, then fits and animates them on
the boat. Changing a scene takes effect after you rebake the affected assets and
rebuild the plugin.

This guide follows MoreSailwindSails **0.6.0** at
[revision `152fc3c`](https://github.com/sum-rock/MoreSailwindSails/tree/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets).
The linked code is the source of truth. For a first bake, follow
[Spencer Mk.A](Asset-pipeline#follow-spencer-mka). For a new rig, see
[Adding a new sail family](Adding-a-new-sail-family).

## Two Python environments

```text
Project Python     CLI → Catalog → Runner
                         │          │
                   YAML manifest    │ start Blender with the selected .blend
                         │          ▼
Blender Python      Catalog → ExtractorFactory → BaseExtractor subclass
                                                 │              │
                                            Asset model    Canvas bake
                                                 │              │
Temporary directory                         asset.json     asset.png
                                                 │              │
Project Python                   Asset → SerializerFactory      │
                                          │                     │
                                   Validators → encode()         │
                                                 │              │
                                               Writer           │
                                                 ▼              ▼
Checked-in resources                          .g.mesh          .png
                                                 └──────┬───────┘
Build                                            Embedded in the DLL
                                                        │
Game                                     C# reader → Unity prefab and rig
```

1. The
   [CLI](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/cli.py)
   asks the
   [catalog](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/catalog.py)
   for available commands and cuts. The
   [runner](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/runner.py)
   resolves the requested cut to a source file, output path and implementation
   kind.
2. The runner opens the source in a separate background Blender process with
   factory settings and automatic script execution disabled. It passes the
   command, cut and temporary output path. The
   [Blender entry point](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/extract.py)
   resolves the same manifest again because the two interpreters have separate
   memory. Only Blender can evaluate the live scene through `bpy`.
3. Blender writes the extracted asset as JSON and bakes the PNG. The runner
   reads both files before the temporary directory is removed. The project
   interpreter selects a serializer and passes it the reconstructed `Asset`. The
   PNG travels separately and goes straight to the output step.
4. The runner writes or compares the two outputs. The
   [project file](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/MoreSailwindSails.csproj)
   embeds the checked-in files during a normal build. That build does not launch
   Blender.

## Define the inputs

The `.blend` supplies the geometry, materials, object transforms, constraints
and animation. The version 3 `.bake.yaml` manifest selects what to extract.
Project Python and Blender use the same
[YAML loader](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets/yaml_config.py)
with `ruamel.yaml`. The plugin reads version 1
[cut and family definitions](Sail-definitions-and-assets#runtime-yaml) from the
DLL with YamlDotNet.

The
[gaff sheet extractor](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets/extraction/families/topsail_gaff/rigging.py)
also reads `rig.sheet.anchors` from
[TopsailGaff.family.yaml](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/TopsailGaff/Configuration/TopsailGaff.family.yaml).
Changing the anchor order changes the coordinate frames used during extraction.
Rebake affected cuts before rebuilding. A balance-only edit needs just a
rebuild.

Copy
[the commented template](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/example.bake.yaml)
beside the scene. The catalog scans `assets/*/*.bake.yaml`, so the template at
the root stays out of discovery. Start with a working manifest for the closest
rig.

| Field     | Meaning                                                                                                                   |
| --------- | ------------------------------------------------------------------------------------------------------------------------- |
| `family`  | C# directory under `src/Sails/`.                                                                                          |
| `kind`    | Key used to select both the extractor and serializer. The serializer determines the MSS2 kind ID.                         |
| `command` | Optional CLI name, defaulting to `kind`. Use a distinct command when another family already uses this kind.               |
| `source`  | Local Blender filename relative to the manifest.                                                                          |
| `asset`   | Unique mesh resource stem. The runner adds `.g.mesh` and removes a trailing `BakedAsset` or `BakedMesh` for the PNG stem. |

The
[manifest loader](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets/extraction/manifest.py)
applies `defaults`, then the selected entry in `variants`, then the cut. Each
family needs cut `A`. Use uppercase alphanumeric keys for additional cuts. Maps
merge by key. Ordinary lists such as frames, stages and anchors replace
inherited lists.

The exception is `resources`. Each layer indexes its entries by the pair
`(kind, role)` before merging. For example, these excerpts from the
[Spencer manifest](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/spencer/Spencer.bake.yaml)
use the same role for two different resources.

```yaml
defaults:
  resources:
    - kind: property
      role: reef
      name: Reef
    - kind: attachment
      role: reef
      name: ReefLineAttachment
      origin: gaff
      type: EMPTY
```

A cut that overrides only the attachment's `name` keeps its inherited origin and
type. The property still names the animated reef control. Repeating the same
pair twice in a single layer is an error.

A top-level `struck` entry describes one static assembly shared across cuts. Its
command and kind append `_struck` to their respective deployed names. Give it
its own scene, materials, panels and canvas settings. If it declares routes,
those routes merge with deployed default routes. Other deployed defaults and
variants do not carry over.

### What the extractor uses

The
[resource factory](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/resource_factory.py)
parses the declarations. The
[manifest validator](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/manifest_validator.py)
checks references before Blender opens. The family definition validator checks
the roles and animation layout required by that implementation.

| Declaration                        | How it contributes to the result                                                                                                        |
| ---------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| `object`, `collection`, `series`   | Resolve individual scene objects, collections and ordered numbered groups. They can serve as references without becoming visible parts. |
| `origin`, `measurement`            | Construct a coordinate frame or read an object's dimension, position or local vertex bound on demand.                                   |
| `hardware`, `attachment`, `sensor` | The base collection pass combines selected objects, transforms attachment points and reads sensor poses in their specified frames.      |
| `motion`                           | The shared animation component samples a rigid transform or rotation about a fixed hinge when the family invokes it.                    |
| `binding`, `pattern`               | Fitting collection uses ordered selectors and name patterns to group hardware, including numbered and vertex-bound parts.               |
| `route`, `fitting`, `spar`         | Identify rope curves and anchors, individual fitting meshes and the optional spar. The family interprets how they move and connect.     |
| `property`                         | Identifies a Blender property or other named setting read by family code.                                                               |

Cloth panels, animation channels, materials and canvas dimensions have their own
manifest sections. A resource declaration alone does not guarantee a binary
section. For instance, `SpencerExtractor` explicitly calls
`measure("sheaveRadius")`, and `SpencerSerializer` writes the resulting float.

## Extract the scene

[ExtractorFactory](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/extractor_factory.py)
selects a family class.
[BaseExtractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/base_extractor.py)
looks up scene resources, checks object types and transforms, records reference
topology, and checks UV layers and materials. Its default `collect()` gathers
cloth, hardware, attachments, sensors and the palette. Subclasses can override
individual steps or coordinate the whole pass.

- The
  [mesh helpers](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/mesh.py)
  evaluate modifiers, triangulate geometry, preserve split normals and UV seams
  where appropriate, and convert Blender Z-up to Unity Y-up. Keep a moving part
  and its attachment points in compatible frames. `relativeTo` changes the
  stored rest transform relative to a parent frame.
- [Animation](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/components.py)
  samples evaluated panels and rigid or hinged motion. Step the simulation
  through intervening frames even when retaining only selected samples. Keep
  vertex order and polygon connectivity stable so the runtime can interpolate
  matching vertices.
- [Fittings](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/fittings.py)
  claims collection members in binding order. The spritsail extractor interprets
  the remaining curves as rope routes. A group that claims the wrong object can
  leave a route unbound.
- The
  [canvas baker](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/canvas.py)
  produces the PNG from the authored shader. The Fisherman grids use their panel
  UVs. Other deployed families supply `CanvasUV`. Struck exporters can bake a
  flat strip when several folds occupy the same texture coordinates.

## The asset model

[asset_model.py](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/asset_model.py)
defines the interface across the process boundary. `BaseExtractor.extract()`
packages the collected results into an `Asset`. The model has no Blender or YAML
dependency.

| Field                          | Contents                                                                                                                                                       |
| ------------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `meshes`                       | Named `MeshPart` records with a rest transform, vertices, normals, UVs, bounds, materials and triangle indices per submesh.                                    |
| `channels`                     | Named `Channel` records with ordered frames, fractions and the strike boundaries for stages before the last stage. Repeated frame numbers can represent holds. |
| `panels`, `sensors`, `corners` | Panel and sensor roles, plus the four main grid corner indices when a grid is declared.                                                                        |
| `data`                         | Remaining results, including measurements, sampled poses, routes, palettes, grid arrays and nested fittings. These keys and shapes still vary by family.       |

The Blender handoff converts vectors and quaternions to lists and writes matrix
**columns** in order. Non-finite numbers fail JSON export. The host uses
`Asset.from_json()` to reconstruct the metadata. The JSON is private transport.
It is neither an editable manifest nor a file distributed with the plugin.

## Validate and serialize

[SerializerFactory](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/serializer_factory.py)
selects a serializer using the resolved kind. The serializer receives the asset
alone. It can run in a Python test without the source scene or manifest.

Each subclass declares its validator classes. For example, the
[deployed gaff serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/topsail_gaff/topsail_gaff_serializer.py)
adds these checks to the shared mesh validator.

```python
validator_types = BaseSerializer.validator_types + (
    AnimationValidator,
    TopsailGaffPartValidator,
    TopsailGaffRingtailValidator,
    ReefPoseValidator,
    SensorValidator,
)
```

[BaseSerializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/base_serializer.py)
constructs a fresh set of validator objects for each asset. Its validation loop
is short.

```python
for validator in self.validators:
    validator.validated()
```

Each validator returns normally on success and raises `ValueError` on failure.
The first failure stops the loop before writer creation. On success the family
serializer's `encode()` maps the asset to the exact section names and types its
C# reader expects.
[ComponentWriter](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/component_writer.py)
encodes recurring records such as parts, matrices and palettes. The
[primitive writer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/writer/writer.py)
packs the sections and returns the binary.

### MSS2 and the C# reader

The
[Python format](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/writer/format.py)
and
[C# resource reader](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/src/Utils/BakedMeshResource.cs)
define the wire contract. All numeric fields are little-endian.

| Region            | Layout                                                                                                                                                                                                                  |
| ----------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 48-byte header    | Four bytes `MSS2`, a 32-byte SHA-256 digest of everything after the digest, then three 32-bit fields for kind ID, total byte length and section count.                                                                  |
| Section directory | Sorted by section name. Each 14-byte prefix stores the name length and type ID in one byte each, then the payload-relative offset, byte length and element count in four bytes each. The UTF-8 name follows the prefix. |
| Payload           | Packed text, signed 32-bit or unsigned 16-bit integers, or 32-bit floats grouped as scalars, UV pairs, vectors, rotations and 16-value matrices.                                                                        |

Preserve the numeric values of `KINDS` and C# `BakeKind`. ID **6** is retired.
The order of `ROWS` also determines the type IDs read as `SectionType`. Renaming
a section or changing its shape requires checking the corresponding reader even
if the file still passes structural inspection.

The project embeds meshes, PNGs and runtime definitions by filename. The
[sail registry](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/SailRegistry.cs)
associates cuts with their family on first use. The family reader decodes the
sections into C# data. The prefab builder and rig turn that data into Unity
meshes, materials, moving parts and controls.

## Follow Spencer Mk.A

From the repository root, use the
[development environment](Building-and-contributing#set-up-a-checkout) and a
Blender executable on `PATH`. Run `uv sync --locked` in the pinned shell to
install the project dependencies. Blender uses the project's YAML package if its
own interpreter lacks it.

```sh
./mss bake spencer --check
./mss bake spencer_struck --check
./mss assets inspect src/Sails/Spencer/Internal/Bakes/SpencerMkABakedAsset.g.mesh
```

Both checks run Blender and compare the mesh and PNG without changing either
destination. Inspection reads only the existing binary. To regenerate an edited
source, run its bake command without `--check`, then repeat the check.

1. The
   [manifest](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/spencer/Spencer.bake.yaml)
   maps cut A to `spencer-mkA.blend`.
   [SpencerExtractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/spencer_extractor.py)
   samples `Sail.anim` relative to the swivel named `Spencer Controls` and uses
   `Sail` as the rest mesh.
2. Frames **588**, **636** and **684** correspond to reef fractions 0, 0.5
   and 1. The extractor checks the animated control and corner markers at all
   three frames. It retains vertices, eight hank positions and a wind center for
   the first two.
3. [SpencerSerializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/spencer/spencer_serializer.py)
   writes those two poses. Follow `ReefPoses.0.Hanks` into
   [SpencerReader](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/src/Sails/Spencer/Internal/SpencerReader.cs)
   to see the matching count of eight vectors.
4. [SpencerStruckExtractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/spencer_struck_extractor.py)
   reads `spencer-struck.blend`. Its **Reef target** supplies the final
   272-vertex grid and the struck source supplies eight hank positions. The
   **Canvas roll** and ties form the visible bundle. The
   [struck serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/spencer/spencer_struck_serializer.py)
   writes both the target and the visible parts for
   [SpencerStruck](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/src/Sails/Spencer/Internal/SpencerStruck.cs).

The two pairs under `src/Sails/Spencer/Internal/Bakes/` are
`SpencerMkABakedAsset.g.mesh` with `SpencerMkA.png` and
`SpencerStruckBakedAsset.g.mesh` with `SpencerStruck.png`. The
[Spencer prefab](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/src/Sails/Spencer/Internal/SpencerPrefab.cs)
and
[rig](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/src/Sails/Spencer/Internal/SpencerRig.cs)
use the decoded resources to build and animate the sail.

## Where to extend the pipeline

| Change                                 | Start here                                                                                                                                                                                                 |
| -------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Another cut with the same rig          | Add a manifest cut and matching runtime record. Follow [the cut walkthrough](Sail-definitions-and-assets#trace-a-cut-from-blender-to-the-shipyard).                                                        |
| Another family with an existing layout | Reuse `kind` and give the family a unique `command`. Supply the same required roles, poses and runtime layout. Registration remains a C# task.                                                             |
| A new declaration                      | Add its model and parser to extraction, register it in `ResourceFactory.parsers`, carry it through the manifest and validate references. Add a consumer and a test showing the extracted result.           |
| A reusable behavior                    | Extend the shared extraction component and call it from the relevant extractors. Keep Blender-dependent checks there.                                                                                      |
| A new rig or layout                    | Follow [the family implementation steps](Adding-a-new-sail-family#4-implement-the-asset-baker) for factory registration, serializers, validator classes and wire IDs. The same `kind` selects both stages. |

## Diagnose a failed bake

| Symptom                                | First check                                                                                                                                                                                                                                                        |
| -------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Command missing or manifest rejected   | Check discovery depth, version, unique command and asset names, cut A and resource references. The root template is skipped.                                                                                                                                       |
| Missing object or UV layer             | Compare the reported role, Blender spelling, object type and rest mesh with the merged cut.                                                                                                                                                                        |
| A pose changes topology                | Inspect evaluated modifiers at the reported frame. Compare polygon connectivity as well as vertex count.                                                                                                                                                           |
| Invalid animation or missing motion    | Check [channel timing](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/animation.py), stage order and the family validator. Verify the extractor actually samples the declared motion.         |
| Serializer rejects a component         | Compare the extracted fields with the registered validators. Reproduce with a small `Asset` as in the [serializer tests](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tests/PythonChecks/test_asset_serializer.py). |
| Stale output                           | Check both destinations, the selected cut and any shared struck source. Regenerate only the affected pairs.                                                                                                                                                        |
| Inspection passes but the reader fails | Check the runtime record, kind ID, exact key names, element counts and the resources embedded by the last build.                                                                                                                                                   |

See [mss asset commands](MSS-command#asset-baking) for alternate output paths
and
[building and contributing](Building-and-contributing#build-and-check-the-plugin)
for the Release build and automated checks.
