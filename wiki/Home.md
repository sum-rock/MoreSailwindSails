# Sailwind rigging modding reference

This wiki explains how to identify boat rigging, add custom stays, build sail
shapes and physics, and connect shipyard options and controls. It is for
Sailwind modders, with MoreSailwindSails as a working example.

The sail, control and developer references follow
[revision `7ce7272`](https://github.com/sum-rock/MoreSailwindSails/blob/7ce7272ec738c38516218c1e138bd82fd4590fb8/src/Plugin.cs)
(plugin metadata **0.5.0**). They include changes since the tagged release. See
the [changelog](Changelog) for released features.

## Find an answer

| I want to…                                              | Start here                                                  |
| ------------------------------------------------------- | ----------------------------------------------------------- |
| Look up a boat's mast and stay indexes                  | [Boat reference](Boats)                                     |
| Identify connected masts and register optional fittings | [Boat rigging and registration](Boats#fitted-mast-sections) |
| Browse the sail families                                | [Sail reference](Sails)                                     |
| Understand Staysail IDs, shape, physics, and assets     | [Fisherman's Staysails](Fishermans-Staysails)               |
| Understand Flying Sail IDs, shape, physics, and assets  | [Fisherman's Flying Sails](Fishermans-Flying-Sails)         |
| Understand Fisherman's Stay configuration               | [Fisherman's Stay](Fishermans-Stay)                         |
| Understand control placement and ownership              | [Controls reference](Controls)                              |
| Look up fallback donors and mounting measurements       | [Fallback winch templates](Fallback-winch-templates)        |
| Inspect winch positions or capture a fallback contact   | [Winch placement diagnostics](Winch-placement-diagnostics)  |
| Check a mapping against my installed game               | [Boat inspection command](MSS-command#boat-inspection)      |
| Build this mod or contribute a correction               | [Developer Guide](Developer-Guide)                          |

For Loose Footed Spritsail cuts, fitting, reefing, and sailing behavior, see
[Loose Footed Spritsails](Loose-Footed-Spritsails).

For the eight [Topsail Gaffs](Topsail-Gaffs), see the cut IDs, ringtail reefing
stages and native controls.

## Controls

- [How winches are placed](How-winches-are-placed): native positions, authored
  fallbacks, fitted sail spans, occupancy, and shared reservations for stays,
  Flying Sails, and spritsails.
- [Fallback winch templates](Fallback-winch-templates): donor array indexes,
  per-pair sheet templates, halyard templates, mounting frames, and runtime
  clones.
- [Winch placement diagnostics](Winch-placement-diagnostics): overlay colors,
  native-scale model previews, forced sheet fallbacks, and surface captures.

## Developer Guide

- [Building and contributing](Building-and-contributing): environment setup,
  builds, automated checks, and contributions.
- [mss command](MSS-command): asset tools, boat inspection, fallback generation,
  installation and removal, releases, decompilation, and logs.

## What the references describe

The boat pages cover objects used by this mod's stay definitions. Each page
separates installed object names and providers from authored parent
relationships and custom stay mappings. They are a reference for those fittings,
not a complete inventory of every object on a boat.

The boat pages record the game and mod versions and inspection date for each
asset inventory. Their stay definitions and control ancestry link to the source
at `ddeb05d` (plugin **0.5.0**). Available parts can change between versions;
the [boat inspection command](MSS-command#boat-inspection) can check supported
boats against your installation.

For player instructions, see the
[project README](https://github.com/sum-rock/MoreSailwindSails#readme).
