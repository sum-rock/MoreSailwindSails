// Submits a sail on a stay to the boat's allocator, reusing a mount-owned consumer when present.
using MoreSailwindSails.Controls.Discovery;
using UnityEngine;

namespace MoreSailwindSails.Controls
{
    internal interface IFittedSheetSpan
    {
        float? FittedSheetSpan { get; }
        void InvalidateSheetSpan();
    }

    internal sealed class FittedStayControls : MonoBehaviour, ISailControlRig
    {
        private BoatRefs boat;
        private Mast mount;
        private readonly Mast[] supports = new Mast[2];
        private SailConnections connections;
        private IFittedSheetSpan span;

        internal static void Attach(Sail sail, BoatRefs boat, Mast mount, Mast fore, Mast aft)
        {
            var rig = sail.GetComponent<FittedStayControls>();
            if (WinchControls.HasMountConsumer(boat, mount.gameObject))
            {
                if (rig)
                    rig.Release();
                return;
            }
            if (!rig)
                rig = sail.gameObject.AddComponent<FittedStayControls>();
            if (rig.boat && (rig.boat != boat || rig.mount != mount))
                rig.Release();
            rig.supports[0] = fore;
            rig.supports[1] = aft;
            if (rig.boat)
            {
                WinchControls.RequestUpdate(boat: boat);
                return;
            }
            rig.mount = mount;
            rig.boat = boat;
            rig.connections = sail.GetComponent<SailConnections>();
            rig.span = sail.GetComponent<IFittedSheetSpan>();
            WinchControls.Register(
                boat: boat,
                owner: sail.gameObject,
                consumer: rig,
                donor: mount,
                label: "Stay",
                allowBoatTemplate: true
            );
        }

        public bool TryGetControlRequest(out SailControlRequest request)
        {
            request = default;
            if (
                !boat
                || !mount
                || transform.parent != mount.transform
                || !connections
                || !isActiveAndEnabled
            )
                return false;
            request = new SailControlRequest
            {
                Owner = gameObject,
                Boat = boat,
                Forward = supports[0],
                Halyard = supports[1],
                Supports = supports,
                SourcePolicy = NativeControlSourcePolicy.FittedMast,
                SourceMast = mount,
                FittedSheetSpan = span?.FittedSheetSpan,
                Left = connections.angleControllerLeft,
                Right = connections.angleControllerRight,
                Reef = connections.reefController,
            };
            return true;
        }

        public void OnControlsChanged(SailControlSet controls) { }

        private void OnDisable() => Release();

        private void Release()
        {
            if (boat)
                WinchControls.Unregister(boat, gameObject, this);
            boat = null;
        }
    }
}
