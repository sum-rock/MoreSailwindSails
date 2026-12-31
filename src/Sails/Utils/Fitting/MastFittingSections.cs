// Tracks connected shafts in a sail's neutral frame without resetting the live hinge.
using System.Collections.Generic;
using MoreSailwindSails.Boats.Rigging;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal sealed class MastFittingSections
    {
        private readonly List<StayShaftGeometry> sections = new List<StayShaftGeometry>();
        private Mast[] active = new Mast[0];
        private float baseHead,
            highest,
            nextCheck;
        private Vector3 neutralPosition;
        private bool refit;
        internal Vector3? DeckPoint { get; private set; }
        internal float Highest => highest;
        internal bool HasUpper => sections.Count != 0;

        internal void Fit(Vector3 origin)
        {
            neutralPosition = origin;
            refit = true;
        }

        internal bool Refresh(
            BoatRefs vessel,
            Mast lower,
            Transform frame,
            float? deckClearance = null
        )
        {
            if (!refit && Time.unscaledTime < nextCheck)
                return false;
            nextCheck = Time.unscaledTime + 0.5f;
            if (!LayoutChanged(vessel: vessel) && !refit)
                return false;
            ReadSections(vessel: vessel, lower: lower, frame: frame, deckClearance: deckClearance);
            refit = false;
            return true;
        }

        internal (Vector3 center, Vector3 axis, float radius) Seat(
            float height,
            Quaternion swing,
            float baseRadius
        ) =>
            MastFittingGeometry.UpperSeat(
                sections: sections,
                baseHead: baseHead,
                height: height,
                swing: swing,
                baseRadius: baseRadius
            );

        // Check for changed mast options separately from physics fitting. Changing
        // a topmast must not reset the hinge or rebuild the sail's cloth.
        private bool LayoutChanged(BoatRefs vessel)
        {
            var masts = vessel ? vessel.masts : null;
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

        private void ReadSections(
            BoatRefs vessel,
            Mast lower,
            Transform frame,
            float? deckClearance
        )
        {
            sections.Clear();
            DeckPoint = null;

            var mastToFrame = Matrix4x4
                .TRS(neutralPosition + frame.localPosition, frame.localRotation, Vector3.one)
                .inverse;
            highest = baseHead = mastToFrame.MultiplyPoint3x4(Vector3.zero).y;
            if (!vessel)
                return;
            var boat = vessel.transform;
            var boatToFrame =
                mastToFrame
                * MastMeasurement.RelativeMatrix(node: lower.transform, parent: boat).inverse;
            var fitted = new FittedMasts(boat: vessel);
            if (deckClearance.HasValue)
            {
                var aft = lower.transform.TransformVector(
                    vector: frame.localRotation * Vector3.back
                );
                var point = fitted.DeckPoint(
                    boat: vessel,
                    section: lower,
                    aft: aft,
                    clearance: deckClearance.Value * aft.magnitude
                );
                DeckPoint = boatToFrame.MultiplyPoint3x4(
                    point: boat.InverseTransformPoint(position: point)
                );
            }
            foreach (var section in fitted.Hierarchy.ConnectedSections(section: lower))
            {
                if (section == lower)
                    continue;
                var shaft = section.GetComponent<CapsuleCollider>();
                if (!shaft)
                    continue;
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
    }
}
