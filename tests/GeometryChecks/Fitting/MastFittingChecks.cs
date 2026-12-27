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
        float maximum = MastFittingGeometry.MaximumHeight(
            mastHeight: 12,
            supportHeight: 14,
            rise: 4
        );
        Near(actual: maximum, expected: 10);
        Near(
            actual: MastFittingGeometry.MaximumHeight(mastHeight: 12, supportHeight: 18, rise: 4),
            expected: 12
        );

        float Move(float current, float delta, float luff = 8) =>
            MastFittingGeometry.TopsailDistance(
                currentHeight: current,
                distance: delta,
                luff: luff,
                maximumHeight: maximum
            );
        Near(actual: Move(current: 10, delta: 0.099f), expected: 0.099f);
        Near(actual: Move(current: 10, delta: 0.1f), expected: 0.1f);
        Near(actual: Move(current: 10, delta: 0.101f), expected: 0);
        Near(actual: Move(current: 9.75f, delta: 0.5f), expected: 0.25f);
        Near(actual: Move(current: 11, delta: 0), expected: -1);
        Near(actual: Move(current: 8, delta: -0.5f), expected: -0.5f);
        Near(actual: Move(current: 11, delta: 0, luff: 10.5f), expected: -0.5f);
        bool Fits(float luff, float height) =>
            MastFittingGeometry.FitsTopsail(
                luff: luff,
                installHeight: height,
                maximumHeight: maximum
            );
        if (
            !Fits(luff: 10, height: 10.1f)
            || Fits(luff: 10, height: 10.101f)
            || Fits(luff: 10.01f, height: 9.99f)
        )
            throw new Exception(
                "Movement tolerance must not increase the available topsail support."
            );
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
