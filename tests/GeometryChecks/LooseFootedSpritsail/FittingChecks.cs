// Exercises neutral mast fitting, independent resizing, rigid hardware and attachment preservation.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;
using Struck = MoreSailwindSails.Sails.LooseFootedSpritsail.LooseFootedSpritsailStruckBakedAsset;

namespace MoreSailwindSails.Tests.GeometryChecks.LooseFootedSpritsail;

internal static class FittingChecks
{
    private static void CheckConnectedSections()
    {
        // Leopard top -> mid -> base and Chronian topgallant -> top -> base.
        // Only the dictionary keys represent fitted physical masts.
        var requires = new Dictionary<string, string[]>
        {
            ["leopard base"] = new[] { "shrouds" },
            ["leopard mid"] = new[] { "leopard base", "shrouds" },
            ["leopard top"] = new[] { "leopard mid", "shrouds" },
            ["chronian base"] = Array.Empty<string>(),
            ["chronian top"] = new[] { "chronian base", "shrouds" },
            ["chronian topgallant"] = new[] { "reinforcement", "chronian top" },
            ["adjacent section"] = new[] { "reinforcement" },
            ["unsupported top"] = new[] { "inactive base" },
            ["ambiguous"] = new[] { "leopard base", "chronian base" },
            ["cycle A"] = new[] { "cycle B" },
            ["cycle B"] = new[] { "cycle A" },
        };
        var hierarchy = new MastSectionHierarchy<string>(
            fitted: requires.Keys,
            requirements: section => requires[section]
        );
        foreach (
            var group in new[]
            {
                new[] { "leopard base", "leopard mid", "leopard top" },
                new[] { "chronian base", "chronian top", "chronian topgallant" },
                new[] { "adjacent section" },
                new[] { "unsupported top" },
                new[] { "ambiguous" },
                new[] { "cycle A" },
                new[] { "cycle B" },
            }
        )
        foreach (var mounted in group)
        {
            var sections = new HashSet<string>(hierarchy.ConnectedSections(section: mounted));
            if (hierarchy.BaseOf(section: mounted) != group[0] || !sections.SetEquals(group))
                throw new Exception($"Incorrect mast requirements for {mounted}.");
        }
        if (
            !hierarchy.IsBaseMast(section: "chronian base")
            || hierarchy.IsTopmast(section: "chronian base")
            || !hierarchy.IsTopmast(section: "chronian top")
            || !hierarchy.IsTopmast(section: "chronian topgallant")
            || hierarchy.IsBaseMast(section: "chronian topgallant")
            || !hierarchy.AreConnected(first: "chronian topgallant", second: "chronian base")
            || hierarchy.AreConnected(first: "chronian top", second: "leopard mid")
        )
            throw new Exception(
                "Fitted lower and upper sections must resolve on their own physical mast."
            );

        foreach (string unknown in new[] { "ambiguous", "cycle A", "inactive base", null })
            if (
                hierarchy.IsBaseMast(section: unknown)
                || hierarchy.IsTopmast(section: unknown)
                || hierarchy.AreConnected(first: unknown, second: "leopard base")
            )
                throw new Exception(
                    "An unresolved section must not assert a mast role or connection."
                );
    }

    private static void CheckTopsailFit()
    {
        foreach (
            var data in new[]
            {
                LooseFootedSpritsailMkABakedAsset.Create(),
                LooseFootedSpritsailMkBBakedAsset.Create(),
            }
        )
            Near(
                actual: LooseFootedSpritsailFittingGeometry.TopsailRise(data: data, scale: 2),
                expected: 0
            );
        var cut = LooseFootedSpritsailMkCBakedAsset.Create();
        float rise = LooseFootedSpritsailFittingGeometry.TopsailRise(data: cut, scale: 1);
        if (rise <= 0)
            throw new Exception("Mk.C requires topsail support above the throat.");
        Near(
            actual: LooseFootedSpritsailFittingGeometry.TopsailRise(data: cut, scale: 2),
            expected: rise * 2
        );
        bool Fits(float height, float mast) =>
            MastFittingGeometry.FitsTopsail(
                luff: 8,
                installHeight: height,
                maximumHeight: MastFittingGeometry.MaximumHeight(
                    mastHeight: mast,
                    supportHeight: mast,
                    rise: rise
                )
            );
        if (
            !Fits(height: 8, mast: 8 + rise)
            || Fits(height: 8, mast: 8 + rise - 0.01f)
            || Fits(height: 9, mast: 8 + rise)
        )
            throw new Exception("Mk.C must fit both its tack and deployed topsail on the mast.");
    }

