// Owns one consumer's paired sheet and halyard placement and release.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Controls.Placement;
using UnityEngine;

namespace MoreSailwindSails.Controls.Runtime
{
    internal sealed class WinchGroup
    {
        private readonly WinchControls manager;
        private readonly BoatRefs boat;
        private readonly WinchAllocator allocator;
        private readonly SheetResolver sheets;
        private readonly HalyardResolver halyards;
        internal readonly GameObject Owner;
        internal Mast Forward,
            ForwardBase,
            HalyardMast,
            NativeMount;
        private readonly WinchPlacementState sheetState = new WinchPlacementState(count: 2);
        private readonly WinchPlacementState halyardState = new WinchPlacementState(count: 1);
        private OwnedWinch Port => sheetState.Fittings[0];
        private OwnedWinch Starboard => sheetState.Fittings[1];
        private OwnedWinch Reef => halyardState.Fittings[0];
        internal ISailControlRig Consumer;
        internal Mast SheetDonor,
            ReefDonor;
        internal string Label;
        internal bool AllowBoatTemplate;
        private bool warnedLeft,
            warnedRight,
            warnedReef;
        private SailControlRequest request;
        private bool requestReady;

        internal IEnumerable<OwnedWinch> Controls =>
            sheetState.Fittings.Concat(halyardState.Fittings).Where(control => control != null);

        internal void CleanUp()
        {
            if (!Owner)
            {
                Dispose();
                return;
            }
            foreach (var control in Controls)
                if (!control.Winch)
                    control.Retire();
        }

        internal void Dispose()
        {
            Consumer = null;
            foreach (var control in Controls)
                control.Dispose();
            manager.Remove(group: this);
        }

        // Each role can recover on a later allocator pass without discarding working siblings.
        private bool EnsureControls()
        {
            bool changed = Ensure(
                control: Port,
                role: WinchRole.Left,
                donor: SheetDonor,
                warned: ref warnedLeft
            );
            changed |= Ensure(
                control: Starboard,
                role: WinchRole.Right,
                donor: SheetDonor,
                warned: ref warnedRight
            );
            changed |= Ensure(
                control: Reef,
                role: WinchRole.Reef,
                donor: ReefDonor,
                warned: ref warnedReef
            );
            return changed;
        }

        private bool Ensure(OwnedWinch control, WinchRole role, Mast donor, ref bool warned)
        {
            if (control != null)
                return false;
            try
            {
                manager.Create(group: this, donorMast: donor, role: role);
                warned = false;
                return true;
            }
            catch (Exception error)
            {
                if (!warned)
                    Plugin.Log.LogWarning($"{Label} {role} unavailable: {error.Message}");
                warned = true;
                return false;
            }
        }

        internal void Publish() =>
            Consumer?.OnControlsChanged(
                controls: new SailControlSet
                {
                    Left = Port?.Winch,
                    Right = Starboard?.Winch,
                    Reef = Reef?.Winch,
                }
            );

        internal void UpdateRequest(bool initializing = false)
        {
            if (!Owner || Consumer == null)
                return;
            requestReady =
                Consumer.TryGetControlRequest(out var next)
                && next.Owner == Owner
                && next.Boat == boat
                && next.Supports != null
                && next.Supports.All(m => m && m.gameObject.activeInHierarchy);
            // A dedicated mount needs its native arrays even while it has no sail.
            if (requestReady || NativeMount)
            {
                bool created = EnsureControls();
                if (created || initializing)
                    Publish();
            }
            if (!requestReady)
            {
                Suspend();
                return;
            }
            if (request.SourcePolicy != next.SourcePolicy || request.SourceMast != next.SourceMast)
                Suspend();
            bool supportsChanged =
                request.Forward != next.Forward
                || request.Halyard != next.Halyard
                || request.NativeMount != next.NativeMount;
            request = next;
            if (supportsChanged)
                WinchControls.Configure(
                    boat: boat,
                    owner: Owner,
                    forward: next.Forward,
                    halyard: next.Halyard,
                    nativeMount: next.NativeMount
                );
            Bind(control: Port, controller: next.Left, state: sheetState);
            Bind(control: Starboard, controller: next.Right, state: sheetState);
            Bind(control: Reef, controller: next.Reef, state: halyardState);
        }

