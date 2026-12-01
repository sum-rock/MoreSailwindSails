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
        private readonly WinchRole[] roles = { WinchRole.Left, WinchRole.Right, WinchRole.Reef };
        private readonly bool[] created = new bool[3];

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
                return;
            rig.mount = mount;
            rig.boat = boat;
            rig.connections = sail.GetComponent<SailConnections>();
            rig.span = sail.GetComponent<IFittedSheetSpan>();
            rig.CreateControls();
        }

        private void CreateControls()
        {
            if (!mount || !boat || transform.parent != mount.transform)
            {
                Release();
                return;
            }
            bool complete = true;
            try
            {
                WinchControls.Register(boat: boat, owner: gameObject, consumer: this);
                for (int i = 0; i < roles.Length; i++)
                {
                    if (!created[i])
                        created[i] =
                            WinchControls.Create(
                                boat: boat,
                                owner: gameObject,
                                parent: boat.transform,
                                donorMast: mount,
                                role: roles[i],
                                label: "Stay " + roles[i],
                                allowBoatTemplate: true
                            ) != null;
                    complete &= created[i];
                }
            }
            catch (System.Exception error)
            {
                if (!warned)
                    Plugin.Log.LogWarning($"Stay control binding failed: {error}");
                warned = true;
                complete = false;
            }
            if (!complete)
                Invoke(nameof(CreateControls), 1f);
        }

        private bool warned;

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
            CancelInvoke(nameof(CreateControls));
            System.Array.Clear(created, 0, created.Length);
            warned = false;
            if (boat)
                WinchControls.Unregister(boat, gameObject, this);
            boat = null;
        }
    }
}
