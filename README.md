# MoreSailwindSails

<!-- prettier-ignore -->
> [!IMPORTANT]
> **AI Disclosure**
>
> As a modern software engineer, I embrace the tools available to me to
> continually refine my craft and produce high-quality work efficiently and
> effectively. AI is one of those tools. I use it to interrogate existing code,
> assist in authoring new code, explore alternative approaches, and critically
> evaluate solutions. The engineering decisions, direction, and responsibility
> for the resulting work remain my own.

## Overview

<img align="right" src="thunderstore/icon.png" width="112" alt="A trawler under a cream spritsail and orange mizzen">

MoreSailwindSails adds four sail families to Sailwind.

- **Fisherman's Staysails** come in three cuts and hang from a stay between two
  masts.
- **Fisherman's Flying Sail** hoists from the deck and uses the next mast aft
  for support.
- **Loose Footed Spritsails** fit on one mast. A diagonal wooden spar supports
  the sail. Two of the four cuts include a topsail.
- **Topsail Gaffs** come in four cuts, each available with or without a ringtail
  for extra sail area aft.

<p align="center">
  <a href="images/dark-sails-broadside.jpg"><img src="images/dark-sails-broadside.jpg" width="32%" alt="Dark sails seen broadside in low light"></a>
  <a href="images/pale-sails-at-sea.jpg"><img src="images/pale-sails-at-sea.jpg" width="32%" alt="Pale sails on a two-masted boat at sea"></a>
  <a href="images/blue-trimmed-hull.jpg"><img src="images/blue-trimmed-hull.jpg" width="32%" alt="Blue-trimmed hull heeling under dark sails"></a>
  <br>
  <a href="images/red-hull-from-astern.jpg"><img src="images/red-hull-from-astern.jpg" width="32%" alt="Red hull and white sails viewed from astern"></a>
  <a href="images/sails-at-sunset.jpg"><img src="images/sails-at-sunset.jpg" width="32%" alt="Sails silhouetted against the setting sun"></a>
  <a href="images/sailing-by-cliffs.jpg"><img src="images/sailing-by-cliffs.jpg" width="32%" alt="White sails set against coastal cliffs"></a>
  <br>
  <a href="images/long-bowsprit.jpg"><img src="images/long-bowsprit.jpg" width="32%" alt="Two-masted boat with a long bowsprit and cream sails"></a>
  <a href="images/staysail-underway.jpg"><img src="images/staysail-underway.jpg" width="32%" alt="Boat under way with a staysail between its masts"></a>
  <a href="images/single-mast.jpg"><img src="images/single-mast.jpg" width="32%" alt="Single-masted boat carrying a tall dark sail"></a>
  <br>
  <a href="images/white-hull-broadside.jpg"><img src="images/white-hull-broadside.jpg" width="32%" alt="White three-masted boat with blue trim seen broadside"></a>
  <a href="images/gaffs-by-the-coast.jpg"><img src="images/gaffs-by-the-coast.jpg" width="32%" alt="Two-masted wooden boat under topsail gaffs near a rocky coast"></a>
  <a href="images/green-sails-at-sea.jpg"><img src="images/green-sails-at-sea.jpg" width="32%" alt="Three-masted boat with green sails and an orange-trimmed hull"></a>
</p>

**Current version:** 0.6.0. See the [changelog](wiki/Changelog.md).

