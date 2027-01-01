# Sail definitions and assets

A cut has two records. The **bake manifest** tells Blender which objects and
poses to export. The **sail definition** tells the plugin which resources to
load and which prefab ID to save. Changing a Blender file alone leaves the
installed sail unchanged.

For a new rig, start with [Adding a new sail family](Adding-a-new-sail-family).
It covers the Blender scene, baker, runtime configuration and C# implementation.

## Trace a cut from Blender to the shipyard

1. Find the cut in its version 2 manifest. For example,
   [Topsail Gaff Mk.AR](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/assets/topsail_gaff/TopsailGaff.bake.json)
   uses the ringtail variant. The
   [catalog](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tools/assets/catalog.py)
   merges defaults, variant and cut in that order. Nested objects merge by key.
   A list such as reef stages replaces the inherited list in full.
2. [Bake the cut](MSS-command#asset-baking). The manifest's `asset` names the
   binary mesh without its `.g.mesh` suffix. The
   [canvas baker](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tools/assets/canvas.py)
   uses the material's base color to produce a PNG that preserves surface detail
   when the sail is dyed.
3. Match both outputs to the version 1
   [Mk.AR record](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Configuration/TopsailGaffMkAR.sail.json).
   Its `texture` includes the PNG extension. Its `prefabIndex` is **409**. The
   [project](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/MoreSailwindSails.csproj)
   embeds the resources by filename, so names must be unique across directories.
4. At startup
   [SailRegistry](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Definitions/SailRegistry.cs)
   groups the embedded sail records by prefab ID, validates the resources and
   assigns each cut to its family's reader and builder. The
   [registration hooks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/TopsailGaffSailwindPatches.cs)
   register prefabs and
   [add them to shipyards](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Definitions/SailFamily.cs).
   A shop's inventory slot can differ from the saved prefab ID.

For a new cut of an existing family, give the manifest entry a unique uppercase
alphanumeric key and resource name. Keep cut A as the default. Bake the new cut,
add its matching `.sail.json` under `Configuration/` with an unused positive ID
and a display name, then [build and check](Building-and-contributing). Keep
existing IDs stable across releases. A new family also needs a reader, builder
and registration hooks that understand its geometry.

## Shared settings and struck sails

- [Mast sail settings](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Definitions/FamilyDefinition.cs)
  for spritsails, Spencers and Topsail Gaffs include category, balance, fitting
  and shared struck resources. Price and power multipliers express the desired
  totals after native category factors. For example, a gaff power setting of
  0.85 yields a plugin factor of 1.0. Only paired sheets accept
  `initialSheetTrim`.
- Keep `rig.hardware`, `rig.sheet` and `rig.halyard` in the same
  [family file](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/Spencer/Configuration/Spencer.family.json)
  under its single top-level version. The
  [typed reader](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/Utils/Definitions/DefinitionReader.cs)
  loads the layout on first use. For paired sheets, `rig.sheet` describes a clew
  attachment. For a center sheet it describes an ordered rope route. See
  [the worked example](Adding-a-new-sail-family#connect-the-rig-to-the-controls).
- A manifest's `struck` entry produces a separate bake shared by all cuts. The
  [staysail family](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansStaysail/Configuration/FishermansStaysail.family.json)
  specifies just the bundle and texture. The Flying Sail disappears when fully
  lowered and has no struck resource.
- The
  [texture cache](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/StruckTextures.cs)
  belongs to the prefab directory. Individual sails can share a struck PNG while
  retaining different dye colors. The
  [Shipyard Expansion patch](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Compatibility/ShipyardExpansionTexturesPatch.cs)
  limits its pattern selector to the blank entry and reapplies the authored
  canvas after material changes.

## Diagnose a missing sail

Check the plugin log for the filename or prefab ID. Duplicate IDs cause the
registry to skip **every** record in that group. A missing texture, unknown
family, unsupported version or mismatched bake kind also prevents registration.
A valid record can still encounter an occupied game prefab slot.

Use `./mss assets inspect` on the mesh to check its structure. The
[binary reader](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Utils/BakedMeshResource.cs)
checks the MSS2 header, integrity digest and section layout. A structurally
valid mesh can still belong to the wrong family or be out of date. Compare the
manifest, cut record and [bake outputs](MSS-command#asset-baking) together.
