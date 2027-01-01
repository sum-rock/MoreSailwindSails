# Sail reference

Choose a sail family for its prefab IDs, fitting rules, shape, physics, and
asset ownership. Each family checks the fitted rigging on the boat. A boat can
carry these sails without a catalog entry.
[Fitted mast sections](Boats#fitted-mast-sections)

| Sail family                                         | Prefab sail IDs                                               | Fitting                                                       |
| --------------------------------------------------- | ------------------------------------------------------------- | ------------------------------------------------------------- |
| [Fisherman's Staysails](Fishermans-Staysails)       | 401 (Mk.A), 402 (Mk.B), 403 (Mk.C)                            | Active stay between two physical masts, through **Staysails** |
| [Fisherman's Flying Sails](Fishermans-Flying-Sails) | 400                                                           | Physical mast with another fitted mast aft, through **Other** |
| [Loose Footed Spritsails](Loose-Footed-Spritsails)  | 404 (Mk.A), 405 (Mk.B), 406 (Mk.C), 407 (Mk.D)                | Physical mast, through **Other**                              |
| [Topsail Gaffs](Topsail-Gaffs)                      | 408–415 (A through D, each with an optional ringtail variant) | Physical mast, through **Gaff**                               |
| [Spencer](Spencer)                                  | 416 (Mk.A)                                                    | Physical mast, through **Gaff**, with paired sheets           |

The
[sail registry](https://github.com/sum-rock/MoreSailwindSails/blob/152fc3c9535dd357949e5da2be630020a4a7af88/src/Sails/Utils/Definitions/SailRegistry.cs)
reads 17 embedded `.sail.yaml` records across five families. See
[Sail definitions and assets](Sail-definitions-and-assets) for the relationship
between prefab IDs, Blender files and embedded resources.

## Mast height and luff overlap

New spritsails, Spencers and Topsail Gaffs start fully deployed at unit scale.
[Preview placement](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastSailFitting.cs)
uses the highest available installation point. Sailwind handles movement and
validation. The
[shared patches](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastFittingSailwindPatches.cs)
limit upward travel and reserve space above the mainsail for the full topsail or
the Spencer's peak support.

For a mast-mounted sail, the
[luff interval](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastLuff.cs)
runs from the installation height minus the mainsail luff to the installation
height plus the topsail or peak support rise. For example, a throat at 9 m, an 8
m luff and a 2 m rise occupy 1–11 m. A second luff starting at 11 m touches the
first and counts as an overlap, even on a connected topmast.

[Compatibility checks](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Fitting/MastLuffCompatibility.cs)
compare fitted luffs along the physical mast axis when an upper support or
topsail extends the interval or a Fisherman's Staysail shares the mast. Square
sails are exempt from this extra check. Other shipyard clearance rules still
apply.

## Topsail animation

Spritsails and Topsail Gaffs share
[topsail flutter](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/Flutter/TopsailFlutter.cs).
The fitter calculates motion weights from the topsail's own foot and head. Where
the leading edge leaves the mast to follow a spar, the spar junction defines the
second segment. This keeps flutter aligned with the supported edges when the
sail is resized.

## Related references

See the [boat reference](Boats) for mast and stay indexes, and
[Controls reference](Controls) for the sails that use paired sheets and authored
winch fallbacks.
