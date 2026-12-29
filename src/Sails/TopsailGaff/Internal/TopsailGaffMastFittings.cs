// Fits the pinrails, blocks and sliding hoops to the mast without moving the sail hinge.
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;
using Struck = MoreSailwindSails.Sails.TopsailGaff.Bakes.TopsailGaffStruckBakedAsset;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffMastFittings
    {
        // Same order as the three halyards in the bake.
        internal static readonly TopsailGaffMeshPart[] Blocks =
        {
            Struck.ThroatBlock,
            Struck.PeakBlock,
            Struck.TopsailBlock,
        };
        private readonly TopsailGaffRig rig;
        private readonly MastFittingSections sections = new MastFittingSections();
        private readonly Matrix4x4[] routes = new Matrix4x4[Blocks.Length];
        private Quaternion swing = Quaternion.identity;
        private Quaternion lastRotation;

        internal TopsailGaffMastFittings(TopsailGaffRig rig) => this.rig = rig;

        internal void Fit(Vector3 origin) => sections.Fit(origin: origin);

        internal bool Refresh()
        {
            bool refit = sections.Refresh(vessel: rig.Boat, lower: rig.Mast, frame: rig.Frame);
            var rotation = rig.transform.localRotation;
            if (!refit && rotation == lastRotation)
                return false;
            lastRotation = rotation;
            // The rails stay aligned with the lower mast even without a topmast.
            var frame = rig.Frame.localRotation;
            swing = Quaternion.Inverse(frame) * Quaternion.Inverse(rotation) * frame;
            rig.PinRails.localRotation = swing;
            if (!refit && !sections.HasUpper)
                return true;
            float scale = rig.AssemblyRoot.localScale.y;
            float ceiling = sections.Highest;
            for (int i = Blocks.Length - 1; i >= 0; i--)
            {
                var part = Blocks[i];
                float height = rig.AssemblyRoot.localPosition.y + part.RestTransform.m13 * scale;
                height = Mathf.Min(height, ceiling - part.BoundsMax.y * scale);
                var block = rig.MastFittings[i];
                Place(node: block, height: height, verticalScale: scale);
                ceiling = height + part.BoundsMin.y * scale;
                routes[i] =
                    MastMeasurement.RelativeMatrix(node: block, parent: rig.Frame)
                    * Matrix4x4.Translate(Vector3.down * part.RestTransform.m13);
            }
            return true;
        }

        internal Vector3 Lead(int route, Vector3 point) =>
            routes[route].MultiplyPoint3x4(point: point);

        internal void Place(Transform node, float height, float verticalScale)
        {
            var seat = sections.Seat(
                height: height,
                swing: swing,
                baseRadius: rig.GaffJaws.localScale.x * rig.Data.ReferenceMastRadius
            );
            float scale = seat.radius / rig.Data.ReferenceMastRadius;
            node.localPosition = seat.center;
            node.localRotation = Quaternion.FromToRotation(Vector3.up, seat.axis);
            node.localScale = new Vector3(scale, verticalScale > 0 ? verticalScale : scale, scale);
        }
    }
}
