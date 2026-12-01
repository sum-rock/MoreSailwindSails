using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailMastInstallationGeometry
    {
        internal static Vector3 AtHeight(Vector3 bottom, Vector3 top, float height)
        {
            if (
                !Finite(bottom.x)
                || !Finite(bottom.y)
                || !Finite(bottom.z)
                || !Finite(top.x)
                || !Finite(top.y)
                || !Finite(top.z)
                || !Finite(height)
                || top.y - bottom.y < 0.01f
            )
                throw new ArgumentException("Expected a finite, upward mast segment.");
            float t = (height - bottom.y) / (top.y - bottom.y);
            var point = bottom + (top - bottom) * t;
            point.y = height;
            return point;
        }

        // Compare shaft positions at the same boat-local height, so mast rake
        // does not turn a higher section of one mast into a second mast aft.
        internal static Vector3 Station(Vector3 head, Vector3 axis, float sectionHeight)
        {
            if (Math.Abs(axis.y) > 0.0001f)
                head -= axis * (head.y / axis.y);
            return new Vector3(head.x, sectionHeight, head.z);
        }

        internal static bool SelectMastheads(
            Vector3[] stations,
            int mounted,
            out int fore,
            out int aft
        )
        {
            fore = mounted;
            aft = -1;
            if (mounted < 0)
                return false;
            var origin = stations[mounted];
            for (int i = 0; i < stations.Length; i++)
            {
                var point = stations[i];
                if (!Finite(point.y) || !Finite(point.z))
                    continue;
                if (SameStation(point, origin))
                {
                    if (point.y > stations[fore].y)
                        fore = i;
                }
                else if (
                    point.z < origin.z
                    && (
                        aft < 0
                        || (
                            SameStation(point, stations[aft])
                                ? point.y > stations[aft].y
                                : point.z > stations[aft].z
                        )
                    )
                )
                    aft = i;
            }
            return aft >= 0;
        }

        // Allow a centimetre of alignment error for separately modelled sections.
        private static bool SameStation(Vector3 a, Vector3 b) =>
            Math.Abs(a.x - b.x) < 0.01f && Math.Abs(a.z - b.z) < 0.01f;

        // Check the neutral sheet, not a solid volume filled to maximum billow
        // on both tacks. The offset luff normally needs no mast clipping.
        internal static bool CollisionStrip(
            float width,
            int column,
            float mastClearance,
            out Vector3 center,
            out Vector3 size
        )
        {
            float step = width / FishermansFlyingSailGeometry.Columns;
            float start = Math.Max((column + 0.05f) * step, mastClearance);
            float end = (column + 0.95f) * step;
            // Both edges expand aft: use the narrow end to keep each strip
            // inscribed below the rising head and above the falling foot.
            float head = start * FishermansFlyingSailGeometry.EdgeSlope;
            float foot = -width * FishermansFlyingSailGeometry.ForeDepthRatio - head;
            center = new Vector3((head + foot) * 0.5f, 0, -width + (start + end) * 0.5f);
            size = new Vector3(
                Math.Max(0.01f, head - foot - 0.1f),
                0.05f,
                Math.Max(0.001f, end - start)
            );
            return end > start;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
