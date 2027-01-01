# Spencer

Choose **Spencer Mk.A** under **Gaff** on a physical mast. Its
[saved prefab ID](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Spencer/Configuration/SpencerMkA.sail.json)
is **416**. The foot is free to move. Two sheets control the clew, and the reef
line lifts it toward the raised gaff.

## Fitting and controls

The
[prefab builder](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/Spencer/Internal/SpencerPrefab.cs)
[creates a new sail](Sail-definitions-and-assets#sail-prefab-construction) and
clones the paired sheet and reef controllers from Brig Jib **110**. Full Gaff
**15** supplies the height, upwind efficiency, mass, angular drag and cloth
material. The
[family settings](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/Spencer/Configuration/Spencer.family.json)
start both sheets 20% pulled in. The shipyard sweep begins at ±70° and clearance
can reduce that range. The same file lists the halyard route from the reef
controller to the clew in `rig.halyard.anchors`.

The
[rig](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Spencer/Internal/SpencerRig.cs)
keeps the jackstay fixed to the mast while the gaff swings around a swivel.
Leave room for the peak support above the throat and for the projecting end of
the gaff. The
[luff check](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastLuffCompatibility.cs)
includes the support rise even though this sail carries no topsail. A square
sail can share the same mast or a connected section.

The
[shared rigging adapter](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedRigging.cs)
looks for both sheet winches on the fitted mast and can use
[authored fallbacks](How-winches-are-placed#fitted-span-and-fallback-eligibility).
A full sheet pair must be active before the sail can drive the boat. The reef
winch is independent. The
[halyard](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Spencer/Internal/SpencerHalyard.cs)
passes through blocks at the mast and gaff to the clew ring. Without a guide,
the rig hides the line and blocks but keeps a placed reef winch usable.

## Reefing and force

The
[manifest](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/spencer/Spencer.bake.yaml)
specifies frames 588, 636 and 684. The
[extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/spencer/spencer_extractor.py)
checks all three frames. The
[Spencer validators](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/spencer/validators/spencer_validator.py)
require 272 vertices and eight hanks for each deployed pose and the struck
target. The
[serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/spencer/spencer_serializer.py)
writes the two retained poses to the deployed mesh. The
[Spencer bake example](Asset-pipeline#follow-spencer-mka) traces the third pose
to the struck target. That is why `assets inspect` reports two animation
samples. At half deployment the cloth and hanks reach the middle pose. During
the second half of reefing they approach the **Reef target** from the struck
asset. The wind center moves toward the midpoint of the head. At
`currentUnroll <= 0.001` the separate **Canvas roll** replaces the panel.

[SpencerGeometry.Pose](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Spencer/Internal/SpencerGeometry.cs)
subtracts the projected area of the gathered cloth from both the current and
fully set areas. The
[power patch](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Spencer/SpencerSailwindPatches.cs)
uses the resulting fraction divided by deployment to account for Sailwind's own
deployment factor. The
[family calculation](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Definitions/FamilyDefinition.cs)
also accounts for native gaff pricing and power. The configured totals are 1.25
times base price and 0.85 times base power. A Spencer takes no bad-tack penalty.

## Editing the asset

Bake the two sources separately. Omit `--check` to write the outputs. Changes to
the final reef shape belong in `spencer-struck.blend`. Keep the target and the
visible roll aligned.

```sh
./mss bake spencer --check
./mss bake spencer_struck --check
```

See the
[geometry checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/SpencerChecks.cs),
[assembly checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/SpencerChecks.cs)
and [asset commands](MSS-command#asset-baking).
