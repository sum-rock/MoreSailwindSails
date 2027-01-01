# Loose Footed Spritsails

Loose Footed Spritsails are mast-mounted sails with a free foot and no boom. The
luff is tied to the mast; a wooden sprit supports the peak from a snotter
assembly around the mast. The sprit and snotter turn with the sail, while the
rotation plate remains fixed in the mast frame.

Loose Footed Spritsails were introduced in **0.4.0**. This page covers
**0.6.0**.

## Cuts and fitting

| Shipyard name               | Saved prefab ID | Asset                                                           |
| --------------------------- | --------------- | --------------------------------------------------------------- |
| Loose Footed Spritsail Mk.A | 404             | Mk.A cloth and reef poses                                       |
| Loose Footed Spritsail Mk.B | 405             | Separately authored Mk.B cloth and reef poses                   |
| Loose Footed Spritsail Mk.C | 406             | Cloth with an integrated topsail and staged reef poses          |
| Loose Footed Spritsail Mk.D | 407             | Separately authored cloth, integrated topsail, and topsail spar |

All four appear under **Other** at shipyards. Select a physical mast, choose a
cut, then size and position it using the shipyard controls. There is no
boat-specific eligibility list and no aft supporting mast or Fisherman's Stay
requirement. Native mount restrictions still apply: spritsails cannot use stays
or square-only mounts. Eligible masts also need enough clearance and available
control positions.

The initial luff height is based on the native Full Gaff. New sails start at
unit scale, fully deployed, white (color index 11), and at the highest
installation position allowed by their topsail rise. Height and width can change
independently. The reported sail area is the baked triangle area multiplied by
the base scale squared and the fitted height and width scales. Hardware is
fitted separately from the stretched cloth; the snotter radius follows the mast
surface where it can be measured, with collider and authored-radius fallbacks.

Mk.C and Mk.D need room above the mainsail for the topsail. The [mast support
resolver][support] starts with the selected mast's height and measures the
highest connected, fitted masthead along that section's axis. For example, a
mainsail can stay on the lower mast while its topsail extends onto a fitted
topmast, including on a boat without a catalog entry. The [mast
hierarchy][shafts] follows direct part requirements between fitted upright
sections. An absent or disconnected topmast supplies no extra height. The sail
keeps its selected mount when saved.

