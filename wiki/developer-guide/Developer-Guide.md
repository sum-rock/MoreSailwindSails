# Developer Guide

Tools and workflows for developing MoreSailwindSails.

- [Asset pipeline](Asset-pipeline) traces a Blender scene through the YAML
  manifest, extractor, serializer and C# reader. Start here to change a bake or
  diagnose a missing section.
- [Adding a new sail family](Adding-a-new-sail-family) walks through Blender
  animation, baking, configuration, fitting, cached ropes and C# integration.
- [Sail definitions and assets](Sail-definitions-and-assets) traces a cut from
  Blender to its saved prefab ID. See
  [runtime YAML](Sail-definitions-and-assets#runtime-yaml) for field names and
  validation.
- [Boat registration](Boats#optional-boat-registration) shows where to add
  shipyard stays and winch placements for a hull.
- [Building and contributing](Building-and-contributing) covers the development
  environment, plugin builds, automated checks, and contributions.
- [Winch placement diagnostics](Winch-placement-diagnostics) covers mounting
  overlays, model previews, forced sheet fallbacks, and surface measurements.
- [mss command](MSS-command) documents the repository CLI, including asset
  baking, boat inspection, fallback halyard generation, installation and
  removal, GitHub releases, Thunderstore packages, decompilation, and log
  following.