    private static void CheckMirroring()
    {
        foreach (
            var data in new[]
            {
                LooseFootedSpritsailMkABakedAsset.Create(),
                LooseFootedSpritsailMkBBakedAsset.Create(),
                LooseFootedSpritsailMkCBakedAsset.Create(),
            }
        )
        foreach (float size in new[] { 0.5f, 1f, 2f })
        {
            var pose = LooseFootedSpritsailFittingGeometry.Pose(
                data: data,
                baseScale: 1,
                height: size,
                width: 1.3f,
                mastRadius: 0.2f
            );
            var mirror = LooseFootedSpritsailFittingGeometry.MirrorScale(flipped: true);
            foreach (
                var part in new[]
                {
                    pose.Sail,
                    pose.Sprit,
                    pose.Struck,
                    pose.SnotterAssembly,
                    pose.RotationPlate,
                }
            )
            {
                var point = part.MultiplyPoint3x4(point: new Vector3(x: 0.1f, y: 0.2f, z: 0.3f));
                var reflected = Vector3.Scale(a: mirror, b: point);
                Near(actual: reflected.x, expected: -point.x);
                Near(actual: reflected.y, expected: point.y);
                Near(actual: reflected.z, expected: point.z);
                Near(actual: reflected.magnitude, expected: point.magnitude);
                if (
                    (Vector3.Scale(a: mirror, b: reflected) - point).sqrMagnitude > 1e-8f
                    || (
                        Vector3.Scale(
                            a: LooseFootedSpritsailFittingGeometry.MirrorScale(flipped: false),
                            b: point
                        ) - point
                    ).sqrMagnitude > 1e-8f
                )
                    throw new Exception(
                        "Spritsail mirroring must preserve and restore the authored pose."
                    );
            }
        }
    }

