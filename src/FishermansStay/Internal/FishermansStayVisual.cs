// Fits donor geometry on visual-only children, independent of the sail and walking frames.
using UnityEngine;

namespace MoreSailwindSails.FishermansStay
{
    internal sealed class FishermansStayVisual
    {
        private readonly Transform owner,
            rope,
            fore,
            aft;
        private readonly FishermansStayDonor donor;

        internal FishermansStayVisual(Transform owner, FishermansStayDonor donor)
        {
            this.owner = owner;
            this.donor = donor;
            rope = CreatePart(
                name: "Rope",
                parent: owner,
                mesh: donor.Rope,
                source: donor.Renderer
            );
            if (donor.Fore.Mesh)
            {
                fore = CreateCollar(name: "Fore collar", collar: donor.Fore);
                aft = CreateCollar(name: "Aft collar", collar: donor.Aft);
            }
        }

        private static Transform CreatePart(
            string name,
            Transform parent,
            Mesh mesh,
            MeshRenderer source
        )
        {
            var node = new GameObject(name: "FishermansStay " + name);
            node.layer = source.gameObject.layer;
            node.transform.SetParent(parent: parent, worldPositionStays: false);
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.sharedMaterials;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            return node.transform;
        }

        private Transform CreateCollar(string name, FishermansStayDonor.Collar collar)
        {
            // Center and unroll the native coil inside a separately scalable mast frame.
            var seat = new GameObject(name: name).transform;
            seat.SetParent(parent: owner, worldPositionStays: false);
            var part = CreatePart(
                name: name,
                parent: seat,
                mesh: collar.Mesh,
                source: collar.Renderer
            );
            var frame = collar.Frame;
            part.localRotation = Quaternion.Inverse(
                Quaternion.LookRotation(forward: frame.Axis, upwards: frame.Up)
            );
            part.localPosition = frame.Point(point: Vector3.zero);
            return seat;
        }

        internal void Place(FishermansStayReferences references, float span)
        {
            var bounds = donor.Rope.bounds;
            var relative = owner.worldToLocalMatrix * donor.Renderer.transform.localToWorldMatrix;
            rope.localScale = FishermansStayGeometry.RopeScale(
                span: span,
                length: bounds.size.z,
                transverse: relative.lossyScale
            );
            rope.localPosition = FishermansStayGeometry.RopeOffset(
                center: bounds.center,
                maxZ: bounds.max.z,
                scale: rope.localScale
            );
            if (!fore)
                return;
            PlaceCollar(
                node: fore,
                collar: donor.Fore.Frame,
                mast: references.Fore,
                point: references.Definition.ForePoint,
                offset: references.Definition.ForeCollarOffset,
                radius: references.Definition.ForeCollarRadius
            );
            PlaceCollar(
                node: aft,
                collar: donor.Aft.Frame,
                mast: references.Aft,
                point: references.Definition.AftPoint,
                offset: references.Definition.AftCollarOffset,
                radius: references.Definition.AftCollarRadius
            );
        }

        private void PlaceCollar(
            Transform node,
            FishermansStayCollarFrame collar,
            Mast mast,
            Vector3 point,
            Vector3 offset,
            float radius
        )
        {
            var capsule = mast.GetComponent<CapsuleCollider>();
            var axis =
                capsule.direction == 0 ? Vector3.right
                : capsule.direction == 1 ? Vector3.up
                : Vector3.forward;
            var mastToOwner = owner.worldToLocalMatrix * mast.transform.localToWorldMatrix;
            var frame =
                mastToOwner
                * Matrix4x4.Rotate(
                    Quaternion.FromToRotation(fromDirection: Vector3.forward, toDirection: axis)
                );
            var scale = FishermansStayGeometry.CollarScale(radius: radius, frame: collar);
            var center = FishermansStayGeometry.CollarCenter(
                point: point,
                offset: offset,
                axis: axis,
                halfHeight: collar.HalfHeight * scale.z
            );
            node.localPosition = mastToOwner.MultiplyPoint3x4(center);
            node.localRotation = frame.rotation;
            node.localScale = Vector3.Scale(frame.lossyScale, scale);
        }
    }
}
