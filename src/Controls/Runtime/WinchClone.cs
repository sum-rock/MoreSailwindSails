// Owns cloned winch scene resources and controller detachment before replacement.
using cakeslice;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Controls.Runtime
{
    internal sealed class WinchClone
    {
        internal GPButtonRopeWinch Source,
            Winch;
        internal Transform Mount;

        internal static WinchClone Create(GPButtonRopeWinch source, Transform parent, string label)
        {
            var root = new GameObject(label + " mount");
            root.SetActive(false);
            root.transform.SetParent(parent: parent, worldPositionStays: false);
            var prepared = new WinchClone { Source = source, Mount = root.transform };
            try
            {
                var obj = Object.Instantiate(
                    original: source.gameObject,
                    parent: prepared.Mount,
                    worldPositionStays: false
                );
                obj.name = label;
                prepared.Winch = obj.GetComponent<GPButtonRopeWinch>();
                prepared.Winch.rope = null;
                obj.AddComponent<OwnedWinchMarker>();
                ResetClonedOutline(winch: prepared.Winch);
                obj.transform.localPosition = Vector3.zero;
                obj.transform.localRotation = Quaternion.identity;
                if (
                    prepared.Winch.rotHandle
                    && !prepared.Winch.rotHandle.transform.IsChildOf(obj.transform)
                )
                {
                    prepared.Winch.rotHandle = Object.Instantiate(
                        original: prepared.Winch.rotHandle,
                        parent: obj.transform,
                        worldPositionStays: false
                    );
                    prepared.Winch.rotHandle.transform.localPosition = Vector3.zero;
                }
                if (prepared.Winch.rotHandle)
                    prepared.Winch.rotHandle.rotatable = obj.transform;
                obj.SetActive(true);
                return prepared;
            }
            catch
            {
                // No controller has been attached to this uncommitted clone.
                Object.Destroy(root);
                throw;
            }
        }

        private static void ResetClonedOutline(GPButtonRopeWinch winch)
        {
            // A live donor already has an Outline from GoPointerButton.Start.
            // Remove that copy while the clone is inactive so Start can own one fresh outline.
            foreach (var outline in winch.GetComponents<Outline>())
            {
                outline.enabled = false;
                Object.Destroy(outline);
            }
            winch.enableRedOutline = false;
        }

        internal void Detach(BoatRefs boat)
        {
            if (Winch && Winch.rope && Winch.rope.transform.parent == Mount && boat)
                Winch.rope.transform.SetParent(parent: boat.transform, worldPositionStays: true);
        }

        internal void Destroy()
        {
            if (Winch)
            {
                Winch.rope = null;
                if (Winch.rotHandle)
                    Object.Destroy(Winch.rotHandle.gameObject);
            }
            if (Mount)
            {
                Mount.gameObject.SetActive(false);
                Object.Destroy(Mount.gameObject);
            }
        }
    }
}