        private void Bind(OwnedWinch control, RopeController controller, WinchPlacementState state)
        {
            if (control == null || !control.Winch || control.Winch.rope == controller)
                return;
            control.Suspend(preserveControllers: true);
            control.Winch.rope = null;
            if (!controller)
                return;
            try
            {
                control.Bind(controller: controller);
            }
            catch (Exception error)
            {
                Release(state: state);
                if (!state.Failed)
                    Plugin.Log.LogWarning(
                        $"Winch binding failed for {Label} {control.Role}: {error}"
                    );
                state.Failed = true;
            }
        }

        private float SheetBoundary() =>
            ForwardBase
                ? SheetFallbackOrder.Boundary(
                    mastZ: boat.transform.InverseTransformPoint(ForwardBase.transform.position).z,
                    fittedSpan: request.FittedSheetSpan
                )
                : float.NaN;

        internal WinchGroup(
            WinchControls manager,
            BoatRefs boat,
            WinchAllocator allocator,
            SheetResolver sheets,
            HalyardResolver halyards,
            GameObject owner
        )
        {
            this.manager = manager;
            this.boat = boat;
            this.allocator = allocator;
            this.sheets = sheets;
            this.halyards = halyards;
            Owner = owner;
        }

        internal void Set(WinchRole role, OwnedWinch control)
        {
            if (role == WinchRole.Reef)
                halyardState.Fittings[0] = control;
            else
                sheetState.Fittings[role == WinchRole.Left ? 0 : 1] = control;
        }

        private bool Active =>
            Owner && Owner.activeInHierarchy && (Consumer == null || requestReady);
        private bool SheetWanted =>
            Active && Port != null && Starboard != null && Port.Wanted && Starboard.Wanted;
        private bool HalyardWanted => Active && Reef != null && Reef.Wanted;

        internal void ReleaseUnused()
        {
            if (!SheetWanted)
                Release(state: sheetState);
            if (!HalyardWanted)
                Release(state: halyardState);
        }

        internal void Suspend(bool preserveControllers = true)
        {
            Release(state: sheetState, preserveControllers: preserveControllers);
            Release(state: halyardState, preserveControllers: preserveControllers);
        }

        internal void SuspendRole(WinchRole role, bool preserveControllers) =>
            Release(
                state: role == WinchRole.Reef ? halyardState : sheetState,
                preserveControllers: preserveControllers
            );

        internal void Remove(OwnedWinch control)
        {
            // Destruction can start at any owner; never rescue sibling ropes here.
            SuspendRole(role: control.Role, preserveControllers: false);
            Set(role: control.Role, control: null);
            // A registered owner can temporarily have no templates.
            Publish();
        }

        private void Release(WinchPlacementState state, bool preserveControllers = true)
        {
            if (state.Released)
                return;
            state.Released = true;
            allocator.Release(owner: state);
            state.Current = null;
            foreach (var fitting in state.Fittings)
                fitting?.Suspend(preserveControllers: preserveControllers);
        }

        internal void Allocate()
        {
            if (SheetWanted)
                Allocate(state: sheetState);
            if (HalyardWanted)
                Allocate(state: halyardState);
        }