The upper installation limit is the lower of the selected mast's height and
available support height minus scaled topsail rise. The luff must fit below the
installation point, and the fully deployed topsail must fit above it; reefing
does not relax these limits. Shipyard collision strips follow the fitted sail
and sprit through the rotation sweep. Spritsails can coexist with square sails
on the same selected mast mount. For Fisherman's Staysails on the same physical
mast, [luff compatibility](Fishermans-Staysails#placement-and-coexistence)
allows crossing spars or cloth when the luffs neither touch nor overlap. Other
overlaps retain their checks.

Sources: [Mk.D registration][mkd], [prefab construction][prefab], [fitting
geometry][fitting], [rig][rig], and
[shared shipyard patches](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedSailwindPatches.cs).

## Sheets, halyard, and reefing

Port and starboard sheets both terminate at the clew. On a new fitting, both
start **20% pulled in** (`currentLength = 0.8`). This prefab default leaves
subsequent trim adjustments to the player. The
[family file](https://github.com/sum-rock/MoreSailwindSails/blob/fb1490908d741d0f04930111dc5d9e3cae3942c7/src/Sails/LooseFootedSpritsail/Configuration/LooseFootedSpritsail.family.json)
sets the starting trim in `controls.initialSheetTrim` and the clew endpoint in
`rig.sheet`.

Native jib controllers and a hinge provide the live trim motion, constrained to
the clearance angles found by the shipyard. Both sheet winches must be placed
before the sheets activate and the sail can produce force.

The rig uses the [shared control allocator](How-winches-are-placed), requesting
native controls from its fitted mast and using eligible authored fallbacks. Its
neutral fitted span constrains sheet placement. Sheets and halyards are
allocated independently. Missing positions trigger
[bounded retries](How-winches-are-placed#occupancy-reservations-and-placement-changes).

The halyard runs from its winch through a mast guide to the sprit attachment.
The guide at the sail's mast order is preferred; otherwise the nearest eligible
regular or extension guide is used. Eligibility checks the route across the
reefing motion so taking in the line does not require it to lengthen. If no
guide qualifies, the [rigging adapter][rigging] hides the rope and leaves a
placed reef winch usable.

The
[fittings](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailFittings.cs)
place hoops, blocks and lines using the connected mast sections and the posed
cloth. The [manifest][catalog] defines the throat halyard, sprit lift and three
brail routes. Mk.C and Mk.D add a fourth brail and a topsail halyard. Mk.C also
specifies a topsail sheet. These visible lines follow the rig without adding
separate winch controls.

The normal reef control drives deployment (`currentUnroll`). Cloth and sprit
interpolate authored reef poses rather than using native cloth simulation or the
donor's furl animation. Mk.A and Mk.B each have five sampled poses. Mk.C has
nine samples with explicit reef fractions: its topsail is visible only above 80%
deployment, so it disappears at 20% reefing. Mk.D has eleven samples, including
identical cloth poses at 20% and 25% reefing. Its topsail and separate topsail
spar also disappear at 20% reefing; the spar follows its authored reef
transforms while visible. Both topsail cuts' force reduction uses remaining
projected cloth area, including the topsail while visible, instead of the native
linear deployment reduction.

At deployment of 0.001 or less, an installed sail is struck: the deployed cloth
and sprit are hidden, a bundled mesh is shown, and sheet and halyard endpoints
move to that bundle. The collars and truck remain visible. Wind torque and
propulsion stop, without resetting the sail's azimuth.

Sources: [control placement][rigging], [rope routes][ropes], [cloth
posing][cloth], [reef geometry][geometry], and [cut catalog][catalog].

## Price

All four cuts use the native **Other** category price: **9 × fitted sail area**,
before shipyard currency conversion. There is no separate spritsail surcharge or
fixed price per cut. Enlarging the sail increases its price with area; reefing
does not reduce its purchase price. Mk.C and Mk.D purchased areas include their
topsails.

For equal reported area, the native category prices compare as follows:

| Sail category                  | Base price per unit of area | Example: area 20 |
| ------------------------------ | --------------------------- | ---------------- |
| Loose Footed Spritsail (Other) | 9                           | 180              |
| Lateen                         | 10.35                       | 207              |
| Gaff                           | 11.25                       | 225              |
| Junk                           | 11.97                       | 239.4            |

Thus a spritsail is 20% cheaper than an equal-area gaff and about 25% cheaper
than an equal-area junk sail before conversion and rounding. Different cuts and
sizes can have different areas, so these are area-for-area comparisons, not
fixed shop prices.

Sources: [category and prefab setup][prefab],
[area and price patches](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FamilySailwindPatches.cs)
and `Sail.GetSailPrice()` in the local game reference
`~/Documents/SailwindGame/source/Assembly-CSharp/Sail.cs`. The force comparison
below uses `Sail.ApplyForce()` in the same file.

## Sailing force and bad tack

The sail retains native wind-force calculations, with Full Gaff upwind
efficiency and a **0.80 power multiplier**. On the bad tack it receives an
additional **0.90 multiplier**: 0.72 combined, before reefing and other native
factors. These are multipliers on native calculated power, not a promise of 80%
of a particular gaff sail's thrust or boat speed. For equal area at full
deployment, the power factors are:

| Sail                              | Power factor |
| --------------------------------- | ------------ |
| Native gaff                       | 0.85         |
| Loose Footed Spritsail, good tack | 0.80         |
| Native junk                       | 0.75         |
| Loose Footed Spritsail, bad tack  | 0.72         |

The spritsail's good-tack factor sits between gaff and junk; its bad-tack factor
is below both. With all other force inputs held equal, the good-tack factor is
about 94% of gaff's and 107% of junk's. These factors scale both forward and
sideways force. Wind angle, apparent wind speed, sail height, shadowing, upwind
efficiency, and deployment still affect the actual result. Native gaff and junk
reductions are applied in `Sail.ApplyForce()`; spritsails use Other, so neither
reduction stacks with the mod's multiplier.

Bad tack means apparent airflow presses the cloth across the sprit: the dot
product of apparent wind and the fitted frame's positive X direction is
positive. Flipping the fitting reverses that side. Zero dot product receives no
penalty.

The wind sensor uses baked, authored positions and orientations:

| Cuts          | Active authored pose                                                                            |
| ------------- | ----------------------------------------------------------------------------------------------- |
| Mk.A and Mk.B | `WindCenter` throughout deployment                                                              |
| Mk.C and Mk.D | `WindCenter` above 80% deployment; `WindCenterMain` at 80% or below, when the topsail is hidden |

The rig fits these poses during installation, resizing, and flipping. The sensor
lives under the resize hierarchy and follows the sail's live hinge motion. Its
local pose stays fixed between refits and topsail visibility changes; animated
corners, reef gathering, billow, and flutter do not move it. The switch to the
main-only pose is immediate at the existing 20% reefing boundary, and reverses
when the topsail reappears.

Native force uses the sensor's normal facing apparent wind. Mk.C/D still use
remaining projected cloth area for reefing power reduction; that area no longer
determines the sensor's center. Apparent wind is current wind minus boat
velocity, refreshed before native physics applies force. Unavailable sheets,
invalid fitting, closed sails, and shipyard operations clear cached force rather
than allowing stale propulsion. A closed sail also returns a finite
captured-force reading for HUD consumers.

By default, a bottom-right notice reads **Spritsail bad tack: −10% force** when
any sailing-ready, deployed spritsail on the player's boat is on the bad tack.
It stays visible for 30 seconds, then fades over two seconds. It rearms when no
such sail remains on the bad tack; menus and other hidden display states pause
the timer. In the BepInEx configuration, set
`[Interface] ShowSpritsailBadTackNotice = false` to hide it. This setting does
not change the penalty.

Sources: [sailing calculations][sailing], [physics refresh][physics], [power
patches][patches], [notice][notice], and [configuration][plugin].

## Appearance and optional integrations

Each cut has a canvas texture and shares a separate texture for the struck
bundle. Both take the selected dye. Shipyard Expansion resets patterned saves to
its blank selection, then the mod restores the authored canvas. Visual billow
changes side with wind pressure and flutter responds to wind capture and
shadowing; these visual offsets do not redefine the physical rope attachment
positions or authored wind sensor.

Shipyard Expansion is optional. When its supported API is present, its saved
flip toggle mirrors the fitting, cloth, and hardware and reverses the bad tack.
Its forward/backward tilt buttons are hidden for spritsails. An incompatible API
produces a warning instead of enabling that integration. SailInfo is also
optional; its control labels identify the family as **Loose Footed Spritsail**.

Sources: [cloth rendering][cloth], [flip integration][flip], [texture
integration][textures], and [SailInfo names][names].

## Implementation and asset ownership

The [builder][prefab] uses the
[shared construction helpers](Sail-definitions-and-assets#sail-prefab-construction)
for every cut. Brig Jib **110** supplies the paired sheet and reef controllers,
hinge settings and cloth material. Full Gaff **15** supplies the base height,
upwind efficiency, mass, angular drag and boom wood material. The rig creates
its own cloth, spar, clearance box and sheet endpoints. Registration refuses to
replace an occupied prefab ID and cleans up assets after construction failure.

The [YAML manifest][catalog] maps Blender sources to binary meshes in
[Internal/Bakes](https://github.com/sum-rock/MoreSailwindSails/tree/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/Bakes).
For example, `./mss bake loose_foot_spritsail --cut D` exports cloth, reef
samples, hardware, attachments, wind markers and a canvas PNG from
`loose_foot_spritsail-mkD.blend`. Bake the shared roll, spar and four ties
separately with `./mss bake loose_foot_spritsail_struck`. The
[asset commands](MSS-command#asset-baking) support checking both outputs.

The
[fitting bindings](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/fittings.py)
claim objects in manifest order. The
[spritsail rigging extractor](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/loose_foot_spritsail/rigging.py)
resolves the remaining rope curves. Check the binding order first if a named
rope disappears during extraction.

Every cut requires a `WindCenter` Empty. Topsail cuts also require
`WindCenterMain` for the main-only state. The [extractor][extractor] reads these
markers at frame 0 relative to the authored `Sail` rest frame and exports
position and rotation. Markers must be unparented, unanimated, unconstrained,
and unit scale, with finite, invertible, unreflected transforms. Author the
sensor axes with right along the sail chord and forward up the luff; the bake
converts them to the runtime coordinate system. Runtime fitting preserves a
proper sensor rotation when the sail is flipped.

The prefab asset owner releases meshes and materials it creates. Instances
borrow those assets but own their dynamic cloth mesh and recolored material.
Control cleanup releases allocator reservations and owned winches, and destroys
detached controllers when the rig is destroyed. This separation avoids deleting
shared donor assets or leaving controls behind.

Existing automated coverage includes baked assets, fitting, cloth and reefing,
flutter, authored wind-center fitting and topsail switching, sailing
calculations, collision integration, and optional flip wiring. See the
[build guide](Building-and-contributing) for the check suites.

Sources: [builder][prefab], [asset ownership][assets], [cut catalog][catalog],
[serializer][serializer],
[validators](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/loose_foot_spritsail/validators/spritsail_validator.py),
[geometry checks][checks], and [assembly checks][assembly].

[prefab]:
  https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailPrefab.cs
[fitting]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailFittingGeometry.cs
[rig]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailRig.cs
[rigging]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedRigging.cs
[ropes]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedRopes.cs
[cloth]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailCloth.cs
[geometry]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailClothGeometry.cs
[sailing]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailSailingGeometry.cs
[physics]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedPhysics.cs
[notice]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Internal/LooseFootedSpritsailNotice.cs
[assets]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedAssets.cs
[patches]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/LooseFootedSpritsailSailwindPatches.cs
[catalog]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/loose_foot_spritsail/LooseFootedSpritsail.bake.yaml
[serializer]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/families/loose_foot_spritsail/loose_foot_spritsail_serializer.py
[plugin]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Plugin.cs
[flip]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Compatibility/ShipyardExpansionSpritsailFlipPatch.cs
[textures]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Compatibility/ShipyardExpansionTexturesPatch.cs
[names]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Compatibility/SailInfoNamesPatch.cs
[checks]:
  https://github.com/sum-rock/MoreSailwindSails/tree/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/LooseFootedSpritsail
[assembly]:
  https://github.com/sum-rock/MoreSailwindSails/tree/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/LooseFootedSpritsail
[mkd]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/LooseFootedSpritsail/Configuration/LooseFootedSpritsailMkD.sail.json
[support]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastSupport.cs
[extractor]:
  https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/families/loose_foot_spritsail/loose_foot_spritsail_extractor.py
[shafts]:
  https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/Rigging/MastSectionHierarchy.cs
