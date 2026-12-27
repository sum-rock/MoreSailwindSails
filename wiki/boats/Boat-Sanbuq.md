# Sanbuq rigging reference

**Boat identity:** `BOAT dhow medium (20)`.  
**Inspected installation:** Sailwind **0.39.2**; Shipyard Expansion **0.12.2**.
Inspected on **2026-10-19**.

Native topmasts 13 and 14 belong to base masts 10 and 11. The additional
foremast and mizzen arrangements in this table come from Shipyard Expansion.

## Objects used by the stays

Indexes below are `Mast.orderIndex` values. Labels, providers, and asset object
IDs were read from the installed files. Parent sections come from the
[mast ancestry in the control profile](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/Controls/Configuration/Boats/SanbuqControls.cs).
A parent of “base” means a physical base section; “—” means a stay-only mount.
The use column describes this mod’s references to the object.

| Index | Shipyard label     | Use        | Parent mast | Provider           | Asset object ID          |
| ----- | ------------------ | ---------- | ----------- | ------------------ | ------------------------ |
| 9     | middle stay        | donor      | —           | Sailwind           | `N:177954`               |
| 10    | mast 1             | attachment | base        | Sailwind           | `N:176864`               |
| 11    | mast 2             | attachment | base        | Sailwind           | `N:177927`               |
| 12    | mizzen mast        | attachment | base        | Sailwind           | `N:175818`               |
| 13    | topmast 1          | attachment | 10          | Sailwind           | `N:177957`               |
| 14    | topmast 2          | attachment | 11          | Sailwind           | `N:177956`               |
| 51    | foremast 1         | attachment | base        | Shipyard Expansion | `B:5531684820488636084`  |
| 54    | mizzen stay 1-2    | donor      | —           | Shipyard Expansion | `B:-4734527574801850326` |
| 55    | mizzen mast 2      | attachment | base        | Shipyard Expansion | `B:6907941193626863712`  |
| 57    | middle stay f-2    | donor      | —           | Shipyard Expansion | `B:159279460030207807`   |
| 59    | mizzen topmast 1   | attachment | 55          | Shipyard Expansion | `B:-189832570321696306`  |
| 61    | mizzen stay 1-3    | donor      | —           | Shipyard Expansion | `B:6084280672632492573`  |
| 62    | raked foremast     | attachment | base        | Shipyard Expansion | `B:5905330390296313675`  |
| 64    | fore topmast       | attachment | 51          | Shipyard Expansion | `B:1090416404975902927`  |
| 66    | mizzen stay 2-2    | donor      | —           | Shipyard Expansion | `B:2358509844322658984`  |
| 68    | main topstay 2     | donor      | —           | Shipyard Expansion | `B:2771968494131659253`  |
| 69    | mizzen mast 3      | attachment | base        | Shipyard Expansion | `B:3827359847053108870`  |
| 70    | mizzen topmast 2   | attachment | 69          | Shipyard Expansion | `B:4601423590045525473`  |
| 80    | mizzen topmast 3   | attachment | 12          | Shipyard Expansion | `B:-3800533611567445198` |
| 81    | mizzen topstay 1-3 | donor      | —           | Shipyard Expansion | `B:8410147896412493871`  |

Asset keys identify the serialized file containing the **Mast component**:

- `B`: `CAB-027b2b1c061051d0fa7aa2e47cc92195`.
- `N`: `level24`.

## Stay configurations

Configuration checked against revision `ddeb05d` (plugin **0.5.0**). The
installed object observations above retain their original inspection date.

These rows describe
[MoreSailwindSails configuration](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs),
not objects stored in the original boat assets. **Mount** is the new custom stay
index. **Donor**, **Fore**, **Aft**, **Required**, and **Excluded** refer to the
object table above. Required options must be fitted; exclusions must be absent
or unfitted. “—” means no exclusions. A donor supplies setup data and does not
itself have to be fitted.

### Mainmast / mizzenmast

