# Working on MoreSailwindSails

Read [README.md](README.md), [src/Plugin.cs](src/Plugin.cs), relevant code and
the applicable pages in the [local wiki](wiki/Home.md) before editing. Check
`git status --short` and preserve user changes. Current user instructions take
precedence over historical design choices.

## Scope and workflow

- Update `README.md` only when the user explicitly requests a README change.
  Feature, bug-fix, release and general documentation work do not imply
  permission to edit it.
- Update pages in `wiki/` only when the user explicitly requests a wiki change.
  Feature, bug-fix, release and general documentation work do not imply
  permission to edit the wiki. Report technical changes and verification results
  in the change description or handoff.
- Implementation requests authorize editing, building and checking. Do not
  commit, push, alter saves or replace installed game files as part of a build.
  `mss install-local`, `mss release` and `mss logs` are manual maintainer
  workflows. Do not run them against real installations, repositories or
  services without an explicit user request for that operation. Test them with
  temporary fixtures and mocked external operations; migration is not execution
  authorization.
- The maintainer-provided game code reference is at `~/Documents/SailwindGame`.
  Read the existing snapshot in place.
- Leave game decompilation, including `mss decompile`, to the maintainer. When
  checking game behavior, inspect only the code or assets the user points you
  to. If you need another reference, ask the user for its path.
- Examine those references in place and follow any applicable usage terms.
  Describe the behavior in your own words and cite the path and relevant symbol.
  Do not copy or redistribute proprietary game code, assemblies or assets.

## Guidelines

- Always drive to simplicity. Choices should be made preserve straight forward
  code paths with minimal complexity.
- Avoid patching external dependencies.
- Ask for clarification from the user if directives appear to require complex
  implementation.
- Resist changes that would break save compatability relative to the last tagged
  release.

### Code Style

- Use named arguments rather than positional arguments whenever possible to
  improve readability.
- Prefer one class per file as a rule and describe the responsibility of the
  class within a code comment at the top of the file. Classes without methods
  such as structs, enums, and interfaces should be placed in the same file as
  their primary consumer. For exmaple, a struct that defines common shapes for
  arguments would belong in the same file as the class which accepts that shape.
  - Patch classes targeting the same game or mod may share a file.

### Organization

- Keep patches at the root of the module that owns them so readers can find
  where the module hooks into the game. Group patches by target. For example,
  `FishermansStay/StaySailwindPatches.cs` groups the stay's base game patches.
- For each sail family under `Sails/` and for `FishermansStay/`, put the
  implementation in `Internal/`. Keep configuration alongside `Internal/` in
  `Configuration/` when the feature has its own configuration.
- For sail families with multiple cuts, group all cut registrations, generated
  assets and cut-specific shapes in one `Internal/Bakes/` directory. A single
  baked asset can live directly in `Internal/`.
- Use `Sails/Utils/` for logic shared by sail families. Keep shared systems such
  as `Controls/` and `Boats/` at the top level of `src/`. Expose commonly used
  classes at the module root and group supporting code by responsibility, as in
  `Controls/Discovery/`, `Controls/Placement/` and `Controls/Runtime/`.
- Keep `Compatibility/` flat, with patches and their helpers side by side. Put
  patches for other mods here unless they are tightly coupled to a single
  feature, in which case they can live at that feature's root.

### Wiki Style

- Wiki pages live locally in `wiki/`. Publishing to GitHub Wiki is a separate
  operation requiring an explicit request; local documentation work does not
  authorize a push.
- When a wiki update is explicitly requested, document reusable modding
  knowledge with source links.
- Always assert code as the source of truth when documenting in the wiki. Do not
  assume what is written there is accurate.
- Write clearly, accurately, and concisely. Do not sacrifice clarity for sort
  cryptic statements. Include examples where helpful to assist the reader in
  understanding.

### Commit Messages

- When asked to write commit messages, the first line should describe in the
  present tense what changed. The message details should explain only WHY the
  change was needed and what problem it solves. Do not include lists of
  validations or checks that were run.

## Verification and handoff

Use the pinned Nix formatting environment and the
[build and check guide](wiki/developer-guide/Building-and-contributing.md).
Always build Release for plugin-affecting changes and run both check suites. Use
CSharpier `check` for read-only work and `format` to fix formatting. For
Markdown, use Prettier `--check` to verify and `--write` to fix formatting.
Documentation-only changes normally need diff/link/path review, not a build. Do
not change dependencies to bypass first-time restore/network failures.

In-game validation is implied and does not need to be written in documentation.
Do not add in-game validation requirements, pending-validation reminders or
runtime checklists to the docs.

At handoff, report the version, changes, checks actually run and built DLL path
when applicable.

### Local commands

From the repository root, enter `nix develop`. For a fresh checkout, run
`dotnet tool restore` and `dotnet restore`. Then use:

```sh
dotnet csharpier check .
dotnet build -c Release --no-restore
dotnet run --project tests/GeometryChecks -c Release --no-restore
dotnet run --project tests/AssemblyChecks -c Release --no-restore
prettier --check "**/*.md"
ruff format --check .
git diff --check
```

For Python tooling changes, also run `uv sync --locked` and `uv run pytest`. For
documentation-only changes, format/check the changed Markdown files and review
links and paths. The Release DLL is
`src/bin/Release/netstandard2.0/MoreSailwindSails.dll`.
