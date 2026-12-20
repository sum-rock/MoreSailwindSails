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
        private readonly List<WinchGroup> groups = new List<WinchGroup>();
        private bool inventoryDirty = true;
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
            foreach (var control in group.Controls)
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
            manager.PrepareInventory();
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
                manager.PrepareInventory();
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
            var group = manager.Group(owner: owner);
            var control = new OwnedWinch(
                boat: boat,
                group: group,
                parent: parent,
                source: source,
                role: role,
                label: label
            );
            manager.Wake();
            group.Set(role: role, control: control);
            group.Publish();
            return control;
        }

        // Bootstrap may need a donor before the next allocation pass.
        private void PrepareInventory()
        {
            if (!inventoryDirty)
                return;
            native.Refresh();
            inventoryDirty = false;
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
            if (updates.Rediscover)
                inventoryDirty = true;
            // A callback can retire a group or register a new one for the next pass.
            var snapshot = groups.ToArray();
            foreach (var group in snapshot)
                group.CleanUp();

            PrepareInventory();
            foreach (var group in snapshot)
                group.UpdateRequest();
            foreach (var group in snapshot)
                group.ReleaseUnused();
            foreach (var group in snapshot)
                group.Allocate();

            if (!updates.Pending)
                enabled = false;
        }

        internal static void InvalidateInventory(Component component)
        {
            var boat = component ? component.GetComponentInParent<BoatRefs>() : null;
            var manager = boat ? boat.GetComponent<WinchControls>() : null;
            if (!manager)
                return;
            manager.inventoryDirty = true;
            manager.Wake();
            foreach (var group in manager.groups)
                if (group.NativeMount == component)
                    foreach (var control in group.Controls)
                        control.NativeBindingComplete();
        }

        internal void Remove(WinchGroup group) => groups.Remove(group);

        private void OnDestroy()
        {
            foreach (var group in groups.ToArray())
            foreach (var control in group.Controls)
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
