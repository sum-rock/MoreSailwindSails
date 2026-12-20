// Coordinates registered consumers, owned controls and placement claims for one boat.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Controls.Discovery;
using MoreSailwindSails.Controls.Placement;
using MoreSailwindSails.Controls.Runtime;
using UnityEngine;

namespace MoreSailwindSails.Controls
{
    // Owns boat-local winch allocation, live replacement and final control cleanup.
    internal sealed class WinchControls : MonoBehaviour
    {
        private readonly WinchReservations reservations = new WinchReservations();
        private readonly WinchUpdateSchedule updates = new WinchUpdateSchedule();
        private readonly List<OwnedWinch> controls = new List<OwnedWinch>();
        private readonly List<WinchGroup> groups = new List<WinchGroup>();
        private readonly List<OwnedWinch> controlSnapshot = new List<OwnedWinch>();
        private readonly List<WinchGroup> groupSnapshot = new List<WinchGroup>();
        private BoatRefs boat;
        private NativeWinchInventory native;
        private SheetingWinchPlacementResolver sheets;
        private HalyardWinchPlacementResolver halyards;

        private static WinchControls For(BoatRefs boat)
        {
            var manager =
                boat.GetComponent<WinchControls>() ?? boat.gameObject.AddComponent<WinchControls>();
            if (manager.native == null)
            {
                manager.boat = boat;
                manager.native = new NativeWinchInventory(
                    boat: boat,
                    owned: c => c.GetComponent<OwnedWinchMarker>()
                );
                manager.sheets = new SheetingWinchPlacementResolver(
                    native: manager.native,
                    ledger: manager.reservations,
                    forceSheetFallbacks: Plugin.ForceSheetFallbacks
                );
                manager.halyards = new HalyardWinchPlacementResolver(
                    native: manager.native,
                    ledger: manager.reservations
                );
            }
            return manager;
        }

        private WinchGroup Group(GameObject owner)
        {
            var group = groups.FirstOrDefault(g => g.Owner == owner);
            if (group == null)
                groups.Add(
                    group = new WinchGroup(
                        manager: this,
                        boat: boat,
                        reservations: reservations,
                        sheets: sheets,
                        halyards: halyards,
                        owner: owner
                    )
                );
            return group;
        }

        internal static bool HasMountConsumer(BoatRefs boat, GameObject owner)
        {
            var manager = boat.GetComponent<WinchControls>();
            return manager && manager.groups.Any(g => g.Owner == owner && g.Consumer != null);
        }

        internal static void Register(BoatRefs boat, GameObject owner, ISailControlRig consumer)
        {
            var manager = For(boat: boat);
            var group = manager.Group(owner: owner);
            if (group.Consumer != null && !ReferenceEquals(group.Consumer, consumer))
                throw new InvalidOperationException("Control owner already registered.");
            manager.Wake();
            group.Consumer = consumer;
            group.Publish();
            group.UpdateRequest();
        }

        internal static void Unregister(BoatRefs boat, GameObject owner, ISailControlRig consumer)
        {
            var manager = boat ? boat.GetComponent<WinchControls>() : null;
            if (!manager)
                return;
            var group = manager.groups.FirstOrDefault(g =>
                g.Owner == owner && ReferenceEquals(g.Consumer, consumer)
            );
            if (group == null)
                return;
            group.Suspend();
            group.Consumer = null;
            foreach (var control in manager.controls.Where(c => c.Group == group).ToArray())
                control.Retire();
            manager.groups.Remove(group);
            manager.Wake();
            consumer.OnControlsChanged(controls: default);
        }

        internal static void Configure(
            BoatRefs boat,
            GameObject owner,
            Mast forward,
            Mast halyard,
            Mast nativeMount = null
        )
        {
            var manager = For(boat: boat);
            manager.native.Prepare();
            halyard = manager.native.PhysicalMast(section: halyard);
            var forwardBase = manager.native.PhysicalMast(section: forward);
            var group = manager.Group(owner: owner);
            if (
                group.Forward != forward
                || group.ForwardBase != forwardBase
                || group.HalyardMast != halyard
                || group.NativeMount != nativeMount
            )
            {
                group.Suspend();
                group.ResetSheetSpan();
                manager.Wake();
            }
            group.Forward = forward;
            group.ForwardBase = forwardBase;
            group.HalyardMast = halyard;
            group.NativeMount = nativeMount;
        }

