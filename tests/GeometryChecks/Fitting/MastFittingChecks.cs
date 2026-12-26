// Exercises shared mast limits and measured shaft geometry independently of the rig.
using System;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.Fitting;

internal static class MastFittingChecks
{
    internal static void Run()
    {
        CheckMastRadius();
        Near(actual: MastFittingGeometry.ClampScale(value: 0.1f), expected: 0.2f);
        Near(actual: MastFittingGeometry.ClampScale(value: 7), expected: 3);
        bool Spans(float luff, float height, float support) =>
            MastFittingGeometry.FitsMast(
                minimumHeight: luff,
                rise: 4,
                installHeight: height,
                mastHeight: 10,
                supportHeight: support
            );
        if (
            !Spans(8, 10, 14)
            || Spans(8, 10, 13.99f)
            || Spans(11, 10, 20)
            || Spans(8, 10.01f, 20)
            || Spans(8, 7.99f, 20)
            || !Spans(8, 8, 12)
        )
            throw new Exception("Only the topsail may extend beyond the selected mast.");

        foreach (float requested in new[] { 0f, 9f, 20f })
        {
            float preview = MastFittingGeometry.PreviewHeight(
                requestedHeight: requested,
                minimumHeight: 10,
                maximumHeight: MastFittingGeometry.MaximumHeight(
                    mastHeight: 12,
                    supportHeight: 12,
                    rise: 4
                )
            );
            Near(actual: preview, expected: 10);
            if (
                MastFittingGeometry.FitsMast(
                    minimumHeight: 10,
                    rise: 4,
                    installHeight: preview,
                    mastHeight: 12,
                    supportHeight: 12
                )
            )
                throw new Exception(
                    "An oversized preview must remain invalid at the lowest attachment."
                );
            Near(
                actual: MastFittingGeometry.PreviewHeight(
                    requestedHeight: requested,
                    minimumHeight: 8,
                    maximumHeight: MastFittingGeometry.MaximumHeight(
                        mastHeight: 10,
                        supportHeight: 10,
                        rise: 0
                    )
                ),
                expected: Math.Clamp(requested, 8, 10)
            );
        }
        Near(
            actual: MastFittingGeometry.TopsailRise(
                vertices: new[] { Vector3.up * 2, Vector3.up * 4, Vector3.up * 9 },
                rest: Matrix4x4.identity,
                start: 1,
                end: 2,
                throat: 2,
                scale: 3
            ),
            expected: 6
        );
        Console.WriteLine("PASS: shared placement limits, unsupported previews and topsail range.");
    }

    private static void CheckMastRadius()
    {
        // A tapered square shaft: the fitting must follow the section, not its full bounds.
        var vertices = new Vector3[8];
        var triangles = new int[24];
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? 1 : -1;
            float z = i == 0 || i == 3 ? 1 : -1;
            vertices[i] = new Vector3(x: x, y: 0, z: z);
            vertices[i + 4] = new Vector3(x: x / 2, y: 10, z: z / 2);
            int next = (i + 1) % 4;
            Array.Copy(
                sourceArray: new[] { i, next, i + 4, next, next + 4, i + 4 },
                sourceIndex: 0,
                destinationArray: triangles,
                destinationIndex: i * 6,
                length: 6
            );
        }
        var matrix = new Matrix4x4(
            new Vector4(0, 2, 0, 0),
            new Vector4(0, 0, 3, 0),
            new Vector4(2, 0, 0, 0),
            new Vector4(3, 4, 5, 1)
        );
        foreach (float height in new[] { 0f, 2f, 5f, 10f, 11f })
            Near(
                actual: MastFittingGeometry.MastRadius(
                    vertices: vertices,
                    triangles: triangles,
                    matrix: matrix,
                    center: matrix.MultiplyPoint3x4(point: new Vector3(x: 0, y: height, z: 0)),
                    axis: matrix.MultiplyVector(vector: Vector3.up).normalized
                ),
                expected: height > 10 ? 0 : 2 * (1 - height / 20) * (float)Math.Sqrt(2)
            );
        Console.WriteLine(
            "PASS: visible mast radius follows taper, transformed frames and missing sections."
        );
    }

    private static void Near(float actual, float expected)
    {
        if (!MastFittingGeometry.Finite(value: actual) || Math.Abs(actual - expected) > 0.0001f)
            throw new Exception($"Expected {expected}, got {actual}.");
    }
}
