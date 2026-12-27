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
[registration patches](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/TopsailGaffSailwindPatches.cs)
register all
[eight cuts](https://github.com/sum-rock/MoreSailwindSails/tree/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/Internal/Bakes)
and add them to shipyard inventories. The
[prefab builder](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/Internal/TopsailGaffPrefab.cs)
starts from Full Gaff **15** and keeps its native center sheet and reef
controller. The [paired sheet allocator](Controls) and `ForceSheetFallbacks` do
not apply.

## Fitting

The
[base mainsail luff](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/Internal/TopsailGaffFittingGeometry.cs)
measures **8.8 m** at unit scale. The
[rig](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/Internal/TopsailGaffRig.cs)
fits the boom and gaff jaws separately so each fits the mast diameter at its own
height. Shipyard clearance includes the full ringtail extension even in a reefed
preview. The [shared fitting rules](Sails#mast-height-and-luff-overlap) allow a
connected topmast to support the topsail.

## Reefing and force

One reef control operates all panels. Percentages below measure how much sail
has been **taken in** from full deployment.

| Cuts           | Ringtail down | Topsail down | Mainsail starts gathering after |
| -------------- | ------------- | ------------ | ------------------------------- |
| A, B, C, D     | No ringtail   | 20%          | 25%                             |
| AR, BR, CR, DR | 20%           | 45%          | 50%                             |

For example, Mk.AR at 30% reef has lost the ringtail and is gathering the
topsail. At the same setting Mk.A is already gathering the mainsail. The
[baker](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/tools/assets/gaff/authoring.py)
samples every frame of ringtail gathering to preserve the folds between spar
poses.

The
[cloth geometry](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/Internal/TopsailGaffClothGeometry.cs)
selects the wind center for the visible panels. Ringtail cuts use `WindCenter`
with all panels, `WindCenterMainTop` after the ringtail comes down and
`WindCenterMain` for the mainsail alone. Other cuts use the first and last
poses. The rig divides the visible projected area fraction by deployment before
Sailwind applies its own deployment factor. This keeps power proportional to
remaining area.

## Assets and ownership

Each cut has a Blender file and a generated C# asset. All eight cuts share
[one struck assembly](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/tools/assets/gaff_struck/authoring.py).
When deployment reaches 0.001 or less, the
[cloth renderer](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Sails/TopsailGaff/Internal/TopsailGaffCloth.cs)
switches to the bundled sail and lowered gaff and reuses the fully reefed pose.

Check the cut and the shared assembly separately with the
[asset commands](MSS-command#asset-baking).

```sh
./mss bake gaff --cut AR --check
./mss bake gaff_struck --check
```
