// Owns one winch's binding, placement, visibility, replacement and final disposal.
using System;
using MoreSailwindSails.Controls.Placement;
using UnityEngine;

namespace MoreSailwindSails.Controls.Runtime
{
    internal sealed class OwnedWinch : IDisposable
    {
        private readonly BoatRefs boat;
        private readonly WinchGroup Group;
        internal readonly WinchRole Role;
        private readonly Transform parent;
        private readonly string label;
        private WinchClone clone;
        private bool disposed;
        internal GPButtonRopeWinch Source => clone.Source;
        internal GPButtonRopeWinch Winch => clone.Winch;
        internal bool Wanted => !disposed && Winch && Winch.rope;

        internal OwnedWinch(
            BoatRefs boat,
            WinchGroup group,
            Transform parent,
            GPButtonRopeWinch source,
            WinchRole role,
            string label
        )
        {
            this.boat = boat;
            Group = group;
            Role = role;
            this.parent = parent;
            this.label = label;
            clone = Prepare(source: source);
        }

        internal WinchClone Prepare(GPButtonRopeWinch source) =>
            WinchClone.Create(source: source, parent: parent, label: label);

        internal void Adopt(WinchClone replacement)
        {
            var controller = Winch ? Winch.rope : null;
            var previous = clone;
            previous.Detach(boat: boat);
            clone = replacement;
            // Preserve the binding even if AttachToController throws while updating visuals.
            Winch.rope = controller;
            Group.Publish();
            previous.Destroy();
            if (controller)
                Bind(controller: controller);
        }

        internal void Bind(RopeController controller)
        {
            try
            {
                Winch.AttachToController(controller: controller);
                NativeBindingComplete();
            }
            catch
            {
                // Native attachment can assign the rope before its visual update fails.
                clone.Detach(boat: boat);
                Winch.rope = null;
                throw;
            }
        }

        internal void NativeBindingComplete()
        {
            // Native binding reparents ropes beneath the winch. Hidden placement
            // mounts must not deactivate controllers during exhaustion or support loss.
            if (clone.Mount && !clone.Mount.gameObject.activeInHierarchy)
                clone.Detach(boat: boat);
        }

        internal void Position(WinchSeat seat)
        {
            clone.Mount.SetPositionAndRotation(
                position: boat.transform.TransformPoint(position: seat.Position),
                rotation: boat.transform.rotation * seat.Rotation
            );
            var scale = clone.Mount.lossyScale;
            var sourceScale = Source.transform.lossyScale;
            Winch.transform.localScale = new Vector3(
                sourceScale.x / scale.x,
                sourceScale.y / scale.y,
                sourceScale.z / scale.z
            );
            // Input is wheel-local: move only its parent mounting frame.
            if (Winch.rope && Winch.rope.transform.parent != clone.Mount)
                Winch.AttachToController(controller: Winch.rope);
        }

        internal void Show()
        {
            if (!clone.Mount.gameObject.activeSelf)
                clone.Mount.gameObject.SetActive(true);
            if (!Winch.GetComponent<Renderer>().enabled || !Winch.GetComponent<Collider>().enabled)
                Winch.ShowWinch(true);
        }

        internal void Suspend(bool preserveControllers)
        {
            if (preserveControllers)
                clone.Detach(boat: boat);
            if (clone.Mount)
                clone.Mount.gameObject.SetActive(false);
        }

        internal void Retire()
        {
            if (disposed)
                return;
            Group.SuspendRole(role: Role, preserveControllers: true);
            clone.Detach(boat: boat);
            Dispose();
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            Group.Remove(control: this);
            clone.Destroy();
        }
    }

    // Marks owned clones so native discovery and diagnostics do not treat them as donor controls.
    internal sealed class OwnedWinchMarker : MonoBehaviour { }
}
