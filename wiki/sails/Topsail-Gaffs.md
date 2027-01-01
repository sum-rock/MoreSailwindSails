# Topsail Gaffs

Choose a physical mast and the **Gaff** category. Each cut includes a topsail.
An **R** suffix adds a ringtail, a panel extending aft beyond the mainsail. Each
variant has its own saved prefab ID.

| Cut | Main and topsail | With ringtail |
| --- | ---------------- | ------------- |
| A   | Mk.A (408)       | Mk.AR (409)   |
| B   | Mk.B (410)       | Mk.BR (411)   |
| C   | Mk.C (412)       | Mk.CR (413)   |
| D   | Mk.D (414)       | Mk.DR (415)   |

The
[registration patches](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/TopsailGaffSailwindPatches.cs)
register all
[eight cuts](https://github.com/sum-rock/MoreSailwindSails/tree/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Configuration)
and add them to shipyard inventories. The
[prefab builder](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/TopsailGaff/Internal/TopsailGaffPrefab.cs)
[creates a new sail](Sail-definitions-and-assets#sail-prefab-construction) and
clones the center sheet and reef controllers from Full Gaff **15**. The center
sheet drives the new hinge directly. The reef controller keeps reverse reefing.
The [paired sheet allocator](Controls) and `ForceSheetFallbacks` do not apply.

## Fitting

The
[base mainsail luff](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Internal/TopsailGaffFittingGeometry.cs)
scales to the Full Gaff height. The
[geometry checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/TopsailGaff/TopsailGaffChecks.cs)
use **8.8 m** at unit scale. The
[rig](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Internal/TopsailGaffRig.cs)
fits the boom and gaff jaws separately so each fits the mast diameter at its own
height. Shipyard clearance includes the full ringtail extension even in a reefed
preview. The [shared fitting rules](Sails#mast-height-and-luff-overlap) allow a
connected topmast to support the topsail.

The
[fittings](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Internal/TopsailGaffFittings.cs)
keep the pinrails aligned with the lower mast as the sail swings. Blocks fit
from the masthead downward. The
[rope renderer](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Internal/TopsailGaffRopes.cs)
connects the native controls and draws additional lines and sliding hoops. The
[family file](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/TopsailGaff/Configuration/TopsailGaff.family.yaml)
defines the hardware and both control routes under `rig`. The
[Blender exporter](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tools/assets/extraction/families/topsail_gaff/rigging.py)
uses `rig.sheet.anchors` to bake eight points relative to the sheet block or
boom. The ninth anchor, `AngleController`, follows the live winch. See
[how to author the route](Adding-a-new-sail-family#connect-the-rig-to-the-controls).

## Reefing and force

One reef control operates all panels. Percentages below measure how much sail
has been **taken in** from full deployment.

| Cuts           | Ringtail down | Topsail down | Mainsail starts gathering after |
| -------------- | ------------- | ------------ | ------------------------------- |
| A, B, C, D     | No ringtail   | 20%          | 25%                             |
| AR, BR, CR, DR | 20%           | 45%          | 50%                             |

For example, Mk.AR at 30% reef has lost the ringtail and is gathering the
topsail. At the same setting Mk.A is already gathering the mainsail. The
[bake manifest](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/topsail_gaff/TopsailGaff.bake.yaml)
samples every frame of ringtail gathering to preserve the folds between spar
poses.

The
[cloth geometry](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Internal/TopsailGaffClothGeometry.cs)
selects the wind center for the visible panels. Ringtail cuts use `WindCenter`
with all panels, `WindCenterMainTop` after the ringtail comes down and
`WindCenterMain` for the mainsail alone. Other cuts use the first and last
poses. The rig divides the visible projected area fraction by deployment before
Sailwind applies its own deployment factor. This keeps power proportional to
remaining area.

## Assets and ownership

Each cut has a Blender source, binary mesh and canvas PNG. All eight cuts share
[one struck assembly and texture](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/topsail_gaff/TopsailGaff.bake.yaml).
When deployment reaches 0.001 or less, the
[cloth renderer](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/TopsailGaff/Internal/TopsailGaffCloth.cs)
switches to the bundled sail and lowered gaff and reuses the fully reefed pose.

The
[extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/topsail_gaff/topsail_gaff_extractor.py)
samples the panels and spars together. The
[serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/topsail_gaff/topsail_gaff_serializer.py)
registers a
[ringtail validator](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/topsail_gaff/validators/topsail_gaff_ringtail_validator.py)
that checks the extra parts and strike order for AR, BR, CR and DR.

Check the cut and the shared assembly separately with the
[asset commands](MSS-command#asset-baking).

```sh
./mss bake gaff --cut AR --check
./mss bake gaff_struck --check
```
