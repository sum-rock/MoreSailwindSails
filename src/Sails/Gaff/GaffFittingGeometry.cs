// Computes cut-independent neutral fitting, boom and cloth poses in a Y-up assembly frame.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff
{
    internal static class GaffFittingGeometry
    {
        internal const float Clearance = 0.01f;

        // Measure the visible shaft where the boom jaws sit, including tapered mast sections.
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

        internal static float BaseScale(GaffAssetData data, float fullGaffHeight)
        {
            float luff =
                Corner(data: data, index: data.Throat).y - Corner(data: data, index: data.Tack).y;
            if (!Finite(luff) || luff <= 0 || !Finite(fullGaffHeight) || fullGaffHeight <= 0)
                throw new ArgumentException(
                    "Expected positive authored and reference luff heights."
                );
            return fullGaffHeight / luff;
        }

        internal static Vector3 Corner(GaffAssetData data, int index) =>
            data.Sail.RestTransform.MultiplyPoint3x4(point: data.Sail.Vertices[index]);

        // Use deployed geometry, never the current reef pose, for mast support limits.
        internal static float TopsailRise(GaffAssetData data, float scale)
        {
            if (data == null || !data.HasTopsail)
                return 0;
            float throat = Corner(data: data, index: data.Throat).y;
            float top = throat;
            for (int i = data.TopsailVertexStart; i < data.Sail.Vertices.Length; i++)
                top = Math.Max(top, Corner(data: data, index: i).y);
            return (top - throat) * scale;
        }

        internal static bool FitsMast(
            float luff,
            float rise,
            float installHeight,
            float mastHeight,
            float supportHeight
        ) =>
            installHeight <= mastHeight + 0.0001f
            && installHeight >= luff - 0.0001f
            && installHeight + rise <= supportHeight + 0.0001f;

        internal static float ReferenceRadius(GaffAssetData data)
        {
            float radius = data.ReferenceMastRadius;
            if (!Finite(radius) || radius <= 0)
                throw new ArgumentException("Expected a positive authored mast radius.");
            return radius;
        }

        internal static float JawWidthScale(
            GaffAssetData data,
            float mastRadius,
            float clothScale
        ) => Mathf.Max(a: 1, b: mastRadius / (ReferenceRadius(data: data) * clothScale));

        internal static GaffPose Pose(
            GaffAssetData data,
            float baseScale,
            float height,
            float width,
            float mastRadius
        )
        {
            if (
                !Finite(baseScale)
                || baseScale <= 0
                || !Finite(height)
                || height <= 0
                || !Finite(width)
                || width <= 0
                || !Finite(mastRadius)
                || mastRadius <= 0
            )
                throw new ArgumentException("Expected positive finite gaff fitting dimensions.");
            var throat = Corner(data: data, index: data.Throat);
            var clothScale = new Vector3(x: baseScale, y: baseScale * height, z: baseScale * width);
            var cloth = GaffTransform.TRS(
                pos: new Vector3(
                    x: 0,
                    y: -throat.y * clothScale.y,
                    z: -mastRadius - Clearance - throat.z * clothScale.z
                ),
                q: Quaternion.identity,
                s: clothScale
            );
            return new GaffPose
            {
                Sail = cloth * data.Sail.RestTransform,
                Boom = cloth * data.Boom.RestTransform,
                Struck = cloth * data.Struck.RestTransform,
            };
        }

        internal static float ClampScale(float value) =>
            Mathf.Clamp(value: value, min: 0.2f, max: 3f);

        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    internal struct GaffPose
    {
        internal Matrix4x4 Sail;
        internal Matrix4x4 Struck;
        internal Matrix4x4 Boom;
    }
}
