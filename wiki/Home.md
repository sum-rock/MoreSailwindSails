# Sailwind rigging modding reference

This wiki explains how to identify boat rigging, add custom stays, build sail
shapes and physics, and connect shipyard options and controls. It is for
Sailwind modders, with MoreSailwindSails as a working example.

This reference covers
[source revision `428406b`](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/src/Plugin.cs)
(**0.6.0**, in development). The [changelog](Changelog) covers published
releases through **0.5.0**.

## Find an answer

| I want to…                                              | Start here                                                  |
| ------------------------------------------------------- | ----------------------------------------------------------- |
| Look up a boat's mast and stay indexes                  | [Boat reference](Boats)                                     |
| Identify connected masts and register optional fittings | [Boat rigging and registration](Boats#fitted-mast-sections) |
| Browse the sail families                                | [Sail reference](Sails)                                     |
| Understand Staysail IDs, shape, physics, and assets     | [Fisherman's Staysails](Fishermans-Staysails)               |
| Understand Flying Sail IDs, shape, physics, and assets  | [Fisherman's Flying Sails](Fishermans-Flying-Sails)         |
| Compare spritsail cuts and bad tack                     | [Loose Footed Spritsails](Loose-Footed-Spritsails)          |
| Look up ringtail reefing stages                         | [Topsail Gaffs](Topsail-Gaffs)                              |
| Rig a loose-footed gaff with paired sheets              | [Spencer](Spencer)                                          |
| Bake a Blender scene into a mesh and canvas texture     | [Asset pipeline](Asset-pipeline)                            |
| Implement a new sail family from Blender to C#          | [Adding a new sail family](Adding-a-new-sail-family)        |
| Add a cut or diagnose a missing prefab                  | [Sail definitions and assets](Sail-definitions-and-assets)  |
| Understand Fisherman's Stay configuration               | [Fisherman's Stay](Fishermans-Stay)                         |
| Understand control placement and ownership              | [Controls reference](Controls)                              |
| Look up fallback donors and mounting measurements       | [Fallback winch templates](Fallback-winch-templates)        |
| Inspect winch positions or capture a fallback contact   | [Winch placement diagnostics](Winch-placement-diagnostics)  |
| Check a mapping against my installed game               | [Boat inspection command](MSS-command#boat-inspection)      |
| Build this mod or contribute a correction               | [Developer Guide](Developer-Guide)                          |

## Controls

- [How winches are placed](How-winches-are-placed) explains how stays, Flying
  Sails, Spencers and spritsails share native and fallback positions.
- [Fallback winch templates](Fallback-winch-templates) lists donor slots,
  mounting measurements and clone ownership.
- [Winch placement diagnostics](Winch-placement-diagnostics) explains the
  overlay, model previews, forced sheet fallbacks and surface captures.

## Developer Guide

- [Asset pipeline](Asset-pipeline) follows a scene through Blender extraction,
  Python serialization and loading in Unity.
- [Building and contributing](Building-and-contributing) covers environment
  setup, builds and automated checks.
- [The mss command](MSS-command) covers asset tools, boat inspection, fallback
  generation, installation, GitHub releases and Thunderstore packages.

## What the references describe

The linked code and configuration are the source of truth for fitting rules,
saved identities and controls. The [boat reference](Boats) distinguishes
authored mappings from historical inspections. Serialized object IDs and part
labels belong to the installations recorded on those pages. Use
[boat inspection](MSS-command#boat-inspection) to compare supported hulls with
another installation.

For player instructions, see the
[project README](https://github.com/sum-rock/MoreSailwindSails#readme).
