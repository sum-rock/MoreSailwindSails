# Building and contributing

The repository provides a pinned Nix development shell for x86_64 Linux with
.NET 8. The plugin targets `netstandard2.0` and references assemblies from a
local Sailwind installation with BepInEx 5. The plugin build does not require
Shipyard Expansion or a Unity editor installation.

## Set up a checkout

From the repository root:

```sh
nix develop
dotnet tool restore
dotnet restore
```

The initial environment and NuGet restore need network access. The game
directory defaults to `~/.local/share/Steam/steamapps/common/Sailwind`. The
project checks for its game, Unity, BepInEx, and Harmony assemblies there. Use
`-p:SailwindDir="/path/to/Sailwind"` on restore/build commands when your
installation is elsewhere.

## Build and check the plugin

Inside the development shell:

```sh
dotnet csharpier check .
dotnet build -c Release --no-restore
dotnet run --project tests/GeometryChecks -c Release --no-restore
dotnet run --project tests/AssemblyChecks -c Release --no-restore
```

The DLL is written to `src/bin/Release/netstandard2.0/MoreSailwindSails.dll`.
Building does not copy it to the installed game.

GeometryChecks covers calculations and authored configuration, including stay
endpoints, mount identities, fitting dependencies, and saved option behavior.
Boat checks exercise stay-only and controls-only registrations. The mast
hierarchy fixtures cover connected upper sections, ambiguous parents, and cyclic
dependencies.
[Boat registration checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/FishermansStay/ProfileChecks.cs)
·
[Fitted mast checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/LooseFootedSpritsail/FittingChecks.cs)

