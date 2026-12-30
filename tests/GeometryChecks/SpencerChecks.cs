// Checks the swivel-relative fitting and reef stroke against the embedded Mk.A bake.
using System;
using MoreSailwindSails.Sails.Spencer;

namespace MoreSailwindSails.Tests.GeometryChecks;

internal static class SpencerChecks
{
    internal static void Run()
    {
        var data = new SpencerReader(
            BakedMeshResource.Load(asset: "SpencerMkABakedAsset", expected: BakeKind.Spencer)
        ).Create();
        var geometry = new SpencerGeometry(data: data);
        float scale = SpencerGeometry.BaseScale(data: data, height: 8.8f);
        if (
            Math.Abs(data.Standing.BoundsMin.y * scale + 8.8f) > .001f
            || data.PeakCollar.BoundsMax.y <= 0
            || data.SupportHeight < data.Gaff.BoundsMax.y
            || data.Pivot <= data.Radius
            || SpencerGeometry.Area(data.Sail) < 80
            || SpencerGeometry.Travel != 70
        )
            throw new Exception("Invalid Spencer fitting");
        float previous = 1,
            clew = float.MinValue;
        for (int i = 0; i <= 100; i++)
        {
            geometry.Pose(deployment: 1 - i / 100f);
            var sheet = geometry.Vertices[SpencerGeometry.Clew];
            if (
                !float.IsFinite(geometry.AreaFraction)
                || geometry.AreaFraction > previous + .0001f
                || sheet.y <= clew
                || Math.Abs(geometry.Vertices[0].y - data.Sail.Vertices[0].y) > .001f
            )
                throw new Exception(
                    $"Invalid Spencer reef at {i}%: {geometry.AreaFraction} after {previous}"
                );
            previous = geometry.AreaFraction;
            clew = sheet.y;
            foreach (
                int index in new[]
                {
                    SpencerGeometry.Throat,
                    SpencerGeometry.Peak,
                    SpencerGeometry.Tack,
                    SpencerGeometry.Clew,
                    51,
                }
            )
            {
                var visual = geometry.VisualVertex(
                    index: index,
                    deployment: 1 - i / 100f,
                    side: -1,
                    flutter: .25f
                );
                if ((visual - geometry.Vertices[index]).magnitude > .0001f)
                    throw new Exception("Spencer flutter moved a tied vertex");
            }
            if (i % 50 == 0)
            {
                int pose = i / 50;
                if (
                    (
                        geometry.Vertices[SpencerGeometry.Clew]
                        - data.Poses[pose].Vertices[SpencerGeometry.Clew]
                    ).magnitude > .001f
                    || (pose < 2 && (geometry.WindCenter - data.Wind[pose]).magnitude > .001f)
                )
                    throw new Exception("Spencer pose mismatch");
                for (int h = 0; h < 8; h++)
                    if (
                        (geometry.Hanks[h] - geometry.Vertices[(2 * h + 1) * 17]).y
                        is > .001f
                            or < -.001f
                    )
                        throw new Exception($"Spencer hank {h} detached at {i}%");
                if (
                    i == 0 && previous != 1
                    || i == 50 && (previous <= 0 || previous >= 1)
                    || i == 100 && previous != 0
                )
                    throw new Exception("Spencer reef force endpoints");
            }
        }
        Console.WriteLine(
            "PASS: Spencer fitted height, supported gaff, reef poses, sliding hanks, wind center and projected area."
        );
    }
}