    internal static void Run()
    {
        CheckMirroring();
        foreach (
            var cut in new[]
            {
                LooseFootedSpritsailMkABakedAsset.Create(),
                LooseFootedSpritsailMkBBakedAsset.Create(),
                LooseFootedSpritsailMkCBakedAsset.Create(),
                LooseFootedSpritsailMkDBakedAsset.Create(),
            }
        )
        {
            float baseScale = LooseFootedSpritsailFittingGeometry.BaseScale(
                data: cut,
                fullGaffHeight: 8.8f
            );
            foreach (float height in new[] { 0.2f, 1f, 3f })
            {
                Near(
                    actual: (
                        LooseFootedSpritsailFittingGeometry.Corner(data: cut, index: cut.Throat).y
                        - LooseFootedSpritsailFittingGeometry.Corner(data: cut, index: cut.Tack).y
                    )
                        * baseScale
                        * height,
                    expected: 8.8f * height
                );
                var pose = LooseFootedSpritsailFittingGeometry.Pose(
                    data: cut,
                    baseScale: baseScale,
                    height: height,
                    width: 1.4f,
                    mastRadius: 0.3f
                );
                var set = LooseFootedSpritsailTransform.Scale(matrix: pose.Sprit);
                var struck = LooseFootedSpritsailTransform.Scale(matrix: pose.Struck);
                Near(
                    actual: pose.Struck.MultiplyPoint3x4(point: Vector3.zero),
                    expected: pose.Sprit.MultiplyPoint3x4(point: Vector3.zero)
                );
                Near(actual: struck.x, expected: set.x);
                Near(actual: struck.y, expected: set.y);
                Near(
                    actual: struck.z * Struck.SpritLength,
                    expected: -set.z * cut.Sprit.BoundsMin.z
                );
            }
        }
        CheckTopsailFit();
        CheckConnectedSections();
        var data = LooseFootedSpritsailMkABakedAsset.Create();
        float scale = LooseFootedSpritsailFittingGeometry.BaseScale(
            data: data,
            fullGaffHeight: 8.8f
        );
        Near(actual: scale, expected: 8.8f / 20.8f);
        var originalPeak = LooseFootedSpritsailFittingGeometry.Corner(data: data, index: data.Peak);
        var reference = LooseFootedSpritsailTransform.InversePoint(
            matrix: data.Sprit.RestTransform,
            point: originalPeak
        );
        foreach (float radius in new[] { 0.025f, 0.1f, 0.3f, 0.75f, 1.5f })
        foreach (float height in new[] { 0.2f, 0.5f, 1f, 2f, 3f })
        foreach (float width in new[] { 0.2f, 0.7f, 1f, 1.8f, 3f })
        {
            var pose = LooseFootedSpritsailFittingGeometry.Pose(
                data: data,
                baseScale: scale,
                height: height,
                width: width,
                mastRadius: radius
            );
            Near(
                actual: pose.Struck.MultiplyPoint3x4(point: Vector3.zero),
                expected: pose.Sprit.MultiplyPoint3x4(point: Vector3.zero)
            );
            Near(
                actual: LooseFootedSpritsailTransform.Scale(matrix: pose.Struck),
                expected: LooseFootedSpritsailTransform.Scale(matrix: pose.Sprit)
            );
            var throat = pose.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Throat]);
            var tack = pose.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Tack]);
            var peak = pose.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Peak]);
            Near(actual: throat.y, expected: 0);
            Near(actual: throat.y - tack.y, expected: 8.8f * height);
            Near(
                actual: throat.z,
                expected: -radius - LooseFootedSpritsailFittingGeometry.Clearance
            );
            Near(actual: Math.Abs(throat.z - peak.z), expected: 14 * scale * width);
            Near(actual: pose.Sprit.MultiplyPoint3x4(point: reference), expected: peak);
            Near(
                actual: LooseFootedSpritsailTransform.Scale(matrix: pose.Sprit).x,
                expected: LooseFootedSpritsailTransform.Scale(matrix: pose.Sprit).y
            );
            Near(
                actual: LooseFootedSpritsailTransform.Scale(matrix: pose.SnotterAssembly).x,
                expected: LooseFootedSpritsailTransform.Scale(matrix: pose.SnotterAssembly).y
            );
            Near(
                actual: LooseFootedSpritsailTransform.Scale(matrix: pose.SnotterAssembly).x,
                expected: LooseFootedSpritsailTransform.Scale(matrix: pose.SnotterAssembly).z
            );
            // Measured from the authored collar alone; the rod reaches closer to the axis.
            float inner =
                0.303631538f * LooseFootedSpritsailTransform.Scale(matrix: pose.SnotterAssembly).x;
            Near(actual: inner, expected: radius + 0.001f);
            // The rod/snotter hinge retains its position relative to the fitted collar.
            var hingeInCollar = LooseFootedSpritsailTransform.InversePoint(
                matrix: pose.SnotterAssembly,
                point: pose.Sprit.MultiplyPoint3x4(point: Vector3.zero)
            );
            var expectedHinge = LooseFootedSpritsailTransform.InversePoint(
                matrix: data.SnotterAssembly.RestTransform,
                point: data.Sprit.RestTransform.MultiplyPoint3x4(point: Vector3.zero)
            );
            Near(actual: hingeInCollar, expected: expectedHinge);
            var frame = LooseFootedSpritsailTransform.TRS(
                pos: new Vector3(x: 13, y: -8, z: 2),
                q: new Quaternion(x: 0.1825742f, y: 0.3651484f, z: -0.5477226f, w: 0.7302967f),
                s: new Vector3(x: 1.1f, y: 0.9f, z: 1.3f)
            );
            Near(
                actual: (frame * pose.Sprit).MultiplyPoint3x4(point: reference),
                expected: frame.MultiplyPoint3x4(point: peak)
            );
        }
        foreach (float invalid in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
        {
            Reject(action: () =>
                LooseFootedSpritsailFittingGeometry.BaseScale(data: data, fullGaffHeight: invalid)
            );
            Reject(action: () =>
                LooseFootedSpritsailFittingGeometry.Pose(
                    data: data,
                    baseScale: scale,
                    height: invalid,
                    width: 1,
                    mastRadius: 0.3f
                )
            );
            Reject(action: () =>
                LooseFootedSpritsailFittingGeometry.Pose(
                    data: data,
                    baseScale: scale,
                    height: 1,
                    width: 1,
                    mastRadius: invalid
                )
            );
        }
        Console.WriteLine(
            "PASS: 125 spritsail radius/height/width fittings, rigid collar/rod, circular spar, peak alignment and transformed frames."
        );
    }

    private static void Reject(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException)
        {
            return;
        }
        throw new Exception("Accepted invalid spritsail fitting dimensions.");
    }

    private static void Near(float actual, float expected)
    {
        if (!MastFittingGeometry.Finite(value: actual) || Math.Abs(actual - expected) > 0.0001f)
            throw new Exception($"Expected {expected}, got {actual}.");
    }

    private static void Near(Vector3 actual, Vector3 expected)
    {
        if (
            !MastFittingGeometry.Finite(value: actual.sqrMagnitude)
            || (actual - expected).sqrMagnitude > 1e-8f
        )
            throw new Exception($"Expected {expected}, got {actual}.");
    }
}