Control checks cover neutral fitted-span projection, fallback boundaries and
retention, donor selections and mounting depths, authored sheet/halyard
profiles, and preview transforms and position grouping. AssemblyChecks inspects
the installed game signatures and the compiled mod's integration structure,
including shared consumer wiring, native-binding handoff, physical mast array
preservation, and diagnostic preview structure. Its startup configuration checks
use temporary BepInEx files to check defaults, overrides, and isolation from
live reloads. Sail checks also cover authored animation, wind-center fitting,
reefing, spritsail integration and
[Topsail Gaff registration](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/TopsailGaff/TopsailGaffRegistrationChecks.cs).
[Spencer geometry](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/SpencerChecks.cs)
and
[assembly checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/SpencerChecks.cs)
cover the fifth family.
[Prefab checks](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/tests/AssemblyChecks/Shared/SailPrefabChecks.cs)
inspect construction order and controller wiring across all five families. They
also flag changes to the native scripts' serialized Unity object references. The
[controller builder](Sail-definitions-and-assets#sail-prefab-construction)
checks the actual cloned objects during registration. These suites do not run a
Unity scene.

The
[project](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/MoreSailwindSails.csproj)
embeds the checked-in `.sail.yaml` and `.family.yaml` definitions, binary meshes
and PNGs directly. C# 11 and the build-only PolySharp package supply required
member support on `netstandard2.0`. The
[ILRepack target](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/ILRepack.targets)
merges YamlDotNet into the plugin and makes the parser types internal. Use the
single DLL from `src/bin/Release/netstandard2.0/`. The intermediate assembly in
`obj/` precedes the merge.

The
[definition checks](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/AssemblyChecks/Shared/DefinitionChecks.cs)
exercise the runtime YAML reader and verify that the plugin has no external
YamlDotNet reference. To exercise discovery of an additional cut and its shared
struck asset, run `uv run python tests/AssemblyChecks/check_extra_cut.py`. The
[fixture](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/tests/AssemblyChecks/check_extra_cut.py)
builds a temporary project copy.

After changing a scene, bake manifest, extractor or serializer,
[check the affected assets](MSS-command#asset-baking) and regenerate changed
outputs before rebuilding. Check the shared struck bake separately if it is
affected. The [asset pipeline](Asset-pipeline) explains which inputs each stage
reads and how to check the generated files. See
[Sail definitions and assets](Sail-definitions-and-assets) for how the registry
matches them to cuts.

For a different game location, pass the MSBuild property to both test projects
and pass the same directory as the AssemblyChecks runtime argument. For example:

```sh
dotnet restore -p:SailwindDir="/path/to/Sailwind"
dotnet build -c Release --no-restore -p:SailwindDir="/path/to/Sailwind"
dotnet run --project tests/GeometryChecks -c Release --no-restore -p:SailwindDir="/path/to/Sailwind"
dotnet run --project tests/AssemblyChecks -c Release --no-restore -p:SailwindDir="/path/to/Sailwind" -- "/path/to/Sailwind"
```

For Python tooling changes, use `uv sync --locked`, `uv run pytest`, and
`ruff format --check .` inside the same shell. Installation and release commands
are separate maintainer operations; use the build commands above to produce a
local DLL.

## Check documentation changes

Inside the same pinned development shell, format and check each changed Markdown
file. For example:

```sh
prettier --write wiki/controls/Controls.md
prettier --check wiki/controls/Controls.md
git diff --check
```

Review the diff, page links, heading anchors, and source paths at their cited
revisions. Wiki page links use page names such as `Controls`, even though the
local Markdown files are grouped in directories. Documentation-only changes
normally need these checks rather than a plugin build. Describe actual checks
and results in the change description.

## Code and documentation conventions

[AGENTS.md](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/AGENTS.md)
records the repository guidance at this revision; consult the checkout's current
file when contributing.

- Prefer named arguments and straightforward code paths. Keep save identities
  compatible with the last tagged release and avoid patching external
  dependencies.
- Prefer one class per file with a comment describing its responsibility. Keep
  request structs, enums, and interfaces with their primary consumer rather than
  scattering simple contracts across separate files.
- Group patches by target at the owning module’s root. Keep cross-mod patches in
  the flat `Compatibility/` directory unless they belong to a single feature.
- Keep sail and stay implementations in `Internal/`, with configuration in a
  sibling `Configuration/` directory. Families with multiple cuts keep meshes
  and textures in `Internal/Bakes/`. The current sail registry reads cut records
  from `Configuration/`.
- Share fitting, flutter and rope code under `Sails/Utils/`. Boat registration
  and control placement have their own top-level modules.
- Ground wiki explanations in code and link the relevant sources. Focus on
  reusable modding knowledge and examples. README and wiki edits each require an
  explicit request; publishing the wiki is a separate operation.
- Write commit subjects in the present tense and use the body to explain why the
  change was needed and what it solves.

## Contributing changes

Submit changes through the
[repository](https://github.com/sum-rock/MoreSailwindSails). Explain the
behavior changed and the checks run. Bug reports in the
[issue tracker](https://github.com/sum-rock/MoreSailwindSails/issues) should
include the affected boat or sail, game/mod versions, and steps to reproduce.
Keep proprietary game assemblies and extracted assets out of contributions.

The [mss command](MSS-command) provides asset baking, geometry inspection, local
installation, release publication, decompilation, and log following.
Installation and publication are explicit operations; the build commands above
produce a local DLL without performing either.

## Source

- [Pinned development environment](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/flake.nix)
- [Plugin target and assembly references](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/MoreSailwindSails.csproj)
- [AssemblyChecks entry point](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/tests/AssemblyChecks/Program.cs)
- [Fitted-span cases](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/Controls/SheetSpanChecks.cs)
- [Authored sheet profiles](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/Controls/NativeSeatProfileChecks.cs)
  and
  [halyard profiles](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/Controls/HalyardProfileChecks.cs)
- [Consumer interface checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/Controls/SailControlInterfaceChecks.cs)
- [Startup configuration checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/Controls/SheetFallbackConfigurationChecks.cs)
- [Diagnostic structure checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/AssemblyChecks/Utils/WinchDiagnosticChecks.cs)
- [Python tooling and test configuration](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/pyproject.toml)

For the sail checks, see the
[geometry suite entry point](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/tests/GeometryChecks/Program.cs)
and
[assembly suite entry point](https://github.com/sum-rock/MoreSailwindSails/blob/428406b401c06de5abd76a380bdf4b5b8bf5b6b4/tests/AssemblyChecks/Program.cs).
