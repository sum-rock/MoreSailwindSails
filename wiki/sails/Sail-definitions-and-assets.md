# Sail definitions and assets

The **bake manifest** tells Blender which objects and poses to export. Each
**cut definition** tells the plugin which resources to load and which prefab ID
to save. A **family definition** holds settings and struck assets shared across
cuts. The linked code and checked-in YAML are the source of truth.

For a new rig, start with [Adding a new sail family](Adding-a-new-sail-family).
It covers the Blender scene, runtime configuration and C# implementation. The
[asset pipeline](Asset-pipeline) explains how extraction and serialization
produce the files the plugin reads.

## Trace a cut from Blender to the shipyard

1. Find the cut in its version 3 YAML manifest. For example,
   [Topsail Gaff Mk.AR](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/topsail_gaff/TopsailGaff.bake.yaml)
   uses the ringtail variant. The
   [catalog](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/catalog.py)
   resolves defaults, variant and cut in that order. The
   [manifest loader](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets/extraction/manifest.py)
   merges maps by key and resource entries by `kind` and `role`. A list such as
   reef stages replaces the inherited list in full.
2. [Bake the cut](MSS-command#asset-baking). The manifest's `asset` names the
   binary mesh without its `.g.mesh` suffix. The
   [canvas baker](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/canvas.py)
   uses the material's base color to produce a PNG that preserves surface detail
   when the sail is dyed.
3. Match both outputs to the version 1
   [Mk.AR record](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/TopsailGaff/Configuration/TopsailGaffMkAR.sail.yaml).
   Its `texture` includes the PNG extension. Its `prefabIndex` is **409**. The
   [project](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/MoreSailwindSails.csproj)
   embeds the resources by filename, so names must be unique across directories.
4. On first use,
   [SailRegistry](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/SailRegistry.cs)
   groups the embedded sail records by prefab ID, validates the resources and
   assigns each cut to its family's reader and builder. The
   [registration hooks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/TopsailGaffSailwindPatches.cs)
   register prefabs and
   [add them to shipyards](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Definitions/SailFamily.cs).
   A shop's inventory slot can differ from the saved prefab ID.

For a new cut of an existing family, give the manifest entry a unique uppercase
alphanumeric key and resource name. Keep cut A as the default. Bake the new cut,
add its matching `.sail.yaml` under `Configuration/` with an unused positive ID
and a display name, then [build and check](Building-and-contributing). Keep
existing IDs stable across releases. A new family also needs a reader, builder
and registration hooks that understand its geometry.

## Runtime YAML

Keep one version 1 YAML mapping per file in `src/Sails/<Family>/Configuration/`.
The build embeds these files in the DLL. Rebuild after editing them. The game
reads the embedded copies, so changing a file beside the installed DLL has no
effect.

| File                                                     | Contents                                                              | Reader                                                                                                                                                                             |
| -------------------------------------------------------- | --------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `<Cut>.sail.yaml`                                        | All six fields are required, including `asset` and `texture`.         | [SailRecord](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/SailRegistry.cs)                              |
| `<Family>.family.yaml` for mast sails with a struck roll | Shared assets, category, balance, fitting, optional controls and rig. | [FamilyDefinition and `FamilyRig<T>`](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/FamilyDefinition.cs) |
| `FishermansStaysail.family.yaml`                         | Version, family, struck asset and struck texture.                     | [StruckDefinition](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/StruckDefinition.cs)                    |

The Flying Sail uses only a cut file. See the
[complete Spencer examples](Adding-a-new-sail-family#per-cut) for a cut and its
family.

[DefinitionReader](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/DefinitionReader.cs)
uses YamlDotNet to deserialize directly into C# types. Write keys in camelCase.
For example, `PrefabIndex` maps to `prefabIndex`. Duplicate keys, unknown keys
and missing `required` fields fail the read. Omit unused optional settings. For
example, omitting `controls` preserves the donor's initial sheet length. If you
include `controls`, supply a numeric `initialSheetTrim`. An explicit `null`
fails validation. The
[definition checks](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/AssemblyChecks/Shared/DefinitionChecks.cs)
show examples of invalid records.

## Sail prefab construction

All 17 cuts start with a new sail under an inactive container. The cut's
`prefabIndex` identifies the sail in saves. The native sail IDs **110** and
**15** identify sources for controllers and settings. For example,
[Topsail Gaff Mk.AR](Topsail-Gaffs) uses controls from Full Gaff **15** and
registers as **409**.

1. [SailPrefab.Create](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Prefabs/SailPrefab.cs)
   adds the rigidbody, hinge, `SailConnections` and `Sail`. Paired sheets also
   need a `JibAngleMaster`. A disabled animator supplies the scale transform.
   `BindCloth` gives native sizing and dye routines a cloth reference while the
   family rig controls animation.
2. [SailPhysics.Configure](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Prefabs/SailPhysics.cs)
   copies the hinge axis, anchor and limits. The builder chooses gravity, mass
   and angular drag. Both Fisherman's families supply their own travel limits.
   The hinge stays disconnected until installation.
3. [SailControllers](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Prefabs/SailControllers.cs)
   clones each selected controller with its rope effect and line renderer.
   `Paired` connects both jib sheets to the new angle master. `Center` connects
   the gaff sheet directly to the new hinge and clears linked and extra ropes.
   Both paths point the reef controller at the new sail.
4. The family builds its geometry, clearance checker, wind sensor and rope
   endpoints.
   [SailMaterials](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Prefabs/SailMaterials.cs)
   returns borrowed materials. Register customized copies with
   [SailResources.Own](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Resources/SailResources.cs).
   [SailFlutterAudio](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Flutter/SailFlutterAudio.cs)
   gives each template its own audio source using the native clip and spatial
   settings.
5. `SailControllers.Validate` checks the controller targets, hinge and sheet
   layout. It also checks that the cloth, wind sensor, clearance checker and
   rope endpoints belong to the new rig. Only then does the builder enable the
   template under its inactive parent and publish it in
   `PrefabsDirectory.sails`.

### Controller settings and overrides

- **Brig Jib 110** supplies paired sheets with an initial length of 1 and
  closest angles of +16° on the left and −16° on the right.
  [Staysails](Fishermans-Staysails) keep those angles. The
  [Flying Sail](Fishermans-Flying-Sails) sets both to 0°. Both rigs use
  `BindJib` for a shared clew and two halyard guides.
- **[Spencer](Spencer) and [spritsails](Loose-Footed-Spritsails)** use the same
  jib controllers.
  [ConfigureSheet](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/LooseFooted/LooseFootedDonor.cs)
  creates a separate endpoint for each sheet at the clew and applies
  `initialSheetTrim` to the template. A trim of 0.2 gives a starting length of
  0.8. Winch loading restores saved trim.
- **Full Gaff 15** supplies the [Topsail Gaff](Topsail-Gaffs) center sheet and
  reef controller. They retain the two-sided angle limit and reverse reefing.
  The
  [family rope renderer](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/TopsailGaff/Internal/TopsailGaffRopes.cs)
  draws the routes while the native rope effects remain disabled.

## Shared settings and struck sails

- [Mast sail settings](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/FamilyDefinition.cs)
  for spritsails, Spencers and Topsail Gaffs include category, balance, fitting
  and shared struck resources. Price and power multipliers express the desired
  totals after native category factors. For example, a gaff power setting of
  0.85 yields a plugin factor of 1.0. Only paired sheets accept
  `initialSheetTrim`.
- Keep `rig.hardware`, `rig.sheet` and `rig.halyard` in the same
  [family file](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Spencer/Configuration/Spencer.family.yaml)
  under its single top-level version. The
  [typed reader](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/DefinitionReader.cs)
  loads the layout on first use. For paired sheets, `rig.sheet` describes a clew
  attachment. For a center sheet it describes an ordered rope route. See
  [the worked example](Adding-a-new-sail-family#connect-the-rig-to-the-controls).
- A manifest's `struck` entry produces a separate bake shared by all cuts. The
  [staysail family](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/FishermansStaysail/Configuration/FishermansStaysail.family.yaml)
  supplies its bundle and texture. The Flying Sail disappears when fully lowered
  and has no struck resource.
- The
  [texture cache](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/StruckTextures.cs)
  belongs to the prefab directory. Individual sails can share a struck PNG while
  retaining different dye colors. The
  [Shipyard Expansion patch](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Compatibility/ShipyardExpansionTexturesPatch.cs)
  limits its pattern selector to the blank entry and reapplies the authored
  canvas after material changes.

## Diagnose a missing sail

Check the plugin log for the filename or prefab ID. For an `Invalid YAML` error,
use the reported position and compare the key with the corresponding C# field. A
misspelled optional key such as `badTackMultipler` fails the read even though
you can omit `badTackMultiplier` entirely.

Duplicate IDs cause the registry to skip **every** record in that group. A
missing texture, unknown family, unsupported version or mismatched bake kind
also prevents registration. A valid record can still encounter an occupied game
prefab slot.

An `Unexpected controller child` or `Unexpected controller component` warning
identifies the donor ID and object path. The
[controller builder](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Utils/Prefabs/SailControllers.cs)
expects a controller with no children, a transform, a mesh filter, a disabled
mesh renderer, a line renderer and a rope effect. It removes additions from the
clone. A missing rope effect or line renderer, or a binding that still points
outside the new rig, stops registration for that cut. Compare the reported path
with the controller selected by the family builder.

Use `./mss assets inspect` on the mesh to check its structure. The
[binary reader](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Utils/BakedMeshResource.cs)
checks the MSS2 header, integrity digest and section layout. A structurally
valid mesh can still belong to the wrong family or be out of date. Compare the
manifest, cut record and [bake outputs](MSS-command#asset-baking) together.
