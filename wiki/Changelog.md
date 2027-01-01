# Changelog

## 0.6.0 (unreleased)

- [Spencer Mk.A](Spencer) adds a loose-footed gaff with paired sheets and a
  jackstay. The gaff stays raised while the cloth gathers.
- [Spritsails](Loose-Footed-Spritsails#sheets-halyard-and-reefing) and
  [Topsail Gaffs](Topsail-Gaffs#fitting) gain moving fittings and rope routes.
- All five families use [baked canvas textures](Sail-definitions-and-assets).
  The three Fisherman's Staysails share an authored furled bundle.
- The [asset tools](MSS-command#asset-baking) read JSON manifests and produce
  embedded binary meshes and PNGs. The CLI also supports
  [Thunderstore packaging](MSS-command#thunderstore-packages).

## 0.5.0

- Added **eight Topsail Gaffs** to the shipyard's Gaff menu. Mk.A through Mk.D
  each come with or without a ringtail for extra sail area aft.
- **Topsail Gaffs** use the Full Gaff's center sheet and reefing control. A
  fitted topmast can support the topsail while the mainsail stays on the lower
  mast.
- **Ringtail gaffs** drop the ringtail at 20% reefing and the topsail at 45%.
  Gaffs without a ringtail drop the topsail at 20%.
- The shipyard now detects **overlapping sails on connected mast sections**,
  including overlaps above the mainsail.
- **Base-game staysails on Fisherman's Stays** now preview sheeted in and keep
  their selected position when fitted.
- Fixed **spritsail topsail flutter** so the cloth moves freely between its
  attachment points.
- Improved **SailMaster compatibility** for spritsails. The reef winch now works
  even when the halyard has no suitable guide.
- Improved **sail animation and winch placement performance** with help from
  [SailwindModProfiler](https://github.com/Skeptic043/Sailwind-Mod-Profiler).

## 0.4.3

- **Shipyard hotfix.** The sail menu now skips invalid inventory entries and
  continues listing the remaining sails. This fixes missing sail options at
  Aestrin when other mods leave an empty slot.

## 0.4.2

- **Fisherman's Staysails** fit any inter-mast staysail mount on any boat,
  including stays between lower masts and topmasts.
- All three staysail cuts gain **sheeting and reefing animations** on both tacks
  and can trim past 40° where clearance allows.
- **Mainmast Fisherman's Stays** fit with a topmast installed. Sh'ba gains
  Fisherman's Stays and extra sheet and halyard winch positions.
- Reauthored the **Fisherman's Flying Sail** shape and cloth animations for
  sheeting, hoisting, and striking with tight or eased sheets.
- The Flying Sail now uses the nearest fitted mast aft, and its lines follow the
  moving sail corners.
- **Loose Footed Spritsails** start with sheets 20% pulled in to avoid damage
  with SailDamage.
- **Spritsail topsails** can use connected topmasts on boats without a
  predefined mast layout.
- All three sail families gain **improved light-wind flutter** and the sound of
  flapping canvas.
- **Fixed wind centers** reduce per-frame calculations and improve
  SailwindRigBalance compatibility.

## 0.4.1

- Fixed **spritsail centers of effort staying stale when resizing sails in the
  shipyard**. Centers now refresh after fitting and cloth posing, including
  independent height and width changes for all four cuts.
- Fixed **spritsail furling and unfurling in shipyard previews**, including
  restoring topsails.
- Restored **native mount restrictions for spritsails**. They now follow the
  same fitting restrictions as gaff sails, preventing installation on stays and
  square-only mounts.
- Added **Sh’ba spritsail topsail support**, allowing the mainsail to use a base
  mast while its topsail uses the matching fitted topmast.

## 0.4.0

- Added **Loose Footed Spritsails** with four variations.
- **VirtualCrew can now discover Fisherman's Stays and their fitted sails.**
  Updated sail hinge anchors to preserve correct attachment under the boat
  model.
- **Fisherman's Staysails can now share a mast with gaffs or spritsails whose
  spars cross the staysail cloth**, provided their luffs do not touch or
  overlap.
- Added **two sheet-winch fallback pairs on Brig, three on Sanbuq and two on
  Caelanor**, providing more control positions for crowded sail plans.
- Guarded native control attachment against missing or occupied winch slots,
  preserving existing sail controls while assigning Flying Sail controls.
- Fixed **SailInfo's optional winch coloring during loading** attempting to
  access unavailable winch slots for sails managed by the mod.

## 0.3.1

- **Improved winch placement** for Staysails and Flying Sails, with shared
  position reservations and native controls preferred over fallbacks.
- **Added and refined sheet and halyard fallbacks**, including base-game boat
  halyards and revised Brig, Chronian, Gloriana and Caelanor placements.
  Controls use boat-specific models and measured mounting positions.
- **Sheet fallbacks now account for sail size**, moving farther aft when needed
  as sails grow and retaining valid positions when sails shrink.
- **Staysails can now coexist with square sails on their forward mast** without
  the shipyard rejecting the combination.
- **Rebuilt Fisherman's Stay visuals** with 4 cm rope and metal collars fitted
  to mast surfaces, without inherited donor collision geometry.
- Reduced winch discovery work, temporary allocations and duplicate stay meshes.
- Added purple fallback markers, native-scale control previews and a
  `ForceSheetFallbacks` diagnostic setting.
- Consolidated developer and maintainer tools under **`mss`** and moved
  technical documentation to the local wiki.

## 0.3.0

- **Shipyard Expansion is now optional.** Supported base-game rigs can use
  Fisherman's sails and stays without it. The native shipyard gains page arrows
  for longer rigging lists; fittings that need missing mod parts stay
  unavailable.
- Added **Kakam and Dhow** support and **Gloriana, Chronian and Caelanor**
  support from OldChronian. Dhow uses one stay option for both supported
  mainmast heights.
- Added extra halyard mounting positions on **Sanbuq, Gloriana and Kakam**, and
  placed Kakam's sheet controls near the stern.
- **Flying Sail ropes now follow the game's 3D rope setting**, matching the
  rounded appearance of native ropes when enabled.
- Reworked all four sail meshes and their texture mapping. Sails use plain cloth
  with normal recoloring; SE texture selection is restricted to plain cloth to
  prevent mismatched sail patterns, including on older saved sails.
- Removed forced uniform scaling and the mod's rotation/flip restrictions on
  staysails, leaving those options to the installed shipyard controls.

Experimental spritsails developed between releases are not included in 0.3.0.

## 0.2.2

- Updated texture integration for **Shipyard Expansion 0.12.1**, fixing the
  missing-field exception that interrupted game loading.
- Requires **Shipyard Expansion 0.12.1**.

## 0.2.1

- **Completely reworked sheeting winch and halyard winch placement** for much
  more reasonable and consistent locations, using available native mounting
  points and respecting existing winch use.
- Fixed Fisherman's sail compatibility with **Shroud** from
  [Shattered Seas Expansion](https://github.com/TheOriginOfAllEvil/Shattered-Seas-Expansion),
  including sheet placement and halyard placement on its belaying pins.
- Added **SailInfo hover labels** identifying Fisherman's Flying Sails and
  Staysails when hovering over their sheet and halyard controls.
- Fixed missing halyard placements on both **Cog** mizzen variants by using
  available associated stay winches when the mast's own winch is occupied.
- Corrected floating or tilted **Fisherman's Stay collars** on **Sanbuq** and
  **Baghala**, fitting the collars around their supporting masts.
- Fixed missing **Flying Sail corner knots**.
- Added an optional **winch mounting-point overlay** to help inspect occupied
  and available locations. It is disabled by default; see the
  [diagnostic instructions](Winch-placement-diagnostics#viewing-winch-mounting-points).
- Removed **Leopard support** pending further compatibility work.

## 0.2.0

- **Staysail Mk.C**, with a longer luff and a foot rising toward the aft mast.
- A smaller **Flying Sail** with a trapezoid cut, fixed mast ties, rounded
  billow, revised control ropes and corner knots.
- Corrected sheet-winch placement along measured rails and other solid supports.
- Support for new Baghala and a fix for custom sail sound initialization.