[Installation](#requirements-and-installation) ·
[Fisherman's sails](#fishermans-sail) · [Spritsails](#spritsail) ·
[Topsail Gaffs](#topsail-gaffs)

## Fisherman's Sail

### Fitting a staysail

1. At the shipyard, select a stay that joins two different masts and can carry a
   sail. Base-game and modded stays both work, on any boat with suitable
   rigging.
2. Open **Staysails** and choose a **Fisherman's Staysail**. The bottom edge
   slopes down toward the stern on Mk.A, runs level on Mk.B, and rises on Mk.C.
   Mk.C also has a longer front edge.
3. Adjust the size to fit. A staysail hung from a topmast can extend down the
   lower mast. It can share the forward mast with square sails. If another sail
   also has its front edge on that mast, leave a gap between the two edges.

### Boats with extra Fisherman's Stays

The following boats also have **Fisherman's Stays** in the shipyard's **Stays**
menu. To add one, choose the option that matches your fitted masts. A lower stay
can be used with topmasts installed. Each Fisherman's Stay can carry one
Fisherman's or base-game staysail.

| Boats                             | What you need for the extra stays                                                          |
| --------------------------------- | ------------------------------------------------------------------------------------------ |
| Brig, Junk, Jong, Sanbuq, Baghala | Base game. Shipyard Expansion adds more mast combinations on some boats.                   |
| Cog, Kakam, Dhow                  | Shipyard Expansion supplies the required rigging.                                          |
| Shroud                            | [Shattered Seas Expansion](https://github.com/TheOriginOfAllEvil/Shattered-Seas-Expansion) |
| Sh'ba                             | Shattered Seas Small                                                                       |
| Gloriana, Chronian, Caelanor      | OldChronian                                                                                |

### Using the Flying Sail

At the shipyard, select a mast with another mast behind it. Open **Other** and
choose **Fisherman's Flying Sail**. The nearest fitted mast aft supports the
sail. For example, on a three-masted boat, a Flying Sail on the foremast uses
the mainmast. You can hoist or lower it with the sheets tight or eased.

## Spritsail

Mk.A and Mk.B carry a mainsail only. Mk.C and Mk.D include a topsail.

### Fitting a spritsail

1. At the shipyard, select a mast that accepts **Other** sails. Stays and
   square-only mounts cannot carry a spritsail.
2. Open **Other**, choose a **Loose Footed Spritsail**, and adjust its height,
   width and position. Leave room for the sail and its controls.
3. For Mk.C or Mk.D, leave room above the mainsail for the topsail. A connected
   topmast can provide that space on base-game or modded boats.

New spritsails start with the sheets 20% pulled in. You can ease them fully. On
Mk.C and Mk.D, the topsail comes down when you reef the sail by 20%.

### Bad tack

When the wind presses the cloth against the spar, the spritsail produces 10%
less force. A notice appears for 30 seconds. With Shipyard Expansion, you can
flip the sail at the shipyard to switch which tack gets the penalty.

To hide the notice, set `ShowSpritsailBadTackNotice` to `false` under
`[Interface]` in `BepInEx/config/com.august.moresailwindsails.cfg`.

### Price and sailing performance

For the same sail area, a spritsail costs about **20% less than a gaff** and
**25% less than a junk sail**. The price includes the topsail on Mk.C and Mk.D.
On the good tack, a spritsail's basic power falls between a gaff and a junk sail
of the same area.

## Topsail Gaffs

### Fitting a Topsail Gaff

1. At the shipyard, select a mast, open **Gaff** and choose a **Topsail Gaff**.
   Mk.A, Mk.B, Mk.C and Mk.D all carry a topsail.
2. For a ringtail, choose the version ending in **R**, such as Mk.AR. The
   ringtail extends behind the mainsail, so leave room for it to swing clear of
   the rigging.
3. Adjust the sail's height, width and position. Leave room above the mainsail
   for the topsail. A connected topmast can provide the extra height.

### Trimming and reefing

Use the same center sheet and reefing control as the base game's Full Gaff. One
line reefs the panels in stages. The percentages below show how far to reef from
fully set.

| Version                    | Ringtail down | Topsail down | Mainsail starts reefing |
| -------------------------- | ------------- | ------------ | ----------------------- |
| Mk.A, Mk.B, Mk.C, Mk.D     | —             | 20%          | After 25%               |
| Mk.AR, Mk.BR, Mk.CR, Mk.DR | 20%           | 45%          | After 50%               |

For example, reef Mk.AR by 20% to take down just the ringtail. The topsail and
mainsail stay fully set.

## Controls (winches, belaying pins and fife rails)

Fisherman's sails and spritsails use the boat's available winch positions first.
Some boats have extra positions for crowded sail plans. Topsail Gaffs use only
the boat's standard gaff controls. If a sheet or halyard hangs loose or
disappears into the deck, there may be no free spot for its winch. Include your
boat and sail plan when
[reporting a missing line](https://github.com/sum-rock/MoreSailwindSails/issues).

## Requirements and installation

**Use at your own risk.** This mod is provided as-is, without warranty. I am not
responsible for damage, data loss, or other issues affecting your computer,
game, or save files from using this mod. Back up your saves before installing.

**BepInEx 5 is required.** The mod was developed with Sailwind 1.0.7 and BepInEx
5.4.23.5.

**Optional mods**

- **Shipyard Expansion 0.13.1** adds rigging options and lets you flip
  spritsails.
- **SailInfo 1.2.1** adds control labels and sail information.
- **Shattered Seas Expansion 1.3.1**, **Shattered Seas Small 1.4.0**, and
  **OldChronian 0.6.0** provide the modded boats listed under
  [Boats with extra Fisherman's Stays](#boats-with-extra-fishermans-stays).

### Installing

1. With BepInEx 5 installed, close Sailwind.
2. Download `MoreSailwindSails.dll` from the
   [releases page](https://github.com/sum-rock/MoreSailwindSails/releases).
3. In your Sailwind folder, put the DLL in `BepInEx/plugins/MoreSailwindSails/`.
   Create the folder if needed.
4. Launch the game and visit a shipyard to fit your sails.

### Updating

Back up your save and close Sailwind. Replace the old DLL and keep only one copy
in `BepInEx/plugins/`. Your fitted Fisherman's sails and stays keep their saved
selections. If you're updating from 0.3.0, some winches may move. Older
patterned sails use plain cloth with Shipyard Expansion.

### Reporting a problem

Include your boat, fitted masts, mod versions, steps to reproduce the problem,
and `BepInEx/LogOutput.log`. A screenshot helps with fitting or rigging issues.
[Report a problem](https://github.com/sum-rock/MoreSailwindSails/issues).

## Removing the mod

At a shipyard, remove all sails added by the mod. Take down any other sails
hanging from Fisherman's Stays, then remove the stays. Save your game. Repeat
for each save you plan to use, then close Sailwind and delete
`MoreSailwindSails.dll` from your plugins folder.

For building the mod, technical details and testing notes, see the
[Developer Guide](wiki/developer-guide/Building-and-contributing.md).
