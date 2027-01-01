# mss command

`mss` is the repository's Python CLI for asset authoring, installed-boat
inspection and maintainer workflows. Its entry point is declared in
`pyproject.toml` and commands are registered in `tools/cli.py`; boat inspection
is implemented in `tools/inspection.py`.

The asset commands follow
[revision `a4eea8a`](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/cli.py).
Other commands follow revision `3ab3488` (plugin metadata **0.6.0**).

## Running mss

From the repository root:

```sh
./mss --help
```

The `./mss` wrapper enters the pinned Nix environment and runs the CLI with its
locked Python dependencies. It handles environment setup for these commands. The
environment supplies Python, uv, Blender, .NET, Git, GitHub CLI, ILSpy, and GNU
tail. Every command and subcommand accepts `--help`.

| Command                        | Purpose                                                   | Output or effect                                                     |
| ------------------------------ | --------------------------------------------------------- | -------------------------------------------------------------------- |
| `assets bake`                  | Bake sail models                                          | Writes a binary mesh and a PNG                                       |
| `assets inspect`               | Validate an existing mesh                                 | Prints the kind, part count, animation samples and section data      |
| `bake`                         | Alias for `assets bake`                                   | Same bake commands and options                                       |
| `inspect-boat`                 | List registered mast and stay identities                  | Prints a table without modifying the installation                    |
| `generate-fallback-halyards`   | Find candidate winch positions in installed boat geometry | Emits C# definitions to stdout or a file                             |
| `install`                      | Rebuild and install the plugin                            | Replaces the game copy and any distinct active Doorstop profile copy |
| `uninstall`                    | Remove the base mod                                       | Deletes only `BepInEx/plugins/MoreSailwindSails`                     |
| `release`                      | Prepare and publish a release                             | Updates the checkout, builds, then confirms tagging and publication  |
| `publish thunderstore`         | Package a tagged release                                  | Builds a ZIP and optionally publishes it to Thunderstore             |
| `decompile`                    | Refresh a local game-code reference                       | Writes a decompiled snapshot outside the repository                  |
| `logs bepinex` / `logs player` | Follow game logs                                          | Displays recent lines and continues until Ctrl+C                     |

Commands that accept `--game-dir` default to
`~/.local/share/Steam/steamapps/common/Sailwind`. Options belong to the command
that declares them; there is no global `--game-dir` option.

## Asset baking

Blender runs in background mode with factory startup settings and automatic
script execution disabled. `assets --blender PATH` selects an alternative
Blender executable; it defaults to `blender` on `PATH`.

```sh
./mss assets bake flying_sail
./mss assets bake staysail --cut B --check
./mss bake gaff --cut AR --check
./mss bake gaff_struck --check
./mss assets bake loose_foot_spritsail --cut D --check
./mss assets --blender /path/to/blender bake staysail --cut C
```

### Editable assets

Edit the existing Blender files under `assets/`. The
[catalog](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/extraction/catalog.py)
discovers version 3 manifests at `assets/*/*.bake.yaml`. Each manifest's
`command` defaults to its `kind`. The [asset pipeline](Asset-pipeline) explains
how to reuse a kind under a different command. The linked manifests list the
exact source files, object names and animation frames. Use `./mss bake --help`
to list the available commands.

| Manifest                                                                                                                                                            | Deployed or static bake | Accepted cuts              | Separate struck bake          |
| ------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------- | -------------------------- | ----------------------------- |
| [Flying Sail](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/flying_sail/FishermansFlyingSail.bake.yaml)        | `flying_sail`           | —                          | —                             |
| [Staysail](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/staysails/FishermansStaysail.bake.yaml)               | `staysail`              | A, B, C                    | `staysail_struck`             |
| [Spritsail](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/loose_foot_spritsail/LooseFootedSpritsail.bake.yaml) | `loose_foot_spritsail`  | A, B, C, D                 | `loose_foot_spritsail_struck` |
| [Topsail Gaff](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/topsail_gaff/TopsailGaff.bake.yaml)               | `gaff`                  | A, AR, B, BR, C, CR, D, DR | `gaff_struck`                 |
| [Spencer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/assets/spencer/Spencer.bake.yaml)                             | `spencer`               | —                          | `spencer_struck`              |

