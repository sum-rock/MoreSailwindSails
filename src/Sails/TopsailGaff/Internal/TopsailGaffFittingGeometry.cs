// Computes cut-independent neutral fitting, boom and cloth poses in a Y-up assembly frame.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal static class TopsailGaffFittingGeometry
    {
        internal const float Clearance = 0.01f;

        internal const float BaseLuff = 8.8f;

        internal static float BaseScale(TopsailGaffAssetData data) =>
            MastFittingGeometry.BaseScale(
                throat: Corner(data: data, index: data.Throat).y,
                tack: Corner(data: data, index: data.Tack).y,
                referenceLuff: BaseLuff
            );

        internal static float BaseArea(TopsailGaffAssetData data, float scale)
        {
            float area = 0;
            foreach (var triangles in data.Sail.SubmeshTriangles)
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = data.Sail.Vertices[triangles[i]];
                    var b = data.Sail.Vertices[triangles[i + 1]];
                    var c = data.Sail.Vertices[triangles[i + 2]];
                    area += Vector3.Cross(lhs: b - a, rhs: c - a).magnitude / 2;
                }
            return area * scale * scale;
        }

        internal static Vector3 Corner(TopsailGaffAssetData data, int index) =>
            data.Sail.RestTransform.MultiplyPoint3x4(point: data.Sail.Vertices[index]);

        // Use deployed geometry, never the current reef pose, for mast support limits.
        internal static float TopsailRise(TopsailGaffAssetData data, float scale)
        {
            if (data == null || !data.HasTopsail)
                return 0;
            return MastFittingGeometry.TopsailRise(
                vertices: data.Sail.Vertices,
                rest: data.Sail.RestTransform,
                start: data.TopsailVertexStart,
                end: data.HasRingtail ? data.RingtailVertexStart : data.Sail.Vertices.Length,
                throat: Corner(data: data, index: data.Throat).y,
                scale: scale
            );
        }

        internal static float ReferenceRadius(TopsailGaffAssetData data)
        {
            float radius = data.ReferenceMastRadius;
            if (!MastFittingGeometry.Finite(radius) || radius <= 0)
                throw new ArgumentException("Expected a positive authored mast radius.");
            return radius;
        }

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

        internal static Vector3 JawScale(TopsailGaffAssetData data, float radius) =>
            Vector3.one * (radius / ReferenceRadius(data: data));

        // Measure both seats in the deployed pose. Reefing moves the upper jaw
        // along the shaft without changing its opening.
        internal static (float boom, float gaff) JawRadii(
            TopsailGaffAssetData data,
            float verticalScale,
            Func<float, float> sample
        )
        {
            float boom = sample(
                (data.BoomJaws.RestTransform.m13 - Corner(data: data, index: data.Throat).y)
                    * verticalScale
            );
            var spar = data.ReefPoses[0].GaffSparTransform;
            float heel = (spar.m13 - Corner(data: data, index: data.Throat).y) * verticalScale;
            var rotation = TopsailGaffTransform.Rotation(matrix: spar);
            float reachPerRadius = data.GaffJawReach / ReferenceRadius(data: data);
            // A larger jaw reaches farther down the inclined spar. Refine only
            // its seat on a taper, keeping work bounded on stepped shafts.
            float gaff = boom;
            for (int i = 0; i < 3; i++)
            {
                float seat = GaffJawPosition(
                    heelHeight: heel,
                    rotation: rotation,
                    reach: reachPerRadius * gaff
                ).y;
                float measured = sample(seat);
                if (Math.Abs(measured - gaff) < 0.0001f)
                    return (boom, measured);
                gaff = measured;
            }
            return (boom, gaff);
        }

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
            TopsailGaffMeshPart boom,
            Matrix4x4 assembly,
            Vector3 position,
            Vector3 localScale
        )
        {
            // The round boom and caps lie on local Z. The halyard tie protrudes
            // above the tip, so the full mesh height overstates clearance along the shaft.
            var center = Vector3.forward * ((boom.BoundsMax.z + boom.BoundsMin.z) * 0.5f);
            var offset =
                TopsailGaffTransform.Rotation(matrix: boom.RestTransform)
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
            TopsailGaffAssetData data,
            float height,
            float width,
            float mastRadius
        )
        {
            if (
                !MastFittingGeometry.Finite(height)
                || height <= 0
                || !MastFittingGeometry.Finite(width)
                || width <= 0
                || !MastFittingGeometry.Finite(mastRadius)
                || mastRadius <= 0
            )
                throw new ArgumentException("Expected positive finite gaff fitting dimensions.");
            var throat = Corner(data: data, index: data.Throat);
            float baseScale = BaseScale(data: data);
            var clothScale = new Vector3(
                x: baseScale * height,
                y: baseScale * height,
                z: baseScale * width
            );
            return TopsailGaffTransform.TRS(
                pos: new Vector3(
                    x: 0,
                    y: -throat.y * clothScale.y,
                    z: -mastRadius - Clearance - throat.z * clothScale.z
                ),
                q: Quaternion.identity,
                s: clothScale
            );
        }
    }
}
