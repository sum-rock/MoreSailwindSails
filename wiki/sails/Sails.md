# Sail reference

Choose a sail family for its prefab IDs, fitting rules, shape, physics, and
asset ownership. Each family checks the fitted rigging on the boat. A boat can
carry these sails without a catalog entry.
[Fitted mast sections](Boats#fitted-mast-sections)

| Sail family                                         | Prefab sail IDs                                | Fitting                                                       |
| --------------------------------------------------- | ---------------------------------------------- | ------------------------------------------------------------- |
| [Fisherman's Staysails](Fishermans-Staysails)       | 401 (Mk.A), 402 (Mk.B), 403 (Mk.C)             | Active stay between two physical masts, through **Staysails** |
| [Fisherman's Flying Sails](Fishermans-Flying-Sails) | 400                                            | Physical mast with another fitted mast aft, through **Other** |
| [Loose Footed Spritsails](Loose-Footed-Spritsails)  | 404 (Mk.A), 405 (Mk.B), 406 (Mk.C), 407 (Mk.D) | Physical mast, through **Other**                              |

See the [boat reference](Boats) for mast and stay indexes, and
[Controls reference](Controls) for the shared sheet and halyard allocator, each
family's native sources, and authored fallbacks.