The `staysail` command bakes the sail. The
[Fisherman's Stay](Fishermans-Stay#donor-geometry) that can carry it uses the
boat's donor geometry at runtime and needs no Blender bake.

Only multi-cut commands accept `--cut`. Cut keys are case-insensitive and
default to A. A struck bake is shared across cuts. Run its command separately
when editing the gathered sail.

### Output and comparison

The
[runner](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/runner.py)
resolves the source and starts Blender. Blender resolves the same manifest,
extracts the scene and writes temporary JSON and a PNG. Back in project Python,
the
[serializer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/base_serializer.py)
validates the asset and the
[writer](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/serializer/writer/writer.py)
packs an MSS2 mesh. By default, the runner writes the mesh and its companion PNG
to `src/Sails/<family>/Internal/Bakes/`.

For example, `./mss bake gaff --cut AR` writes
`TopsailGaffMkARBakedAsset.g.mesh` and `TopsailGaffMkAR.png`. The texture name
drops the trailing `BakedAsset` or `BakedMesh`. Use `--output` to redirect a
bake. The following commands write and then check `/tmp/example.g.mesh` and
`/tmp/example.png`.

```sh
./mss bake spencer --output /tmp/example.g.mesh
./mss bake spencer --output /tmp/example.g.mesh --check
```

`--check` still runs Blender. It leaves the destination files unchanged and
fails if an expected file is missing or differs. See
[Sail definitions and assets](Sail-definitions-and-assets) for the resource
names the plugin expects.

### Inspect a mesh

```sh
./mss assets inspect src/Sails/Spencer/Internal/Bakes/SpencerMkABakedAsset.g.mesh
```

[Inspection](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/inspection.py)
reads the existing mesh without starting Blender. It verifies the header,
section directory, payload length and SHA-256 digest, then reports parts and
animation data. Use `bake --check` to compare against the source scene and
include the texture.

## Boat inspection

`inspect-boat BOAT` lists the mast and stay indexes registered for a boat in the
installed assets. It prints a table sorted by index, with the option label (or
object name when no option exists), asset file, and `Mast` object ID. This
inventory helps verify the [boat reference](Boats) and identify rigging parts.

```sh
./mss inspect-boat brig
./mss inspect-boat brig --native-only
./mss inspect-boat baghala --game-dir /path/to/Sailwind
```

| Option                 | Behavior                                                               |
| ---------------------- | ---------------------------------------------------------------------- |
| `--game-dir DIRECTORY` | Select the installed game; defaults to the game directory listed above |
| `--native-only`        | Exclude Shipyard Expansion parts and changes                           |

Supported names are `brig`, `junk`, `jong`, `sanbuq`, `baghala`, `cog`, `kakam`,
and `dhow`, with `large_dhow` as an alias for `baghala`. Names are
case-insensitive. Installed SE additions are included by default. Shattered Seas
and OldChronian boats are outside the supported profiles. The inspection tool
and halyard generator resolve these names through the boat catalog and read the
mast ancestry from the corresponding Controls definition. The CLI has its own
list of accepted boat names.
[Profile reader](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/halyards/profiles.py)

The command reads assets without modifying the installation or exporting meshes.
Its output describes serialized assets and the reader's SE adaptations, not live
game state. Missing assets, incomplete SE installations, and ambiguous
registered mast indexes produce an error on stderr and a nonzero exit status,
without printing a partial inventory.

The index is `Mast.orderIndex`, not a shipyard menu position. The asset file and
object ID together identify the serialized `Mast` component; names alone can be
shared by different objects. The inventory includes registered rigging, rather
than every object present in an asset bundle.

## Fallback halyard generation

`generate-fallback-halyards BOAT` reads installed boat geometry and searches the
physical base masts for clear winch positions at or above each usable native
reef-winch template’s height. It emits `HalyardFallbackSeat` entries containing
contact points, normals, offsets, and template indexes. It reads the
installation without modifying game assets or automatically editing the plugin's
configuration.

```sh
./mss generate-fallback-halyards brig --mast 5
./mss generate-fallback-halyards baghala --native-only --output /tmp/baghala-halyards.cs
```

Supported boat names are `brig`, `junk`, `jong`, `sanbuq`, `baghala`, `cog`,
`kakam`, and `dhow`; `large_dhow` is an alias for `baghala`. Names are
case-insensitive. Mod-added boats such as Shroud and the OldChronian boats are
outside this generator's supported profiles.

| Option                 | Behavior                                                                                  |
| ---------------------- | ----------------------------------------------------------------------------------------- |
| `--game-dir DIRECTORY` | Select the installed game to inspect                                                      |
| `--native-only`        | Exclude Shipyard Expansion parts and changes                                              |
| `--mast INTEGER`       | Restrict the search to one configured physical base mast ID                               |
| `--output FILE`        | Write definitions to this file instead of stdout                                          |
| `--clearance FLOAT`    | Minimum winch clearance in metres; default `0.01`                                         |
| `--height-range FLOAT` | Maximum distance upward along the mast from each reference winch in metres; default `2.0` |

The search begins at each reference height and moves upward along the mast in 2
cm steps. It tries the available native reef-winch templates until it finds a
clear seat. Clearance and height range must be finite and nonnegative. Without
`--mast`, the command evaluates configured base masts; native-only coverage
omits absent SE masts. Installed SE assets are included when present unless
`--native-only` is set. An incomplete SE installation can prevent inspection.

Definitions go to stdout and progress or failures go to stderr. Output includes
input asset hashes and comments identifying unresolved masts. If any requested
mast remains unresolved, the command returns failure **after retaining the valid
definitions** in its output. Review those definitions before adding them to boat
control configuration. [How winches are placed](How-winches-are-placed) explains
how the runtime allocator uses authored fallbacks.

Use [surface capture and model previews](Winch-placement-diagnostics) when
authoring measured positions or inspecting the resulting mounting frame.
Captured positions can supplement generator output; the runtime configuration
determines which definitions are used.

## Local installation

```sh
./mss install --game-dir /path/to/Sailwind
```

With Sailwind closed, `install` checks for `BepInEx/plugins`, rebuilds the
plugin in Release against the selected installation, and copies the DLL to:

```text
<Sailwind>/BepInEx/plugins/MoreSailwindSails/MoreSailwindSails.dll
```

If `doorstop_config.ini` enables a target ending in
`core/BepInEx.Preloader.dll`, the installer also uses that profile's `plugins`
directory when it differs from the game's. All target plugin directories must
exist before the build. The installer stages the same DLL in each destination
and rolls back completed replacements if a later replacement fails.

It creates the plugin subdirectory if needed and replaces the destination DLL
without a confirmation prompt. The build uses
`dotnet build -c Release -t:Rebuild` and the selected `SailwindDir`. This
command does not run the check suites;
[Building and contributing](Building-and-contributing) lists them.

## Local uninstallation

```sh
./mss uninstall --game-dir /path/to/Sailwind
```

With Sailwind closed, `uninstall` deletes the entire
`BepInEx/plugins/MoreSailwindSails` directory without a confirmation prompt. It
leaves saves, configuration, other plugins and any separate Doorstop profile
copy intact. If MSS is already absent, the command reports `Not installed` and
succeeds. The selected game's `BepInEx/plugins` directory must exist. A symlink
at the mod directory is removed without deleting its target.

## Release publication

```sh
./mss release
```

`release` has no command-specific options. Its workflow is:

1. Require a clean working tree, switch to `master`, fetch `origin/master`, and
   fast-forward. The local commit must equal the fetched remote commit.
2. Read matching versions from `PluginVersion` in `src/Plugin.cs` and `Version`
   in `src/MoreSailwindSails.csproj`. Require an unused `v<VERSION>` tag locally
   and on `origin`.
3. Require `RELEASE_NOTES.md` at the repository root and authenticated GitHub
   CLI access, then rebuild the Release DLL using the default game location.
4. Show the tag, commit, and DLL, and ask **“Publish this release?”**,
   defaulting to no. Checkout updates and the build have already happened at
   this point.
5. After confirmation, verify the checkout is still clean and at the same
   commit, create an annotated tag, push it to `origin`, and publish a GitHub
   release with the DLL and release notes.

The command does not change version numbers, write release notes, or run the
check suites. A failed push leaves the local tag; a failed GitHub publication
leaves the pushed tag. The error reports that partial state so publication can
be recovered without blindly repeating the entire workflow.

## Thunderstore packages

[Thunderstore publication](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/maintenance/publish.py)
is a separate maintainer operation from `release`. Restore local tools with
`dotnet tool restore` before first use. For a local package only, use
`--dry-run`.

```sh
./mss publish thunderstore v0.5.0 --dry-run
```

The optional tag must exist locally and match `vMAJOR.MINOR.PATCH`. Omitting it
selects the most recently created matching tag. The command builds that commit
in isolation, checks its version and uses its release notes as the package
changelog. The
[package settings](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/thunderstore/thunderstore.toml),
icon and package README come from the current checkout's `thunderstore/`
directory. The validated ZIP goes to
`build/thunderstore/MoreSailwindSails-<version>.zip`. A dry run ends there
without contacting Thunderstore.

For publication, configure the team namespace and supply `TCLI_AUTH_TOKEN`
through the shell or the repository's local `.env`. The shell takes precedence.
Without `--dry-run`, the command checks version availability and asks before
uploading to Sailwind's Mods category. If upload fails, the ZIP remains. Check
the published versions before retrying.

## Decompiled game reference

```sh
./mss decompile --game-dir /path/to/Sailwind --output-dir /path/to/game-reference
```

`decompile` uses `ilspycmd` to extract `Assembly-CSharp.dll` and
`Assembly-CSharp-firstpass.dll` from `Sailwind_Data/Managed`. The default output
is `~/Documents/SailwindGame`, containing:

- `source/`: searchable C# projects, one per assembly.
- `manifest.json`: input hashes, tool version, extraction time, file counts, and
  commands.
- `decompile.log`: decompiler commands and output.

The output directory must be separate from both the game and repository,
including their ancestors and descendants. A lock prevents concurrent refreshes.
Existing snapshot entries require the tool's ownership manifest; symlinked
snapshot paths are rejected. Extraction is staged, checked for nonempty source
and unchanged inputs, then replaces the owned snapshot entries. Failed
extractions retain diagnostic and recovery files and report their location. Keep
this proprietary reference local.

## Log following

```sh
./mss logs bepinex --lines 200
./mss logs player --path /path/to/Player.log --lines 100
```

Both commands accept `--path FILE` and `--lines INTEGER`. They display the last
**5,000 lines** by default, then use `tail -F` to follow the file across
rotation and game restarts. `--lines 0` starts with new output only. Ctrl+C
stops following.

The default BepInEx log is under the default game directory at
`BepInEx/LogOutput.log`. The default Player log is the Steam/Proton path:

```text
~/.local/share/Steam/steamapps/compatdata/1764530/pfx/drive_c/users/steamuser/AppData/LocalLow/Raw Lion Workshop/Sailwind/Player.log
```

Log commands use `--path`, not `--game-dir`, for other installations.

## Source

- [CLI registration](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/cli.py),
  [wrapper](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/mss),
  and
  [package entry point](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/pyproject.toml)
- [Boat inspection](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/inspection.py)
  and
  [profiles](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/halyards/profiles.py)
- [Halyard search](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/halyards/search.py)
- [Paths and defaults](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/settings.py)
- [Asset commands](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/cli.py)
  and
  [Blender runner](https://github.com/sum-rock/MoreSailwindSails/blob/a4eea8a718d409b4b905802c046d62a4d102ba9b/tools/assets/runner.py)
- [Fallback options](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/halyards/cli.py)
  and
  [geometry evaluation](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/halyards/generate.py)
- [Base mod removal](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/maintenance/uninstall.py)
- [Local installation](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/maintenance/install.py)
  and
  [release workflow](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/maintenance/release.py)
- [Decompiled snapshots](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/maintenance/decompile.py)
  and
  [log following](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tools/maintenance/logs.py)
