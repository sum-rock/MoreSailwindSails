// Computes cut-independent neutral fitting, boom and cloth poses in a Y-up assembly frame.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff
{
    internal static class GaffFittingGeometry
    {
        internal const float Clearance = 0.01f;

        internal static Vector3 MastFoot(Vector3 center, Vector3 axis, float mastHeight) =>
            center + axis * Vector3.Dot(lhs: Vector3.back * mastHeight - center, rhs: axis);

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
            int end = data.HasRingtail ? data.RingtailVertexStart : data.Sail.Vertices.Length;
            for (int i = data.TopsailVertexStart; i < end; i++)
                top = Math.Max(top, Corner(data: data, index: i).y);
            return (top - throat) * scale;
        }

        // The boom jaw pivot sits slightly below the tack.
        internal static float MinimumHeight(GaffAssetData data, float verticalScale) =>
            (Corner(data: data, index: data.Throat).y - data.BoomJaws.RestTransform.m13)
            * verticalScale;

        internal static float PreviewHeight(
            float requestedHeight,
            float minimumHeight,
            float mastHeight,
            float supportHeight,
            float rise
        ) =>
            Math.Max(
                minimumHeight,
                Math.Min(requestedHeight, Math.Min(mastHeight, supportHeight - rise))
            );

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

        internal static Vector3 JawScale(GaffAssetData data, float radius) =>
            Vector3.one * (radius / ReferenceRadius(data: data));

        // Keep the heel seated in the rigid jaws as the spar grows away from the mast.
        internal static Vector3 SparPosition(
            Matrix4x4 spar,
            float assemblyOffset,
            float assemblyWidth,
            float reach
        )
        {
            var direction = ((Vector3)spar.GetColumn(2)).normalized;
            return new Vector3(
                x: 0,
                y: spar.m13,
                z: (-direction.z * reach - assemblyOffset) / assemblyWidth
            );
        }

        internal static Bounds BoomBounds(
            GaffMeshPart boom,
            Matrix4x4 assembly,
            Vector3 position,
            Vector3 localScale
        )
        {
            // The round boom and caps lie on local Z. The halyard tie protrudes
            // above the tip, so the full mesh height overstates clearance along the shaft.
            var center = Vector3.forward * ((boom.BoundsMax.z + boom.BoundsMin.z) * 0.5f);
            var offset =
                GaffTransform.Rotation(matrix: boom.RestTransform)
                * Vector3.Scale(a: center, b: localScale);
            var span = boom.BoundsMax - boom.BoundsMin;
            span.y = span.x;
            var size = Vector3.Scale(a: span, b: localScale);
            var bounds = new Bounds(
                center: assembly.MultiplyPoint3x4(point: position + offset),
                size: assembly.MultiplyVector(vector: size)
            );
            bounds.Expand(amount: 0.02f);
            return bounds;
        }

        // The jaw pivot travels on the mast, one scaled reach along the spar from its heel.
        internal static Vector3 GaffJawPosition(
            float heelHeight,
            Quaternion rotation,
            float reach
        ) => Vector3.up * (heelHeight + (rotation * Vector3.forward).y * reach);

        internal static Matrix4x4 Pose(
            GaffAssetData data,
            float height,
            float width,
            float mastRadius
        )
        {
            if (
                !Finite(height)
                || height <= 0
                || !Finite(width)
                || width <= 0
                || !Finite(mastRadius)
                || mastRadius <= 0
            )
                throw new ArgumentException("Expected positive finite gaff fitting dimensions.");
            var throat = Corner(data: data, index: data.Throat);
            float baseScale = mastRadius / ReferenceRadius(data: data);
            var clothScale = new Vector3(
                x: baseScale * height,
                y: baseScale * height,
                z: baseScale * width
            );
            return GaffTransform.TRS(
                pos: new Vector3(
                    x: 0,
                    y: -throat.y * clothScale.y,
                    z: -mastRadius - Clearance - throat.z * clothScale.z
                ),
                q: Quaternion.identity,
                s: clothScale
            );
        }

        internal static float ClampScale(float value) =>
            Mathf.Clamp(value: value, min: 0.2f, max: 3f);

        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
