// Verifies the authored cut retains the frame-100 rest surface, topology and proportional UVs.
using System;
using System.Linq;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using UnityEngine;
using static MoreSailwindSails.Tests.GeometryChecks.Utils.BakeParity;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansFlyingSail;

internal static class BakedMeshChecks
{
    internal static void Run()
    {
        var baked = FlyingSail().Create();
        var animation = baked.Animation;
        var sheet = animation.Sheet;
        var inside = animation.ReefIn;
        var outside = animation.ReefOut;
        var surface = new Vector3[825];
        for (int sample = 0; sample < sheet.Length; sample++)
        {
            float fraction = (float)sample / (sheet.Length - 1);
            animation.Pose(surface, 1, fraction, 1, 1);
            for (int i = 0; i < surface.Length; i++)
                Near((surface[i] - sheet[sample][i]).magnitude, 1e-5f, "deployed sheet pose");
            if (sample == 0)
                continue;
            animation.Pose(surface, 1 - fraction, 0.5f, -1, 2);
            for (int i = 0; i < surface.Length; i++)
            {
                var expected = inside[sample][i] + outside[sample][i];
                expected.y *= -1;
                Near(
                    (surface[i] - expected).magnitude,
                    1e-5f,
                    "blended reef pose on opposite tack"
                );
            }
        }
        if (
            baked.Vertices.Length != 825
            || baked.UV.Length != 825
            || baked.Triangles.Length != 4608
        )
            throw new Exception("Flying Sail baked grid changed.");
        foreach (float invalid in new[] { 0f, -1f, float.NaN, float.PositiveInfinity, 101f })
        {
            try
            {
                FishermansFlyingSailGeometry.Create(data: FlyingSail().Create(), width: invalid);
            }
            catch (ArgumentException)
            {
                continue;
            }
            throw new Exception("Invalid Flying Sail width accepted.");
        }
        float slope = (float)Math.Tan(20 * Math.PI / 180);
        float uvScale = 0.9f / (2 + 2 * slope);
        foreach (float width in new[] { 0.25f, 3.80f, 3.81f, 3.82f, 4.6f, 13.8f, 100f })
        {
            var data = FishermansFlyingSailGeometry.Create(
                data: FlyingSail().Create(),
                width: width
            );
            Near(
                (data.Corners[0] - data.Corners[2]).magnitude - 2 * width,
                width * 1e-5f,
                "nominal installation height"
            );
            if (!data.UV.SequenceEqual(baked.UV) || !data.Triangles.SequenceEqual(baked.Triangles))
                throw new Exception("Flying Sail must retain baked UVs and topology.");
            for (int row = 0; row <= 32; row++)
            for (int col = 0; col <= 24; col++)
            {
                int i = row * 25 + col;
                float u = col / 24f,
                    v = row / 32f;
                float flatHeight = slope * u * (1 - v) + (-2 - slope * u) * v;
                var expected = sheet[0][i] * width;
                Near(
                    value: (data.Vertices[i] - expected).magnitude,
                    tolerance: width * 0.000002f,
                    label: "frame-100 rest surface"
                );
                var expectedUV = new Vector2(
                    (1 - uvScale) / 2 + u * uvScale,
                    0.05f + (flatHeight + 2 + slope) * uvScale
                );
                Near(
                    value: (data.UV[i] - expectedUV).magnitude,
                    tolerance: 0.000002f,
                    label: "proportional flat UVs"
                );
                if (row == 32 || col == 24)
                    continue;
                int t = (row * 24 + col) * 6;
                if (
                    !data
                        .Triangles.Skip(t)
                        .Take(6)
                        .SequenceEqual(new[] { i, i + 25, i + 1, i + 1, i + 25, i + 26 })
                )
                    throw new Exception("Flying Sail triangle diagonal or winding changed.");
            }
            var other = FishermansFlyingSailGeometry.Create(
                data: FlyingSail().Create(),
                width: width
            );
            if (!ReferenceEquals(other.Animation, animation))
                throw new Exception(
                    "Flying Sail instances must share the authored animation samples."
                );
            data.Vertices[0] = Vector3.one;
            data.UV[0] = Vector2.zero;
            data.Triangles[0] = 824;
            if (
                other.Vertices[0] == Vector3.one
                || other.UV[0] == Vector2.zero
                || other.Triangles[0] == 824
            )
                throw new Exception("Flying Sail instances share writable mesh arrays.");
        }
        var clean = FlyingSail().Create();
        if (
            !clean.Vertices.SequenceEqual(baked.Vertices)
            || !clean.UV.SequenceEqual(baked.UV)
            || !clean.Triangles.SequenceEqual(baked.Triangles)
        )
            throw new Exception("Flying Sail fitting mutated the baked source.");
        Console.WriteLine(
            "PASS: Flying Sail bake preserves frame-100 surface, planar UVs, topology and array ownership."
        );
    }

    private static void Near(float value, float tolerance, string label)
    {
        if (!float.IsFinite(value) || Math.Abs(value) > tolerance)
            throw new Exception(label + ": " + value);
    }
}
