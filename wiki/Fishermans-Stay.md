# Fisherman's Stay

A Fisherman's Stay is a sail mount between two physical mast sections. It can
carry one native staysail or [Fisherman's Staysail](Fishermans-Staysails). The
mount provides attachment points, a halyard guide, and sheet and halyard
controls. Each boat's authored configurations determine the supporting parts and
the shipyard conditions under which the stay is available.

This reference follows revision `3ab3488` (plugin metadata **0.6.0**). The
linked code is the source of truth.

## Supporting parts and controls

The [boat reference](Boats) lists supporting mast sections and donor stays. A
donor is an existing stay with `onlyStaysails = true`. Supporting sections must
have a `Mast` with `onlyStaysails = false` and a `CapsuleCollider`.

The `fore`, `aft`, `donor`, `required`, and `forbidden` fields refer to each
part's `Mast.orderIndex`. These numbers are the mast and stay indexes in the
boat reference, not positions in the shipyard menu or serialized asset object
IDs.

The donor supplies the [stay visuals](#donor-geometry) and initial paired sheet
templates, and the aft mast supplies the initial halyard template. The final
control positions are chosen separately; see
[how sheets and halyards are found](How-winches-are-placed#how-staysail-sheets-and-halyards-are-found).

The
[stay control adapter](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayControls.cs)
registers the mount with the
[shared allocator](Controls#consumer-contract-and-ownership) and publishes owned
clones into the mount's winch arrays. It supplies the fitted sail's rope
controllers and neutral sheet span. Other sail types fitted to the stay use a
zero span, keeping the forward-base-mast boundary. Removing the sail releases
placement claims; destroying the stay unregisters its controls.

For Brig, foremast **3** and main mast **5** support the stay. Donor **15** is
the middle top stay 1-1. Topmasts **55** and **56** have separate variants, but
this lower-stay configuration remains available when either topmast is fitted.

## Attachment geometry

`forePoint` is local to the forward mast transform; `aftPoint` is local to the
aft mast transform. That mast's `InverseTransformPoint` converts a measured
world position into the required local coordinates. Boat-local measurements
first pass through the boat root into world space.

The spar's collider axis and dimensions determine whether the endpoints meet
their physical masts. The visible shaft determines the collar radius and any
collar offset. Collar offsets adjust the bands without moving the stay's
endpoints.

The halyard guide is selected by `guideIndex` from the aft mast's `mastReefAtt`
array, or from `mastReefAttExtension` when `extendedGuide` is true. The selected
transform must exist and be fitted. The common Fisherman's Stay geometry aims
for a 70-degree angle to the aft spar's downward axis, with a forward masthead
fallback when necessary. This is a design choice for these stays, not a
requirement imposed by Sailwind.

[Sh'ba](Boat-ShBa) sets `alignGuideHeightToAftAnchor` on all six configurations.
The
[mount](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStay.cs)
keeps the guide's radial offset and aligns its height to the aft attachment. The
aft collar has its own offset, so lowering the band leaves the guide and stay
endpoint in place.

### Donor geometry

Each variant selects an existing stay with `donor`. The
[donor resolver](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayDonor.cs)
reads its rope mesh and looks for readable `coiled_rope_` child meshes. It uses
the outermost coils along the donor's local Z axis as collars. If there is only
one coil, it uses that coil at both ends.

Without separate coils, the resolver tries to
[split a readable mesh](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayMeshRegions.cs)
into rope and two collars. If it cannot separate the fittings, it fits the whole
mesh as one piece. If the donor exists but lacks a usable rope mesh or renderer,
the mount still works without a visible stay.

The
[visual components](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayVisual.cs)
reuse the donor's materials. The rope stretches along its length to span the
configured endpoints while retaining its thickness. Each separate collar scales
uniformly to match its inner radius to the configured mast radius. For a
downward collar offset, the
[geometry calculation](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayGeometry.cs)
lowers the collar further by any amount its half-height exceeds 5 cm. This keeps
tall coils on the spar without moving the sail attachment.

### Native staysail placement

The
[mount](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStay.cs)
uses the donor's orientation to set roll around the stay axis. This keeps a
native jib sheeted in during preview. Once Sailwind positions the sail, the
[attachment patch](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/StaySailwindPatches.cs)
converts the hinge pivot through world space into the boat rigidbody's local
coordinates. This preserves the selected position along the stay even when the
boat model and rigidbody have different orientations.

## Mount identity and Brig example

This is the existing configuration for mount **128**. `mountIndex` becomes the
stay's `Mast.orderIndex` and its slot in `BoatRefs.masts`. Custom mounts use
**128–255**, and each new mount needs a free slot on its boat. This range is a
MoreSailwindSails convention; other mods can occupy those slots too.

```csharp
new FishermansStayVariantDefinition(
    mountIndex: 128,
    donor: 15,
    label: "foremast 1 / main mast 1",
    fore: 3,
    forePoint: new Vector3(0.00000f, -0.00000f, -2.39540f),
    foreCollarRadius: 0.29678f,
    aft: 5,
    aftPoint: new Vector3(0.00000f, -0.00000f, 0.93843f),
    aftCollarRadius: 0.29678f,
    extendedGuide: false,
    guideIndex: 0,
    required: new[] { 3, 5 },
    forbidden: new int[0]
)
```

These types are internal to MoreSailwindSails. The example explains its source
configuration; it is not a public plugin API.

## Fitting conditions

The `required` list includes both endpoint sections and any necessary lower
sections. The boat reference's parent-mast relationships identify these
supporting sections: a topmast can depend on a lower mast even when their Unity
transforms are siblings. The `forbidden` list identifies conflicting options.
Exclusions can identify existing stays as well as physical spars; Chronian
excludes its Mizzen Royalstay from one custom-stay configuration.

Fitting a topmast does not by itself exclude a lower stay. Select among the
available variants for the desired attachment points; the Fore and Aft indexes
in the boat tables identify the actual sections. A staysail mounted at a topmast
can extend its luff onto usable connected lower sections, subject to
[the sail's geometry and overlap checks](Fishermans-Staysails#placement-and-coexistence).

A boat's `FishermansStayDefinition` holds its ordered groups and variants.
Supply it as the `stays` argument in the boat's catalog entry to add these
mounts. A separate `controls` argument supplies authored winch placements when
the boat needs them. Fisherman's Staysails can also use qualifying native or
modded stays on boats without an entry.
[Boat registration](Boats#optional-boat-registration)

Missing donor or required parts, or a missing selected guide, make a
configuration unavailable. Missing excluded parts impose no restriction. Fitting
conditions are evaluated again as the shipyard changes parts, with checks
protecting an occupied stay and its supporting masts.

## Shipyard registration and saved selections

Registration adds Fisherman's Stays to the shipyard while preserving the meaning
of existing saves. It runs after `SaveableBoatCustomization.Awake` and optional
Shipyard Expansion setup, appending rigging groups to
`BoatCustomParts.availableParts`. Each group's option `0` is **None**;
subsequent options represent stay mounts in configuration order.

Saves identify a fitting by its mount ID, part-group position, and option
position. Those values must stay stable: inserting an option before a saved
selection changes what that selection means. Unavailable mounts retain a
placeholder that cannot be ordered, so missing optional rigging does not shift
later options.

Configurations sharing a `MountIndex` form one option. For example,
[Dhow](Boat-Dhow) uses mount **128** for both short and tall mainmasts; the stay
selects the attachment configuration matching the fitted parts. These are two
configurations of one fitting, not two saved choices.

Registration rejects occupied mount IDs and rolls back new stays and groups if
construction fails. Runtime and saved mast arrays and shipyard mast buttons
expand to at least **256** slots. Loading an older save or restoring a cancelled
order with no entry for an appended group selects **None**.

## Source

- [Brig's authored configurations](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Configuration/Boats/BrigStays.cs)
- [Geometry calculations](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayGeometry.cs)
- [Variant fields and allowed values](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Configuration/FishermansStayVariantDefinition.cs)
- [Reference and endpoint checks](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayReferences.cs)
- [Stay construction and fitting](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStay.cs)
- [Shared boat catalog](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/Boats/BoatCatalog.cs)
- [Donor mesh checks](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tests/GeometryChecks/FishermansStay/DonorMeshChecks.cs)
- [Geometry checks for stay configurations](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/tests/GeometryChecks/FishermansStay/StayChecks.cs)
- [Registration, placeholders, and rollback](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStayRegistry.cs)
- [Registration, load, and shipyard patches](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/StaySailwindPatches.cs)
- [Missing snapshot entries](https://github.com/sum-rock/MoreSailwindSails/blob/3ab34880793dee91d161bc2bcf9ebe667841dbe1/src/FishermansStay/Internal/FishermansStaySaveState.cs)
