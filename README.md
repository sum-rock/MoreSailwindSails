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

MoreSailwindSails adds three sail families to Sailwind.

- **Fisherman's Staysails** come in three cuts and hang from a stay between two
  masts.
- **Fisherman's Flying Sail** hoists from the deck and uses the next mast aft
  for support.
- **Loose Footed Spritsails** fit on one mast. A diagonal wooden spar supports
  the sail. Two of the four cuts include a topsail.

**Current release:** 0.4.2. See the [changelog](wiki/Changelog.md).

[Installation](#requirements-and-installation) ·
[Fisherman's sails](#fishermans-sail) · [Spritsails](#spritsail)

## Fisherman's Sail

<p align="center">
  <a href="images/junk-fishermans-sail.png"><img src="images/junk-fishermans-sail.png" width="32%" alt="Junk with a Fisherman's Staysail set between its masts, viewed from above"></a>
  <a href="images/chronian-fishermans-staysail.png"><img src="images/chronian-fishermans-staysail.png" width="32%" alt="Chronian with a Fisherman's Staysail"></a>
  <a href="images/shroud-fishermans-sails.png"><img src="images/shroud-fishermans-sails.png" width="32%" alt="Fisherman's sails fitted to Shroud, viewed from alongside near shore"></a>
  <br>
  <a href="images/caelanor-fishermans-staysail.png"><img src="images/caelanor-fishermans-staysail.png" width="32%" alt="Caelanor with a Fisherman's Staysail set between its masts at sea"></a>
  <a href="images/sailinfo-staysail-halyard-label.png"><img src="images/sailinfo-staysail-halyard-label.png" width="32%" alt="SailInfo hover label identifying a Fisherman's Staysail halyard"></a>
  <a href="images/fishermans-staysail-at-sea.png"><img src="images/fishermans-staysail-at-sea.png" width="32%" alt="Fisherman's Staysail between two masts, viewed from astern at sea"></a>
</p>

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

<p align="center">
  <a href="images/baghala-spritsail.png"><img src="images/baghala-spritsail.png" width="32%" alt="Baghala fitted with spritsails"></a>
  <a href="images/cog-spritsail.png"><img src="images/cog-spritsail.png" width="32%" alt="Cog fitted with spritsails"></a>
  <a href="images/junk-spritsail.png"><img src="images/junk-spritsail.png" width="32%" alt="Junk fitted with spritsails"></a>
  <br>
  <a href="images/kakam-spritsail.png"><img src="images/kakam-spritsail.png" width="32%" alt="Kakam fitted with spritsails"></a>
  <a href="images/brig-spritsail.png"><img src="images/brig-spritsail.png" width="32%" alt="Brig fitted with spritsails"></a>
  <a href="images/sanbuq-spritsail.png"><img src="images/sanbuq-spritsail.png" width="32%" alt="Sanbuq fitted with spritsails"></a>
</p>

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

## Controls (winches, belaying pins and fife rails)

The sails use the boat's available winch positions first. Some boats have extra
positions for crowded sail plans. If a sheet or halyard hangs loose or
disappears into the deck, there may be no free spot for its winch. Include your
boat and sail plan when
[reporting a missing line](https://github.com/sum-rock/MoreSailwindSails/issues).

## Requirements and installation

**Use at your own risk.** This mod is provided as-is, without warranty. I am not
responsible for damage, data loss, or other issues affecting your computer,
game, or save files from using this mod. Back up your saves before installing.

**BepInEx 5 is required.** The mod was developed with Sailwind 0.40.1 and
BepInEx 5.4.23.5.

**Optional mods**

- **Shipyard Expansion 0.12.2** adds rigging options and lets you flip
  spritsails.
- **SailInfo 1.2.1** adds control labels and sail information.
- **Shattered Seas Expansion 0.1.3**, **Shattered Seas Small**, and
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