        internal static OwnedWinch Create(
            BoatRefs boat,
            GameObject owner,
            Transform parent,
            Mast donorMast,
            WinchRole role,
            string label,
            bool allowBoatTemplate = false
        )
        {
            var manager = For(boat: boat);
            var source = NativeWinchInventory
                .Sources(mast: donorMast, role: role)
                ?.FirstOrDefault(manager.native.TemplateUsable);
            if (!source && allowBoatTemplate)
            {
                // Bootstrap the visual independently of the eventual seat and fallback policy.
                manager.native.Prepare();
                source = manager
                    .native.Masts.SelectMany(mast =>
                        NativeWinchInventory.Sources(mast: mast, role: role)
                        ?? Array.Empty<GPButtonRopeWinch>()
                    )
                    .FirstOrDefault(manager.native.TemplateUsable);
                if (!source)
                    return null;
            }
            if (!source)
                throw new InvalidOperationException(
                    $"Winch bootstrap template unavailable: {label}."
                );
            var control = new OwnedWinch(
                manager: manager,
                boat: boat,
                group: manager.Group(owner: owner),
                parent: parent,
                source: source,
                role: role,
                label: label
            );
            manager.controls.Add(control);
            manager.Wake();
            control.Group.Set(control: control);
            control.Group.Publish();
            return control;
        }

        // Copy before callbacks can mutate the source; retain capacity between frames.
        private static List<T> Snapshot<T>(List<T> source, List<T> buffer)
        {
            buffer.Clear();
            buffer.AddRange(collection: source);
            return buffer;
        }

        internal static void RequestUpdate(BoatRefs boat)
        {
            var manager = boat ? boat.GetComponent<WinchControls>() : null;
            if (manager)
                manager.Wake();
        }

        private void Wake()
        {
            updates.Request();
            if (!enabled)
                enabled = true;
        }

        private void LateUpdate()
        {
            // A registered stay can still be waiting for its first donor.
            if (!boat || groups.Count == 0 || !updates.Pending)
            {
                enabled = false;
                return;
            }
            var yard = GameState.currentShipyard;
            bool editing = yard && yard.GetCurrentBoat() == boat.gameObject;
            if (!updates.Begin(now: Time.unscaledTime, editing: editing))
                return;
            try
            {
                foreach (var control in Snapshot(source: controls, buffer: controlSnapshot))
                    if (!control.Owner)
                        control.Dispose();
                    else if (!control.Winch)
                        control.Retire();
                if (groups.Count == 0)
                    return;
                native.Prepare();
                foreach (var group in Snapshot(source: groups, buffer: groupSnapshot))
                {
                    if (!editing)
                        group.Dirty();
                    group.UpdateRequest();
                }
                // Release inactive owners before anyone competes for their seats.
                foreach (var group in Snapshot(source: groups, buffer: groupSnapshot))
                    group.ReleaseUnused();
                foreach (var group in Snapshot(source: groups, buffer: groupSnapshot))
                    group.Refresh();
            }
            finally
            {
                controlSnapshot.Clear();
                groupSnapshot.Clear();
                // A callback during the last pass may have requested more work.
                if (!updates.Pending)
                    enabled = false;
            }
        }

        internal static void InvalidateInventory(Component component)
        {
            var boat = component ? component.GetComponentInParent<BoatRefs>() : null;
            var manager = boat ? boat.GetComponent<WinchControls>() : null;
            if (!manager)
                return;
            manager.native?.Invalidate();
            manager.Wake();
            foreach (var control in manager.controls)
                if (control.Group.NativeMount == component)
                    control.NativeBindingComplete();
        }

        internal void Remove(OwnedWinch control) => controls.Remove(control);

        internal void Remove(WinchGroup group) => groups.Remove(group);

        private void OnDestroy()
        {
            foreach (var control in controls.ToArray())
                control.Dispose();
        }
    }

    // Supplies sail-specific requirements without coupling placement to a sail family.
    internal interface ISailControlRig
    {
        bool TryGetControlRequest(out SailControlRequest request);
        void OnControlsChanged(SailControlSet controls);
    }
}
