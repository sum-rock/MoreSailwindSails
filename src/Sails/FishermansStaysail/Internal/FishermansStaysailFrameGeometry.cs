// Supplies neutral fitting geometry and mast-relative transformations for staysails.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailFrameGeometry
    {
        internal static Vector3 ProjectOntoMast(Vector3 point, Vector3 forePoint, Vector3 axis) =>
            forePoint + axis * Vector3.Dot(point - forePoint, axis);

        // Slide down the upright shaft to preserve the radial position on its forward face.
        internal static Vector3 CapLeadAtMasthead(
            Vector3 lead,
            Vector3 masthead,
            Vector3 mastAxis,
            Vector3 boatUp
        )
        {
            float excess = Vector3.Dot(lead - masthead, boatUp);
            return excess > 0 ? lead - mastAxis * (excess / Vector3.Dot(mastAxis, boatUp)) : lead;
        }

        // Gather onto the physical stay, retaining fitted width across the mast axis.
        // Installation drop, authored billow and independent luff scaling do not move the bundle.
        internal static Vector3 FurledAftPoint(
            Vector3 fore,
            Vector3 aft,
            Vector3 mastAxis,
            float width
        )
        {
            var stay = aft - fore;
            float span = Vector3.ProjectOnPlane(stay, mastAxis).magnitude;
            return fore + stay * Mathf.Clamp01(width / span);
        }

        internal static Vector3 ModelOffset(Vector3 pivot, Vector3 alignedHead) =>
            pivot - alignedHead;

        internal static bool PositionChanged(Vector3 a, Vector3 b) =>
            (a - b).sqrMagnitude > 0.000004f;
    }
}
