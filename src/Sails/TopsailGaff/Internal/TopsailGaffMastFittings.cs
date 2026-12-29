// Fits the pinrails, blocks and sliding hoops to the mast without moving the sail hinge.
using System.Collections.Generic;
using MoreSailwindSails.Boats.Rigging;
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
        private readonly List<StayShaftGeometry> sections = new List<StayShaftGeometry>();
        private readonly Matrix4x4[] routes = new Matrix4x4[Blocks.Length];
        private Mast[] active = new Mast[0];
        private float baseHead,
            highest,
            nextCheck;
        private Quaternion swing = Quaternion.identity;
        private Quaternion lastRotation;
        private Vector3 neutralPosition;
        private bool refit;

        internal TopsailGaffMastFittings(TopsailGaffRig rig) => this.rig = rig;

        internal void Fit(Vector3 origin)
        {
            neutralPosition = origin;
            refit = true;
        }

        // Check for changed mast options separately from physics fitting. Changing
        // a topmast must not reset the hinge or rebuild the sail's cloth.
        private bool LayoutChanged()
        {
            var masts = rig.Boat ? rig.Boat.masts : null;
            bool changed = active.Length != (masts?.Length ?? 0);
            if (changed)
                active = new Mast[masts?.Length ?? 0];
            for (int i = 0; i < active.Length; i++)
            {
                var mast = masts[i];
                if (!mast || !mast.gameObject.activeInHierarchy)
                    mast = null;
                if (ReferenceEquals(active[i], mast))
                    continue;
                active[i] = mast;
                changed = true;
            }
            return changed;
        }

        private void ReadSections()
        {
            sections.Clear();
            var frame = rig.Frame;
            var mastToFrame = Matrix4x4
                .TRS(neutralPosition + frame.localPosition, frame.localRotation, Vector3.one)
                .inverse;
            highest = baseHead = mastToFrame.MultiplyPoint3x4(Vector3.zero).y;
            if (!rig.Boat)
                return;
            var boat = rig.Boat.transform;
            var boatToFrame =
                mastToFrame
                * MastMeasurement.RelativeMatrix(node: rig.Mast.transform, parent: boat).inverse;
            var fitted = new FittedMasts(boat: rig.Boat);
            foreach (var section in fitted.Hierarchy.ConnectedSections(section: rig.Mast))
            {
                if (section == rig.Mast)
                    continue;
                var shaft = section.GetComponent<CapsuleCollider>();
                var matrix =
                    boatToFrame
                    * MastMeasurement.RelativeMatrix(node: section.transform, parent: boat);
                var center = matrix.MultiplyPoint3x4(point: shaft.center);
                var half = matrix.MultiplyVector(
                    vector: MastMeasurement.CapsuleAxis(collider: shaft) * (shaft.height * 0.5f)
                );
                if (half.y < 0)
                    half = -half;
                float head = matrix.MultiplyPoint3x4(point: Vector3.zero).y;
                float radius = MastMeasurement.CapsuleRadius(collider: shaft, matrix: matrix);
                if (head <= baseHead || half.y < 0.001f || !(radius > 0))
                    continue;
                var top = center + half * ((head - center.y) / half.y);
                sections.Add(
                    new StayShaftGeometry(bottom: center - half, top: top, radius: radius)
                );
                highest = Mathf.Max(highest, head);
            }
        }

        internal bool Refresh()
        {
            if (refit || Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + 0.5f;
                if (LayoutChanged() || refit)
                {
                    ReadSections();
                    refit = true;
                }
            }
            var rotation = rig.transform.localRotation;
            if (!refit && rotation == lastRotation)
                return false;
            lastRotation = rotation;
            // The rails stay aligned with the lower mast even without a topmast.
            var frame = rig.Frame.localRotation;
            swing = Quaternion.Inverse(frame) * Quaternion.Inverse(rotation) * frame;
            rig.PinRails.localRotation = swing;
            if (!refit && sections.Count == 0)
                return true;
            refit = false;
            float scale = rig.AssemblyRoot.localScale.y;
            float ceiling = highest;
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
            var seat = TopsailGaffFittingGeometry.UpperSeat(
                sections: sections,
                baseHead: baseHead,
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
