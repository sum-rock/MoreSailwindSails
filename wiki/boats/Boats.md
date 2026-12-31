# Boat rigging reference

Choose a boat to look up the objects used by its Fisherman's Stays. Each page
lists mast and donor indexes, supporting sections and custom stay mappings.
Historical inventories also identify part providers. Read
[Fisherman's Stay](Fishermans-Stay#supporting-parts-and-controls) first if you
are comparing these numbers with shipyard menu positions.

| Boat                      | Internal boat identity           | Referenced objects | Custom mounts | Configurations |
| ------------------------- | -------------------------------- | ------------------ | ------------- | -------------- |
| [Brig](Boat-Brig)         | `BOAT medi medium (50)`          | 18                 | 24            | 24             |
| [Junk](Boat-Junk)         | `BOAT junk medium (80)`          | 15                 | 9             | 9              |
| [Jong](Boat-Jong)         | `BOAT junk large (70)`           | 16                 | 9             | 9              |
| [Sanbuq](Boat-Sanbuq)     | `BOAT dhow medium (20)`          | 20                 | 26            | 26             |
| [Baghala](Boat-Baghala)   | `BOAT dhow large (30)`           | 19                 | 14            | 14             |
| [Cog](Boat-Cog)           | `BOAT medi small (40)`           | 7                  | 3             | 3              |
| [Kakam](Boat-Kakam)       | `BOAT junk small singleroof(90)` | 5                  | 2             | 2              |
| [Dhow](Boat-Dhow)         | `BOAT dhow small (10)`           | 4                  | 1             | 2              |
| [Shroud](Boat-Shroud)     | `BOAT Shroud Large`              | 8                  | 8             | 8              |
| [Gloriana](Boat-Gloriana) | `BOAT GLORIANA (182)`            | 6                  | 3             | 3              |
| [Chronian](Boat-Chronian) | `BOAT CHRONIAN (187)`            | 8                  | 2             | 2              |
| [Caelanor](Boat-Caelanor) | `BOAT CAELANOR (192)`            | 5                  | 1             | 1              |
| [Sh'ba](Boat-ShBa)        | `BOAT Shroud Small (160)`        | 10                 | 6             | 6              |

Across 13 boats the definitions reference **141 objects**, **108 custom mounts**
and **109 configurations**. Counts are per boat. [Dhow](Boat-Dhow) has two
configurations for one mount. Missing optional parts can make a configuration
unavailable without changing its saved position.

Sh'ba's page uses the authored definitions alone. The other twelve pages also
record historical inspections, including the versions and serialized files used
to identify the objects.

Winch donors are documented in the [Controls reference](Controls), including
[the fallback donor table](Fallback-winch-templates#sheet-donors). The object
tables on these boat pages identify mast and stay components, not individual
winches. A fallback's `TemplateIndex` is a slot in one of those masts' winch
arrays; it is not another mast index or a prefab ID.

## Fitted mast sections

All five sail families can fit on an unregistered boat. Fisherman's Staysails
need an active stay whose endpoints meet two distinct physical masts. Flying
Sails need a compatible mast with a second fitted mast aft. Spritsails, Spencers
and Topsail Gaffs need a compatible mast with room for the selected cut.
[Sail fitting rules](Sails)

`FittedMasts` reads active, upright mast capsules from `BoatRefs.masts`. The
hierarchy follows direct `BoatPartOption.requires` references between those
fitted sections. A fitted section with no fitted mast parent is a base. An upper
section with a unique chain to a base is a topmast. For example, a topgallant
that requires a topmast belongs to the same physical mast as the lower section
supporting both. Ambiguous or cyclic chains stay isolated for fitting.
[FittedMasts](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/Rigging/FittedMasts.cs)
·
[MastSectionHierarchy](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/Rigging/MastSectionHierarchy.cs)

Use `IsBaseMast` and `IsTopmast` to classify a fitted section. Use
`AreConnected` to compare two sections and `ConnectedSections` to enumerate the
sections of one mast. Use `InterMastStay.TryResolve` when you need a stay's
forward and aft supports, attachment points, and lower luff limit.
`IsInterMastStay` runs the same check for callers that only need a yes or no.
[InterMastStay](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/Rigging/InterMastStay.cs)

### Finding a deck attachment

For a line that reaches the deck, start at the base of the physical mast even if
the sail is fitted to a topmast. `FittedMasts.BasePoint` returns the lower
shaft's foot and radius, falling back to the section's installation base when no
shaft is available. `DeckPoint` offsets that point aft by the radius plus
clearance, then searches the boat's walking model within 2 m above and below it.
Without a suitable hit it keeps the offset point.

The
[section fitter](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastFittingSections.cs)
converts the result into the sail frame. For example, the
[Spencer jackstay](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Spencer/Internal/SpencerRig.cs)
uses it to position the deck fitting as the gaff swings.

## Optional boat registration

For extra shipyard stays or boat-specific winch placements, add one entry to
`BoatCatalog.All`. Match the name of the GameObject holding `BoatRefs` exactly.
Lookup strips trailing `(Clone)` suffixes and is case-sensitive. Both profile
arguments are optional, so a contributor can supply either one independently.
The Brig uses both.
[BoatCatalog](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/BoatCatalog.cs)
·
[BoatRegistration](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/BoatRegistration.cs)

```csharp
new BoatRegistration(
    boatName: "BOAT medi medium (50)",
    stays: BrigStays.Definition,
    controls: BrigControls.Definition
)
```

- Author the stay groups under `src/FishermansStay/Configuration/Boats/`.
  Preserve mount IDs and the order of saved groups and options.
  [Stay geometry and saved selections](Fishermans-Stay)
- Author the control profile under `src/Controls/Configuration/Boats/`. Its mast
  ancestry maps a section's `orderIndex` to its supporting section, with `-1`
  marking a base. Controls uses this map to place winches.
  [Winch placement](How-winches-are-placed#matching-stays-to-the-supporting-mast-pair)

## Table conventions

- **Shipyard label** is the inspected `BoatPartOption.optionName`, preserving
  the boat author's naming and spelling.
- **Parent mast** is the authored supporting physical section, which need not be
  the transform parent.
- **Asset object ID** identifies the `Mast` component using the serialized file
  key given on that page. It is distinct from its `orderIndex`.
- **Required** and **Excluded** contain mast indexes resolved to their part
  options, not shipyard group or option positions.

Configuration labels describe fitted combinations. The Fore and Aft columns
identify the sections actually used for attachment. A topmast in a variant's
label does not imply that both endpoints move onto topmast sections.
