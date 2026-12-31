# Controls reference

Controls connect a sail's ropes to usable fittings on its boat. A control donor
supplies the object and appearance to clone; a mounting position determines
where the clone belongs. The fitting can be a wheel winch or a rope-coil
control.

| Topic                                                                | Reference                                                                                   |
| -------------------------------------------------------------------- | ------------------------------------------------------------------------------------------- |
| Native sheet pairs, halyards, fallback ordering, and reservations    | [How winches are placed](How-winches-are-placed)                                            |
| Donor mast/array indexes, selected models, and mounting measurements | [Fallback winch templates](Fallback-winch-templates)                                        |
| Runtime clones and prefab registration                               | [Template identity and ownership](Fallback-winch-templates#template-identity-and-ownership) |
| Overlay, model previews, surface capture, and forced fallbacks       | [Winch placement diagnostics](Winch-placement-diagnostics)                                  |

[Fisherman's Stays](Fishermans-Stay), [Staysails](Fishermans-Staysails) on other
qualifying stays, [Fisherman's Flying Sails](Fishermans-Flying-Sails),
[Spencers](Spencer) and [Loose Footed Spritsails](Loose-Footed-Spritsails) own
cloned sheet and halyard controls through the same boat-level allocator. It
retains valid placements, normally tries compatible native positions first when
another placement is needed, then tries authored fallbacks. All consumers share
position reservations. Boats without a control profile can use available native
positions. An optional profile supplies mast ancestry and authored sheet and
halyard fallback positions.
[Boat registration](Boats#optional-boat-registration)

| Consumer                                        | Native candidates                                           | Halyard fallback mast               |
| ----------------------------------------------- | ----------------------------------------------------------- | ----------------------------------- |
| Sail on a Fisherman's Stay                      | Unoccupied native stays matching both supporting base masts | Aft physical base mast              |
| Fisherman's Staysail on another qualifying stay | Controls on its fitted stay mount                           | Aft supporting mast’s physical base |
| Fisherman's Flying Sail                         | Controls on its fitted physical mast                        | Fitted mast’s physical base         |
| Loose Footed Spritsail or Spencer               | Controls on its fitted physical mast                        | Fitted mast’s physical base         |

The [source-selection rules](How-winches-are-placed) determine which controls
can supply a position. Authored sheet pairs also depend on the sail's
[neutral fitted span](How-winches-are-placed#fitted-span-and-fallback-eligibility).
The
[forced-fallback setting](Winch-placement-diagnostics#forcing-sheet-fallbacks)
skips native sheet positions for every consumer in the table.
[Topsail Gaffs](Topsail-Gaffs) use native center sheets and reef controls
outside this allocator.

## Consumer contract and ownership

`ISailControlRig` is an internal adapter contract, not a public plugin API.
`TryGetControlRequest` supplies a `SailControlRequest` containing the owner,
boat, fitted supports, native source policy, fitted sheet span, and existing
rope controllers. `OnControlsChanged` receives a `SailControlSet` containing the
owned left, right, and reef winches when controls are published or cleared.

`WinchControls.Register` associates one consumer with its owner on the boat. The
manager refreshes requests, releases unused claims, then retains or finds
placements. An unavailable request or inactive support suspends placement.
`Unregister` releases reservations, retires the owner's clones, and publishes an
empty control set.

The stay adapter publishes clones into its dedicated `Mast` arrays. Flying
Sails, Spencers and spritsails preserve the physical mast's native arrays. Their
rigs implement `INativeSailControlRig` for the shared native-attachment handoff:
missing or occupied native slots are skipped for these managed sails, and sheet
binding requires a usable pair. After native attachment, the shared patch
releases bindings to all participating managed controllers before asking any of
them to allocate owned controls. Bindings to other sails are preserved.

Disabling a Flying Sail releases its controls; destroying a stay unregisters its
adapter. Spritsails and Spencers hide controls immediately on disable and let
the allocator release inactive requests on its next update. Destroying either
rig disposes owned winches and any detached rope controllers.

Use the [boat reference](Boats) to identify mast and stay indexes. Use the
[sail reference](Sails) for sail prefab IDs and fitting rules; those identities
are separate from control donor array indexes.

## Source

The code at revision `0367fa3` (plugin metadata **0.6.0**) is the source of
truth:

- [Manager and consumer interface](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/WinchControls.cs)
- [Requests, published controls, and placement lifecycle](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/Runtime/WinchGroup.cs)
- [Native source policies](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/Discovery/NativeWinchInventory.cs)
- [Staysail adapter for a qualifying native or modded stay](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/FittedStayControls.cs)
- [Stay adapter](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/FishermansStay/Internal/FishermansStayControls.cs)
- [Flying Sail ownership and binding handoff](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/FishermansFlyingSail/Internal/FishermansFlyingSailRigging.cs)
- [Native attachment integration](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/ControlsSailwindPatches.cs)
- [Native binding guards and handoff contract](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Controls/NativeSailControls.cs)
- [Spritsail and Spencer consumer and lifecycle](https://github.com/sum-rock/MoreSailwindSails/blob/0367fa324482de2040c6b7aa217d69308dca6a3f/src/Sails/Utils/LooseFooted/LooseFootedRigging.cs)
