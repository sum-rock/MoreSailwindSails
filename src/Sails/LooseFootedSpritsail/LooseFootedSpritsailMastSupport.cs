// Resolves physically connected mast sections without changing the sail's saved mount.
using MoreSailwindSails.Boats.Rigging;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal static class LooseFootedSpritsailMastSupport
    {
        internal static float Height(Mast mast)
        {
            float height = mast.mastHeight;
            var fitted = new FittedMasts(boat: mast.GetComponentInParent<BoatRefs>());
            foreach (var candidate in fitted.Hierarchy.ConnectedSections(section: mast))
            {
                // Native mast origins are at their heads; local Z runs along the shaft.
                float top =
                    mast.transform.InverseTransformPoint(position: candidate.transform.position).z
                    + mast.mastHeight;
                if (LooseFootedSpritsailFittingGeometry.Finite(value: top))
                    height = Mathf.Max(a: height, b: top);
            }
            return height;
        }
    }
}