        private void Allocate(WinchPlacementState state)
        {
            bool pair = state == sheetState;
            try
            {
                state.Released = false;
                bool supportsActive;
                var candidates = pair
                    ? sheets.Resolve(
                        forward: ForwardBase,
                        requested: HalyardMast,
                        aftBoundaryZ: SheetBoundary(),
                        supportsActive: out supportsActive,
                        sourcePolicy: request.SourcePolicy,
                        fittedMast: request.SourceMast
                    )
                    : halyards.Resolve(
                        forward: ForwardBase,
                        requested: HalyardMast,
                        supportsActive: out supportsActive,
                        sourcePolicy: request.SourcePolicy,
                        fittedMast: request.SourceMast
                    );
                var result = allocator.Allocate(
                    owner: state,
                    current: state.Current,
                    candidates: candidates
                );
                var selected = result.Candidate as WinchPlacementCandidate;
                if (selected == null)
                {
                    if (!supportsActive)
                        result.MissingSupports++;
                    Release(state: state);
                    if (!state.Failed)
                        Plugin.Log.LogWarning(
                            $"No free native winch {(pair ? "pair" : "seat")}; {Context(pair: pair)}, nativeUnavailable={result.NativeUnavailable}, reserved={result.Reserved}, missingSupports={result.MissingSupports}, fallbackBlocked={result.FallbackBlocked}."
                        );
                    state.Failed = true;
                    return;
                }
                bool changed =
                    state.Current != null && !selected.SamePlacement(other: state.Current);
                Apply(fittings: state.Fittings, selected: selected);
                if (!state.Logged || state.Failed || changed)
                {
                    string action =
                        state.Failed ? "Winch successfully placed after retry"
                        : changed ? "Winch reassigned after native/support change"
                        : "Placed native winch";
                    string poses = string.Join(
                        "; ",
                        selected.Seats.Select(
                            (s, i) =>
                                $"side={i}, position={s.Position.ToString("F4")}, rotation={s.Rotation.ToString("F4")}, template={selected.Templates[i].name}#{selected.Templates[i].GetInstanceID()}"
                        )
                    );
                    Plugin.Log.LogInfo(
                        $"{action}; {Context(pair: pair)}, {selected.Context}, pair/seat={selected.Id}, origin={(selected.Fallback ? "fallback" : "native")}; {poses}."
                    );
                    state.Logged = true;
                }
                state.Failed = false;
                state.Current = selected;
            }
            catch (Exception exception)
            {
                Release(state: state);
                if (!state.Failed)
                    Plugin.Log.LogWarning(
                        $"Winch binding/placement failed; {Context(pair: pair)}: {exception}"
                    );
                state.Failed = true;
            }
        }

        private static void Apply(OwnedWinch[] fittings, WinchPlacementCandidate selected)
        {
            // Prepare both replacements before retiring either current clone.
            var replacements = new WinchClone[fittings.Length];
            try
            {
                for (int i = 0; i < fittings.Length; i++)
                    if (fittings[i].Source != selected.Templates[i])
                        replacements[i] = fittings[i].Prepare(source: selected.Templates[i]);
                for (int i = 0; i < fittings.Length; i++)
                    if (replacements[i] != null)
                    {
                        var replacement = replacements[i];
                        replacements[i] = null;
                        fittings[i].Adopt(replacement: replacement);
                    }
            }
            finally
            {
                foreach (var replacement in replacements)
                    replacement?.Destroy();
            }
            for (int i = 0; i < fittings.Length; i++)
                fittings[i].Position(seat: selected.Seats[i]);
            foreach (var fitting in fittings)
                fitting.Show();
        }

        private string Context(bool pair) =>
            $"boat={boat.name}#{boat.GetInstanceID()}, owner={Owner.name}#{Owner.GetInstanceID()}, role={(pair ? "sheets" : "halyard")}, forward={(Forward ? Forward.orderIndex : -1)}, requestedMast={(HalyardMast ? HalyardMast.orderIndex : -1)}";
    }

    // Tracks one sheet pair or halyard placement and diagnostics.
    internal sealed class WinchPlacementState
    {
        internal readonly OwnedWinch[] Fittings;

        internal WinchPlacementState(int count) => Fittings = new OwnedWinch[count];

        internal WinchPlacementCandidate Current;
        internal bool Released = true;
        internal bool Logged,
            Failed;
    }
}

namespace MoreSailwindSails.Controls
{
    // Describes the live supports, source policy and existing rope controllers of a consumer.
    internal struct SailControlRequest
    {
        internal GameObject Owner;
        internal BoatRefs Boat;

        // NativeMount owns its clones and receives native rebind notifications.
        internal Mast Forward,
            Halyard,
            NativeMount,
            SourceMast;
        internal Mast[] Supports;
        internal NativeControlSourcePolicy SourcePolicy;
        internal float? FittedSheetSpan;
        internal RopeController Left,
            Right,
            Reef;
    }

    // Publishes owned controls to consumers when clones are created, replaced or released.
    internal struct SailControlSet
    {
        internal GPButtonRopeWinch Left,
            Right,
            Reef;
    }
}
