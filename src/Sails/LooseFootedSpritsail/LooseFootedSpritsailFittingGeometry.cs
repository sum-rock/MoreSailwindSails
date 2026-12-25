// Computes cut-independent neutral fitting, collar sizing and spar poses in a Y-up assembly frame.
using System;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal static class LooseFootedSpritsailFittingGeometry
    {
        internal static Vector3 MirrorScale(bool flipped) =>
            new Vector3(x: flipped ? -1 : 1, y: 1, z: 1);

        internal const float Clearance = 0.01f;
        internal const float CollarClearance = 0.001f;

        internal static float BaseScale(LooseFootedSpritsailAssetData data, float fullGaffHeight) =>
            MastFittingGeometry.BaseScale(
                throat: Corner(data: data, index: data.Throat).y,
                tack: Corner(data: data, index: data.Tack).y,
                referenceLuff: fullGaffHeight
            );

        internal static Vector3 Corner(LooseFootedSpritsailAssetData data, int index) =>
            data.Sail.RestTransform.MultiplyPoint3x4(point: data.Sail.Vertices[index]);

        // Use deployed geometry, never the current reef pose, for mast support limits.
        internal static float TopsailRise(LooseFootedSpritsailAssetData data, float scale)
        {
            if (data == null || !data.HasTopsail)
                return 0;
            return MastFittingGeometry.TopsailRise(
                vertices: data.Sail.Vertices,
                rest: data.Sail.RestTransform,
                start: data.TopsailVertexStart,
                end: data.Sail.Vertices.Length,
                throat: Corner(data: data, index: data.Throat).y,
                scale: scale
            );
        }

        internal static float MinimumHeight(
            LooseFootedSpritsailAssetData data,
            float verticalScale
        ) =>
            MastFittingGeometry.MinimumHeight(
                throat: Corner(data: data, index: data.Throat).y,
                tack: Corner(data: data, index: data.Tack).y,
                hardware: data.SnotterAssembly.RestTransform.m13,
                verticalScale: verticalScale
            );

        internal static float CollarRadius(LooseFootedSpritsailAssetData data)
        {
            float radius = data.CollarInnerRadius;
            if (!MastFittingGeometry.Finite(radius) || radius <= 0)
                throw new ArgumentException("The snotter requires a measurable inner radius.");
            return radius;
        }

        internal static LooseFootedSpritsailPose Pose(
            LooseFootedSpritsailAssetData data,
            float baseScale,
            float height,
            float width,
            float mastRadius
        )
        {
            if (
                !MastFittingGeometry.Finite(baseScale)
                || baseScale <= 0
                || !MastFittingGeometry.Finite(height)
                || height <= 0
                || !MastFittingGeometry.Finite(width)
                || width <= 0
                || !MastFittingGeometry.Finite(mastRadius)
                || mastRadius <= 0
            )
                throw new ArgumentException(
                    "Expected positive finite spritsail fitting dimensions."
                );
            var throat = Corner(data: data, index: data.Throat);
            var clothScale = new Vector3(x: baseScale, y: baseScale * height, z: baseScale * width);
            var cloth = LooseFootedSpritsailTransform.TRS(
                pos: new Vector3(
                    x: 0,
                    y: -throat.y * clothScale.y,
                    z: -mastRadius - Clearance - throat.z * clothScale.z
                ),
                q: Quaternion.identity,
                s: clothScale
            );
            var snotterOrigin = data.SnotterAssembly.RestTransform.MultiplyPoint3x4(
                point: Vector3.zero
            );
            float hardwareScale = (mastRadius + CollarClearance) / CollarRadius(data: data);
            var hardware =
                LooseFootedSpritsailTransform.TRS(
                    pos: new Vector3(x: 0, y: (snotterOrigin.y - throat.y) * clothScale.y, z: 0),
                    q: Quaternion.identity,
                    s: Vector3.one * hardwareScale
                ) * Matrix4x4.Translate(vector: -snotterOrigin);
            var hinge = hardware.MultiplyPoint3x4(
                point: data.Sprit.RestTransform.MultiplyPoint3x4(point: Vector3.zero)
            );
            var target =
                cloth.MultiplyPoint3x4(point: Corner(data: data, index: data.Peak)) - hinge;
            // The baked peak in spar-local space is a virtual tie point. Retain the authored
            // gap to the physical tip while mapping that virtual point exactly to the cloth peak.
            var reference = LooseFootedSpritsailTransform.InversePoint(
                matrix: data.Sprit.RestTransform,
                point: Corner(data: data, index: data.Peak)
            );
            float thickness = baseScale * (float)Math.Sqrt(height * width);
            float radialSquared =
                thickness * thickness * (reference.x * reference.x + reference.y * reference.y);
            if (Math.Abs(reference.z) < 0.01f || target.sqrMagnitude <= radialSquared)
                throw new ArgumentException("The fitted peak is too close to the sprit hinge.");
            var sparScale = new Vector3(
                x: thickness,
                y: thickness,
                z: (float)Math.Sqrt(target.sqrMagnitude - radialSquared) / Math.Abs(reference.z)
            );
            var restRotation = LooseFootedSpritsailTransform.Rotation(
                matrix: data.Sprit.RestTransform
            );
            var from = restRotation * Vector3.Scale(a: reference, b: sparScale);
            var sparRotation =
                LooseFootedSpritsailTransform.FromTo(from: from, to: target) * restRotation;
            return new LooseFootedSpritsailPose
            {
                Sail = cloth * data.Sail.RestTransform,
                // Keep the bundled spar seated on the same fitted hinge. Its local axes
                // and relative cloth/tie placement come directly from the struck asset.
                Struck = LooseFootedSpritsailTransform.TRS(
                    pos: hinge,
                    q: LooseFootedSpritsailTransform.Rotation(matrix: data.Struck.RestTransform),
                    s: sparScale
                ),
                Sprit = LooseFootedSpritsailTransform.TRS(
                    pos: hinge,
                    q: sparRotation,
                    s: sparScale
                ),
                SnotterAssembly = hardware * data.SnotterAssembly.RestTransform,
                RotationPlate = hardware * data.RotationPlate.RestTransform,
            };
        }
    }

    internal struct LooseFootedSpritsailPose
    {
        internal Matrix4x4 Sail;
        internal Matrix4x4 Struck;
        internal Matrix4x4 Sprit;
        internal Matrix4x4 SnotterAssembly;
        internal Matrix4x4 RotationPlate;
    }
}
