// Calculates deployed mast limits, shaft cross sections and spar travel.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Boats.Rigging;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal static class MastFittingGeometry
    {
        // Keep a fitting on its current section through the overlap at a masthead.
        internal static (Vector3 center, Vector3 axis, float radius) UpperSeat(
            List<StayShaftGeometry> sections,
            float baseHead,
            float height,
            Quaternion swing,
            float baseRadius
        )
        {
            if (height > baseHead)
            {
                StayShaftGeometry best = default;
                float top = float.PositiveInfinity;
                foreach (var section in sections)
                    if (
                        section.Bottom.y <= height
                        && section.Top.y >= height
                        && section.Top.y < top
                    )
                    {
                        best = section;
                        top = section.Top.y;
                    }
                if (best.Radius > 0)
                {
                    var delta = best.Top - best.Bottom;
                    var center = best.Bottom + delta * ((height - best.Bottom.y) / delta.y);
                    return (swing * center, swing * delta.normalized, best.Radius);
                }
            }
            return (Vector3.up * height, Vector3.up, baseRadius);
        }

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

        // Match the native movement margin without adding it to the available shaft length.
        private const float MovementTolerance = 0.1f;

        internal static float MaximumHeight(float mastHeight, float supportHeight, float rise) =>
            Math.Min(mastHeight, supportHeight - rise);

        // Resizing also comes through MoveHeldSail, with a distance of zero.
        internal static float TopsailDistance(
            float currentHeight,
            float distance,
            float luff,
            float maximumHeight
        ) =>
            currentHeight + distance > maximumHeight + MovementTolerance
                ? Math.Max(luff, maximumHeight) - currentHeight
                : distance;

        internal static bool FitsTopsail(float luff, float installHeight, float maximumHeight) =>
            luff <= maximumHeight + 0.0001f && installHeight <= maximumHeight + MovementTolerance;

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
