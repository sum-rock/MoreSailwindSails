using System;
using System.Linq;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansFlyingSail;

internal static class FlyingSailChecks
{
    internal static void Run()
    {
        foreach (float width in new[] { 0.25f, 6f, 13.8f, 40f })
        foreach (float scale in new[] { 0.55f, 1f, 1.5f })
        foreach (float rake in new[] { 0f, 8f, -12f })
        foreach (float radius in new[] { 0.1f, 0.4f, 0.8f })
        {
            var data = FishermansFlyingSailGeometry.Create(width);
            var mastPoint = new Vector3(0, 0, -width * 2);
            var axis = FishermansFlyingSailFrameGeometry.RotateAroundMast(
                Vector3.right,
                Vector3.zero,
                Vector3.up,
                rake
            );
            var aft = FishermansFlyingSailFrameGeometry.RotateAroundMast(
                Vector3.forward,
                Vector3.zero,
                Vector3.up,
                rake
            );
            var pivot = FishermansFlyingSailFrameGeometry.LuffPivot(
                mastPoint,
                axis,
                mastPoint + aft * 100 + axis * 3,
                radius
            );
            Near(
                pivot,
                mastPoint + aft * (radius + 0.4572f),
                "Luff offset must start at the mast surface."
            );
            var rest = data
                .Corners.Select(c =>
                    FishermansFlyingSailFrameGeometry.RotateAroundMast(
                        c * scale,
                        Vector3.zero,
                        Vector3.up,
                        rake
                    )
                )
                .ToArray();
            var offset = FishermansFlyingSailFrameGeometry.ModelOffset(pivot, rest[0]);
            rest = rest.Select(c => offset + c).ToArray();
            Near(rest[0], pivot, "Scaled sail head must meet the offset luff pivot.");
            foreach (float angle in new[] { -70f, -25f, 0f, 25f, 70f })
            {
                var posed = rest.Select(c =>
                        FishermansFlyingSailFrameGeometry.RotateAroundMast(c, pivot, axis, angle)
                    )
                    .ToArray();
                Near(posed[0], rest[0], "Forward head moved away from the mast.");
                Near(posed[2], rest[2], "Forward tack moved away from the mast.");
                Near(
                    posed[1] - rest[1],
                    posed[3] - rest[3],
                    "Aft head must swing out with the clew."
                );
                for (int i = 0; i < 4; i++)
                for (int j = i + 1; j < 4; j++)
                    Check(
                        Math.Abs((posed[i] - posed[j]).magnitude - (rest[i] - rest[j]).magnitude)
                            < 0.001f,
                        "Sheeting stretched the four-corner outline."
                    );
                if (angle != 0)
                    Check(
                        posed[1].y * angle < 0 && posed[3].y * angle < 0,
                        "Head and clew moved to different sides."
                    );
                foreach (int corner in new[] { 0, 2 })
                    Near(
                        FishermansFlyingSailFrameGeometry.TieAnchor(
                            posed[corner] + Vector3.Cross(axis, aft) * scale,
                            pivot - aft * 0.4572f,
                            axis
                        ),
                        posed[corner] - aft * 0.4572f,
                        "Tie length at the rigged luff"
                    );
            }
        }
        Check(
            !FishermansFlyingSailFrameGeometry.PositionChanged(
                Vector3.zero,
                new Vector3(0.0002f, 0, 0)
            ),
            "Roundoff from boat movement must not reset the cloth."
        );
        Check(
            FishermansFlyingSailFrameGeometry.PositionChanged(
                Vector3.zero,
                new Vector3(0.01f, 0, 0)
            ),
            "Actual rig changes must update the hinge."
        );
        CheckSheetSlack();
        Console.WriteLine(
            "PASS: fixed eighteen-inch mast ties, offset trim pivot, mast radii, rake, scaling, hoisting, boat motion, moving aft head/clew and upper pulley routes."
        );
    }

    private static void CheckSheetSlack()
    {
        Check(
            FishermansFlyingSailFrameGeometry.SheetSlack(1, 1) == 0
                && Math.Abs(FishermansFlyingSailFrameGeometry.SheetSlack(1, 0.44f) - 0.56f) < 1e-6f
                && FishermansFlyingSailFrameGeometry.SheetSlack(1, 2) == 0
                && FishermansFlyingSailFrameGeometry.SheetSlack(0, 0) == 0
                && FishermansFlyingSailFrameGeometry.SheetSlack(float.NaN, 1) == 0,
            "Native sheet slack must map independently to bounded visual sag."
        );
    }

    private static void Near(Vector3 a, Vector3 b, string message) =>
        Check((a - b).magnitude < 0.001f, message);

    private static void Check(bool value, string message)
    {
        if (!value)
            throw new Exception(message);
    }
}
