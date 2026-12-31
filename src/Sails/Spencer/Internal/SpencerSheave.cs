// Fits one running line around two sheaves using tangent contacts in each block's plane.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Spencer
{
    internal readonly struct SpencerSheave
    {
        internal readonly Vector3 Up,
            Forward;

        private SpencerSheave(Vector3 up, Vector3 forward)
        {
            Up = up;
            Forward = forward;
        }

        internal const int Samples = 9;
        internal const int PointCount = 2 + 2 * Samples;

        // The centres stay on their fittings. Each cheek pair turns to face its own
        // leads, including when the sheet corner rises close to the outer block.
        internal static (SpencerSheave mast, SpencerSheave gaff) Route(
            Vector3[] points,
            Vector3 winch,
            Vector3 mast,
            Vector3 gaff,
            Vector3 clew,
            float radius
        )
        {
            points[0] = winch;
            points[PointCount - 1] = clew;
            // Refine the shared span using the opposite tangent instead of the pin.
            var first = default(SpencerSheave);
            var second = default(SpencerSheave);
            for (int pass = 0; pass < 2; pass++)
            {
                first = Wrap(
                    points: points,
                    start: 1,
                    center: mast,
                    before: winch,
                    after: pass == 0 ? gaff : points[1 + Samples],
                    radius: radius
                );
                second = Wrap(
                    points: points,
                    start: 1 + Samples,
                    center: gaff,
                    before: points[Samples],
                    after: clew,
                    radius: radius
                );
            }
            return (first, second);
        }

        private static SpencerSheave Wrap(
            Vector3[] points,
            int start,
            Vector3 center,
            Vector3 before,
            Vector3 after,
            float radius
        )
        {
            var a = before - center;
            var b = after - center;
            float first = a.magnitude,
                last = b.magnitude;
            if (first < .0001f || last < .0001f)
            {
                for (int i = 0; i < Samples; i++)
                    points[start + i] = center;
                return new SpencerSheave(up: Vector3.up, forward: Vector3.forward);
            }
            a /= first;
            b /= last;
            var forward = (b - a).normalized;
            var up = -(a + b).normalized;
            if (forward.sqrMagnitude < .5f)
                forward = Perpendicular(axis: up);
            if (up.sqrMagnitude < .5f)
                up = Perpendicular(axis: forward);
            double half = Math.Atan2((a + b).magnitude, (b - a).magnitude);
            double entry = half + Math.Asin(Math.Min(1, radius / first));
            double exit = half + Math.Asin(Math.Min(1, radius / last));
            for (int i = 0; i < Samples; i++)
            {
                double angle = -entry + (entry + exit) * i / (Samples - 1);
                points[start + i] =
                    center
                    + radius * (up * (float)Math.Cos(angle) + forward * (float)Math.Sin(angle));
            }
            return new SpencerSheave(up: up, forward: forward);
        }

        private static Vector3 Perpendicular(Vector3 axis) =>
            Vector3
                .Cross(lhs: axis, rhs: Math.Abs(axis.x) < .8f ? Vector3.right : Vector3.up)
                .normalized;
    }
}