| Mount | Configuration                                                                                                                                                                          | Donor | Fore | Aft | Required       | Excluded |
| ----- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ----- | ---- | --- | -------------- | -------- |
| 128   | [mast 1 / mizzen mast](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L21)          | 9     | 10   | 12  | 10, 12         | —        |
| 129   | [mast 1 / mizzen topmast 3](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L39)     | 9     | 10   | 80  | 10, 12, 80     | —        |
| 130   | [topmast 1 / mizzen mast](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L57)       | 9     | 10   | 12  | 10, 12, 13     | —        |
| 131   | [topmast 1 / mizzen topmast 3](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L75)  | 9     | 13   | 80  | 10, 12, 13, 80 | —        |
| 132   | [mast 1 / mizzen mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L93)        | 54    | 10   | 55  | 10, 55         | —        |
| 133   | [mast 1 / mizzen topmast 1](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L111)    | 54    | 10   | 59  | 10, 55, 59     | —        |
| 134   | [topmast 1 / mizzen mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L129)    | 54    | 10   | 55  | 10, 13, 55     | —        |
| 135   | [topmast 1 / mizzen topmast 1](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L147) | 54    | 13   | 59  | 10, 13, 55, 59 | —        |
| 136   | [mast 2 / mizzen mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L165)       | 66    | 11   | 55  | 11, 55         | —        |
| 137   | [mast 2 / mizzen topmast 1](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L183)    | 66    | 11   | 59  | 11, 55, 59     | —        |
| 138   | [topmast 2 / mizzen mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L201)    | 66    | 11   | 55  | 11, 14, 55     | —        |
| 139   | [topmast 2 / mizzen topmast 1](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L219) | 66    | 14   | 59  | 11, 14, 55, 59 | —        |
| 140   | [mast 1 / mizzen mast 3](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L237)       | 61    | 10   | 69  | 10, 69         | —        |
| 141   | [mast 1 / mizzen topmast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L255)    | 61    | 10   | 70  | 10, 69, 70     | —        |
| 142   | [topmast 1 / mizzen mast 3](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L273)    | 61    | 10   | 69  | 10, 13, 69     | —        |
| 143   | [topmast 1 / mizzen topmast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L291) | 61    | 13   | 70  | 10, 13, 69, 70 | —        |
| 144   | [mast 2 / mizzen mast](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L309)         | 81    | 11   | 12  | 11, 12         | —        |
| 145   | [mast 2 / mizzen topmast 3](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L327)    | 81    | 11   | 80  | 11, 12, 80     | —        |
| 146   | [topmast 2 / mizzen mast](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L345)      | 81    | 11   | 12  | 11, 12, 14     | —        |
| 147   | [topmast 2 / mizzen topmast 3](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L363) | 81    | 14   | 80  | 11, 12, 14, 80 | —        |

### Foremast / mainmast

| Mount | Configuration                                                                                                                                                                        | Donor | Fore | Aft | Required       | Excluded |
| ----- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ----- | ---- | --- | -------------- | -------- |
| 148   | [foremast 1 / mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L387)        | 57    | 51   | 11  | 11, 51         | —        |
| 149   | [foremast 1 / topmast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L405)     | 57    | 51   | 14  | 11, 14, 51     | —        |
| 150   | [fore topmast / mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L423)      | 57    | 51   | 11  | 11, 51, 64     | —        |
| 151   | [fore topmast / topmast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L441)   | 57    | 64   | 14  | 11, 14, 51, 64 | —        |
| 152   | [raked foremast / mast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L459)    | 68    | 62   | 11  | 11, 62         | —        |
| 153   | [raked foremast / topmast 2](https://github.com/sum-rock/MoreSailwindSails/blob/ddeb05d5886efcb260034c26e4674734580e58cc/src/FishermansStay/Configuration/Boats/SanbuqStays.cs#L477) | 68    | 62   | 14  | 11, 14, 62     | —        |

Attachment vectors, collar dimensions, and guide selection are linked from each
configuration. See [Fisherman's Stay](Fishermans-Stay) for their coordinate
frames and
[saved selections](Fishermans-Stay#shipyard-registration-and-saved-selections)
before changing mount numbers or option order.

[All boats](Boats)
