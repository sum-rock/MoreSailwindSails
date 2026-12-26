// Resolves physically connected mast sections without changing the sail's saved mount.
using MoreSailwindSails.Boats.Rigging;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal static class MastSupport
    {
        internal static float MaximumHeight(Mast mast, float rise) =>
            rise <= 0
                ? mast.mastHeight
                : MastFittingGeometry.MaximumHeight(
                    mastHeight: mast.mastHeight,
                    supportHeight: Height(mast: mast),
                    rise: rise
                );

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
                if (MastFittingGeometry.Finite(value: top))
                    height = Mathf.Max(a: height, b: top);
            }
            return height;
        }
    }
}
