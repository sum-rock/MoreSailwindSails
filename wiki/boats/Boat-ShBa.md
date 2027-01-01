# Sh'ba rigging reference

The
[boat catalog](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Boats/BoatCatalog.cs)
matches Shattered Seas Small's `BOAT Shroud Small (160)`. These are the mod's
authored indexes. The
[stay measurements](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/FishermansStay/Configuration/Boats/ShBaStays.cs)
date from 2026-11-27. No serialized object IDs are inferred from them.

## Stay configurations

All six mounts use donor **46**, regular guide **0** and no exclusions. The
table follows saved group and option order. Each group starts with **None**.
Fore, aft and required values are `Mast.orderIndex` values.

| Mount | Configuration                   | Fore | Aft | Required     |
| ----- | ------------------------------- | ---- | --- | ------------ |
| 128   | Mainmast 1 / Mizzenmast 2       | 2    | 5   | 2, 5         |
| 129   | Foremast 2 / Mizzenmast 1       | 1    | 4   | 1, 4         |
| 130   | Foremast 1 / Mainmast 2         | 0    | 3   | 0, 3         |
| 131   | Foremast 1 Top / Mainmast 2 Top | 25   | 28  | 0, 25, 3, 28 |
| 132   | Foremast 2 / Mainmast 2         | 1    | 3   | 1, 3         |
| 133   | Foremast 2 Top / Mainmast 2 Top | 26   | 28  | 1, 26, 3, 28 |

Slots 128 and 129 each have their own group. Slots 130–133 share the
foremast/mainmast group. For example, fitting sections 25 and 28 above 0 and 3
allows option 131 while keeping the lower stay 130 available in that group. See
[saved selections](Fishermans-Stay#shipyard-registration-and-saved-selections).

## Control ancestry

The
[control profile](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/Configuration/Boats/ShBaControls.cs)
maps 25 → 0, 26 → 1, 27 → 2 and 28 → 3. Sections 0–5 are bases. Section 27 has
no attachment in the table. Both topmast variants use base 3 for halyard
fallback. The profile supplies halyard seats for bases 3, 4 and 5 and three
[sheet pairs](Fallback-winch-templates#sheet-donors) using mast 0's
`leftAngleWinch[0]`.

[All boats](Boats)
