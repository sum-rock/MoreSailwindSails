using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal readonly struct FishermansFlyingSailSheetGuideState
    {
        internal readonly Vector3 Position;
        internal readonly bool MastActive;
        internal readonly bool AttachmentActive;

        internal FishermansFlyingSailSheetGuideState(
            Vector3 position,
            bool mastActive,
            bool attachmentActive
        )
        {
            Position = position;
            MastActive = mastActive;
            AttachmentActive = attachmentActive;
        }
    }

    internal static class FishermansFlyingSailFrameGeometry
    {
        internal const float TieLength = 0.4572f;

        internal static Vector3 LuffPivot(
            Vector3 mastPoint,
            Vector3 mastAxis,
            Vector3 aftReference,
            float mastRadius
        ) => mastPoint + AftDirection(mastPoint, mastAxis, aftReference) * (mastRadius + TieLength);

        internal static Vector3 AftDirection(
            Vector3 mastPoint,
            Vector3 mastAxis,
            Vector3 aftReference
        )
        {
            var axis = mastAxis.normalized;
            var aft = aftReference - mastPoint;
            return (aft - axis * Vector3.Dot(aft, axis)).normalized;
        }

        internal static Vector3 TieAnchor(Vector3 corner, Vector3 mastSurface, Vector3 mastAxis) =>
            mastSurface + mastAxis * Vector3.Dot(corner - mastSurface, mastAxis);

        internal static Vector3 ModelOffset(Vector3 pivot, Vector3 alignedHead) =>
            pivot - alignedHead;

        internal static bool PositionChanged(Vector3 a, Vector3 b) =>
            (a - b).sqrMagnitude > 0.000004f;

        // Positions are relative to the boat. Measure height along its up axis,
        // so heel cannot select a different pulley. Keep the first equal-height guide.
        internal static int HighestGuideIndex(
            IReadOnlyList<FishermansFlyingSailSheetGuideState> guides,
            Vector3 boatUp
        )
        {
            int best = -1;
            float height = float.NegativeInfinity;
            for (int i = 0; i < guides.Count; i++)
            {
                var guide = guides[i];
                if (!guide.MastActive || !guide.AttachmentActive)
                    continue;
                float candidate = Vector3.Dot(guide.Position, boatUp);
                if (float.IsNaN(candidate) || float.IsInfinity(candidate) || candidate <= height)
                    continue;
                best = i;
                height = candidate;
            }
            return best;
        }

        internal static float SheetSlack(float currentLength, float totalLength)
        {
            if (
                currentLength <= 1e-8f
                || float.IsNaN(currentLength)
                || float.IsInfinity(currentLength)
                || float.IsNaN(totalLength)
                || float.IsInfinity(totalLength)
            )
                return 0;
            return Math.Max(0, Math.Min(1, 1 - totalLength / currentLength));
        }

        internal static Vector3 RotateAroundMast(
            Vector3 point,
            Vector3 pivot,
            Vector3 axis,
            float degrees
        )
        {
            if (axis.sqrMagnitude < 0.000001f || float.IsNaN(degrees) || float.IsInfinity(degrees))
                throw new ArgumentException("Expected a mast axis and a finite sheet angle.");
            var direction = axis.normalized;
            var relative = point - pivot;
            float radians = degrees * (float)Math.PI / 180f;
            float cosine = (float)Math.Cos(radians),
                sine = (float)Math.Sin(radians);
            return pivot
                + relative * cosine
                + Vector3.Cross(direction, relative) * sine
                + direction * Vector3.Dot(direction, relative) * (1 - cosine);
        }
    }
}
