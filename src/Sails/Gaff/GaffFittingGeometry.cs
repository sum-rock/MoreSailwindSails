// Computes cut-independent neutral fitting, boom and cloth poses in a Y-up assembly frame.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff
{
    internal static class GaffFittingGeometry
    {
        // A 100% shipyard sail is half the authored size relative to the mast.
        // The jaw openings still fit the full shaft diameter.
        internal const float NominalScale = 0.5f;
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
            int end = data.HasRingtail ? data.RingtailVertexStart : data.Sail.Vertices.Length;
            for (int i = data.TopsailVertexStart; i < end; i++)
                top = Math.Max(top, Corner(data: data, index: i).y);
            return (top - throat) * scale;
        }

        // Reserve room to grow in the shipyard. The luff must fit on the selected
        // mast, while the topsail can extend onto a connected section.
        internal static float InitialScale(
            float baseLuff,
            float baseRise,
            float mastHeight,
            float supportHeight
        )
        {
            float fit = Math.Min(mastHeight / baseLuff, supportHeight / (baseLuff + baseRise));
            return fit >= 1f ? 1f : ClampScale(value: 0.75f * fit);
        }

        internal static float InitialHeight(
            float luff,
            float rise,
            float mastHeight,
            float supportHeight
        )
        {
            // Leave a quarter of the spare height above the topsail for taper at the new seat.
            float spare = Math.Max(0, supportHeight - luff - rise);
            return Math.Min(mastHeight, luff + 0.75f * spare);
        }

        // Moving the boom along a taper changes both dimensions. Recheck the
        // seated sail without applying the player's movement a second time.
        internal static void PlacePreview(
            float requestedHeight,
            float mastHeight,
            float supportHeight,
            float luff,
            float rise,
            Func<float, (float luff, float rise)> place
        )
        {
            float height = requestedHeight;
            // Lowering the throat can increase the rise again on every pass.
            // Allow a smooth taper to converge, but bound work on stepped masts.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float maximum = Math.Min(mastHeight, supportHeight - rise);
                float next = Math.Min(maximum, Math.Max(luff, height));
                if (attempt > 0 && next == height)
                    break;
                height = next;
                (luff, rise) = place(height);
                if (
                    FitsMast(
                        luff: luff,
                        rise: rise,
                        installHeight: height,
                        mastHeight: mastHeight,
                        supportHeight: supportHeight
                    )
                )
                    break;
            }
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

        internal static Vector3 JawScale(GaffAssetData data, float radius) =>
            Vector3.one * (radius / ReferenceRadius(data: data));

        // The boom moves down as the cloth grows. Resolve the seat on a tapered shaft
        // during fitting only, with bounded work for stepped or incomplete mast meshes.
        internal static float BoomRadius(
            float initial,
            float fallback,
            float heightPerRadius,
            Func<float, float> sample
        )
        {
            float radius = initial;
            for (int i = 0; i < 4; i++)
            {
                float measured = sample(radius * heightPerRadius);
                if (!Finite(measured) || measured <= 0)
                    return i == 0 ? fallback : radius;
                if (Math.Abs(measured - radius) < 0.0001f)
                    return measured;
                radius = measured;
            }
            return radius;
        }

        // AssemblyRoot supplies the boom fit. Only a different upper seat needs compensation.
        internal static Vector3 SparScale(Matrix4x4 spar, float mastScale, float baseScale) =>
            GaffTransform.Scale(matrix: spar) * (mastScale / baseScale);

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
            float baseScale = NominalScale * mastRadius / ReferenceRadius(data: data);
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
