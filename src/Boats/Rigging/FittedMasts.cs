// Reads the upright mast shafts and their fitted part dependencies on any boat.
using System.Collections.Generic;
using MoreSailwindSails.Utils;
using UnityEngine;

namespace MoreSailwindSails.Boats.Rigging
{
    internal sealed class FittedMasts
    {
        internal readonly IReadOnlyDictionary<Mast, StayShaftGeometry> Shafts;
        internal readonly MastSectionHierarchy<Mast> Hierarchy;

        internal FittedMasts(BoatRefs boat)
        {
            var shafts = ReadShafts(boat: boat);
            Shafts = shafts;
            Hierarchy = new MastSectionHierarchy<Mast>(
                fitted: shafts.Keys,
                requirements: RequiredMasts
            );
        }

        // Resolve a topmast through fitted part requirements, even when the two
        // shafts are offset. A missing capsule still has a native installation base.
        internal Vector3 BasePoint(Mast section, out float radius)
        {
            var root = Hierarchy.BaseOf(section: section);
            if (root && Shafts.TryGetValue(root, out var shaft))
            {
                radius = shaft.Radius;
                return shaft.Bottom;
            }
            radius = 0;
            return section.transform.TransformPoint(position: Vector3.back * section.mastHeight);
        }

        // The walking model may be displaced from the visible boat. Probe only
        // this boat near the mast foot, excluding the shaft itself and triggers.
        internal Vector3 DeckPoint(BoatRefs boat, Mast section, Vector3 aft, float clearance)
        {
            const float range = 2f;
            var foot = BasePoint(section: section, radius: out float radius);
            var anchor = foot + aft.normalized * (radius + clearance);
            if (!boat.walkCol || !boat.boatModel)
                return anchor;
            var root = Hierarchy.BaseOf(section: section);
            if (!root)
                root = section;
            var up = boat.transform.up;
            var worldToWalk = boat.walkCol.localToWorldMatrix * boat.boatModel.worldToLocalMatrix;
            var ray = WinchCaptureGeometry.TransformRay(
                transform: worldToWalk,
                ray: new Ray(origin: anchor + up * range, direction: -up),
                distanceScale: out float scale
            );
            if (!(scale > 0))
                return anchor;
            float correction = 0;
            float nearest = range;
            foreach (var collider in boat.walkCol.GetComponentsInChildren<Collider>())
            {
                if (
                    !collider.enabled
                    || collider.isTrigger
                    || (root.walkColMast && collider.transform.IsChildOf(root.walkColMast))
                )
                    continue;
                if (
                    collider.Raycast(ray: ray, hitInfo: out var hit, maxDistance: 2 * range * scale)
                    && Vector3.Dot(hit.normal, -ray.direction) > .5f
                )
                {
                    float delta = range - hit.distance / scale;
                    if (Mathf.Abs(delta) >= nearest)
                        continue;
                    correction = delta;
                    nearest = Mathf.Abs(delta);
                }
            }
            return anchor + up * correction;
        }

        private static IEnumerable<Mast> RequiredMasts(Mast mast)
        {
            var option = mast.GetComponent<BoatPartOption>();
            if (!option || option.requires == null)
                yield break;
            foreach (var part in option.requires)
                if (part && part.GetComponent<Mast>() is Mast parent)
                    yield return parent;
        }

        private static Vector3 Direction(CapsuleCollider c) =>
            c.direction == 0 ? Vector3.right
            : c.direction == 1 ? Vector3.up
            : Vector3.forward;

        private static Dictionary<Mast, StayShaftGeometry> ReadShafts(BoatRefs boat)
        {
            var result = new Dictionary<Mast, StayShaftGeometry>();
            if (!boat || boat.masts == null)
                return result;
            var up = boat.transform.up;
            foreach (var mast in boat.masts)
            {
                if (!mast || mast.onlyStaysails || !mast.gameObject.activeInHierarchy)
                    continue;
                var c = mast.GetComponent<CapsuleCollider>();
                if (!c || !(c.height > 0))
                    continue;
                var axis = Direction(c);
                var delta = mast.transform.TransformVector(axis * (0.5f * c.height));
                if (Vector3.Dot(delta, up) < 0)
                    delta = -delta;
                var center = mast.transform.TransformPoint(c.center);
                var scale = mast.transform.lossyScale;
                float radiusScale = Mathf.Max(
                    c.direction == 0 ? 0 : Mathf.Abs(scale.x),
                    c.direction == 1 ? 0 : Mathf.Abs(scale.y),
                    c.direction == 2 ? 0 : Mathf.Abs(scale.z)
                );
                var shaft = new StayShaftGeometry(
                    center - delta,
                    center + delta,
                    c.radius * radiusScale
                );
                if (shaft.Upright(up))
                    result[mast] = shaft;
            }
            return result;
        }
    }
}
