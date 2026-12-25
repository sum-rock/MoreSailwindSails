// Calculates deployed mast limits, shaft cross sections and spar travel.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal static class MastFittingGeometry
    {
        internal static float BaseScale(float throat, float tack, float referenceLuff)
        {
            float luff = throat - tack;
            if (!Finite(luff) || luff <= 0 || !Finite(referenceLuff) || referenceLuff <= 0)
                throw new ArgumentException(
                    "Expected positive authored and reference luff heights."
                );
            return referenceLuff / luff;
        }

        // Measure the deployed topsail only, excluding any following ringtail vertices.
        internal static float TopsailRise(
            Vector3[] vertices,
            Matrix4x4 rest,
            int start,
            int end,
            float throat,
            float scale
        )
        {
            float top = throat;
            for (int i = start; i < end; i++)
                top = Math.Max(top, rest.MultiplyPoint3x4(point: vertices[i]).y);
            return (top - throat) * scale;
        }

        internal static float MinimumHeight(
            float throat,
            float tack,
            float hardware,
            float verticalScale
        ) => (throat - Math.Min(tack, hardware)) * verticalScale;

        internal static float MaximumHeight(float mastHeight, float supportHeight, float rise) =>
            Math.Min(mastHeight, supportHeight - rise);

        // Keep the lowest attachment on the mast even when the preview is too tall to install.
        internal static float PreviewHeight(
            float requestedHeight,
            float minimumHeight,
            float mastHeight,
            float supportHeight,
            float rise
        ) =>
            Math.Max(
                minimumHeight,
                Math.Min(
                    requestedHeight,
                    MaximumHeight(mastHeight: mastHeight, supportHeight: supportHeight, rise: rise)
                )
            );

        internal static bool FitsMast(
            float minimumHeight,
            float rise,
            float installHeight,
            float mastHeight,
            float supportHeight
        ) =>
            installHeight >= minimumHeight - 0.0001f
            && installHeight
                <= MaximumHeight(mastHeight: mastHeight, supportHeight: supportHeight, rise: rise)
                    + 0.0001f;

        internal static Matrix4x4 PivotRotation(Vector3 center, Vector3 axis, float degrees)
        {
            float halfAngle = degrees * (float)Math.PI / 360;
            var imaginary = axis.normalized * (float)Math.Sin(halfAngle);
            var rotation = new Quaternion(
                x: imaginary.x,
                y: imaginary.y,
                z: imaginary.z,
                w: (float)Math.Cos(halfAngle)
            );
            var matrix = Matrix4x4.Rotate(rotation);
            var offset = center - rotation * center;
            matrix.m03 = offset.x;
            matrix.m13 = offset.y;
            matrix.m23 = offset.z;
            return matrix;
        }

        // Intersect the shaft with the plane through a hardware attachment.
        internal static float MastRadius(
            Vector3[] vertices,
            int[] triangles,
            Matrix4x4 matrix,
            Vector3 center,
            Vector3 axis
        )
        {
            float radius = 0;
            for (int i = 0; i < triangles.Length; i += 3)
            for (int edge = 0; edge < 3; edge++)
            {
                var a = matrix.MultiplyPoint3x4(point: vertices[triangles[i + edge]]) - center;
                var b =
                    matrix.MultiplyPoint3x4(point: vertices[triangles[i + (edge + 1) % 3]])
                    - center;
                float da = Vector3.Dot(lhs: a, rhs: axis);
                float db = Vector3.Dot(lhs: b, rhs: axis);
                if ((da > 0 && db > 0) || (da < 0 && db < 0))
                    continue;
                var point = da == db ? a : Vector3.Lerp(a: a, b: b, t: da / (da - db));
                radius = Math.Max(radius, point.magnitude);
            }
            return radius;
        }

        internal static float ClampScale(float value) =>
            Mathf.Clamp(value: value, min: 0.2f, max: 3f);

        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
