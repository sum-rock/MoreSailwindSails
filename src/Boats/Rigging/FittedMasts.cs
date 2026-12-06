// Reads the upright mast shafts and their fitted part dependencies on any boat.
using System.Collections.Generic;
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
