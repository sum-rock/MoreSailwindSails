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
        CheckUpperGuideSelection();
        Console.WriteLine(
            "PASS: fixed eighteen-inch mast ties, offset trim pivot, mast radii, rake, scaling, hoisting, boat motion, moving aft head/clew and upper pulley routes."
        );
    }

    private static void CheckUpperGuideSelection()
    {
        // Lateral offsets and rake can put a lower fitting higher in world space
        // when heeled. Selection must still follow the boat's mast height.
        var guides = new[]
        {
            new Vector3(-4, 12, 10),
            new Vector3(1, 18, 11),
            new Vector3(1, 18, 11),
            new Vector3(0, 15, 10.5f),
        };
        foreach (float rake in new[] { -12f, 0f, 8f })
        foreach (float heel in new[] { -75f, 0f, 75f })
        {
            var up = FishermansFlyingSailFrameGeometry.RotateAroundMast(
                Vector3.up,
                Vector3.zero,
                Vector3.forward,
                heel
            );
            var posed = guides
                .Select(g =>
                    FishermansFlyingSailFrameGeometry.RotateAroundMast(
                        FishermansFlyingSailFrameGeometry.RotateAroundMast(
                            g,
                            Vector3.zero,
                            Vector3.right,
                            rake
                        ),
                        Vector3.zero,
                        Vector3.forward,
                        heel
                    )
                )
                .ToArray();
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(ActiveGuides(posed), up) == 1,
                "Rake, heel or duplicate guides changed the selected upper pulley."
            );
            // The higher guide remains in the profile when the topmast is absent.
            // Reuse the same candidates as options change, as the live rig does.
            var candidates = new[]
            {
                new FishermansFlyingSailSheetGuideState(posed[1], false, false),
                new FishermansFlyingSailSheetGuideState(posed[3], true, true),
                new FishermansFlyingSailSheetGuideState(posed[1], false, false),
            };
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(candidates, up) == 1,
                "Absent topmast stole the route from the active lower-mast pulley."
            );
            candidates[0] = new FishermansFlyingSailSheetGuideState(posed[1], true, true);
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(candidates, up) == 0,
                "Enabling the topmast did not select its higher pulley."
            );
            candidates[0] = new FishermansFlyingSailSheetGuideState(posed[1], true, false);
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(candidates, up) == 1,
                "An inactive pulley child must not receive the control line."
            );
            candidates[0] = new FishermansFlyingSailSheetGuideState(posed[1], false, true);
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(candidates, up) == 1,
                "An active referenced guide cannot make an inactive owning mast eligible."
            );
            candidates[1] = new FishermansFlyingSailSheetGuideState(posed[3], false, false);
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(candidates, up) == -1,
                "Loading with every mast inactive must leave no pulley selected."
            );
            candidates[1] = new FishermansFlyingSailSheetGuideState(posed[3], true, true);
            Check(
                FishermansFlyingSailFrameGeometry.HighestGuideIndex(candidates, up) == 1,
                "Reactivating the lower mast must recover its pulley without rebuilding candidates."
            );
        }
        Check(
            FishermansFlyingSailFrameGeometry.HighestGuideIndex(
                Array.Empty<FishermansFlyingSailSheetGuideState>(),
                Vector3.up
            ) == -1,
            "Missing mast guides must allow the original route fallback."
        );
        var invalid = new[]
        {
            new Vector3(0, float.NaN, 0),
            new Vector3(float.PositiveInfinity, 1, 0),
        };
        Check(
            FishermansFlyingSailFrameGeometry.HighestGuideIndex(ActiveGuides(invalid), Vector3.up)
                == -1
                && FishermansFlyingSailFrameGeometry.HighestGuideIndex(
                    ActiveGuides(invalid.Concat(new[] { guides[1] }).ToArray()),
                    Vector3.up
                ) == 2,
            "Invalid guide positions must not mask a valid pulley or prevent fallback."
        );
        Check(
            FishermansFlyingSailFrameGeometry.HighestGuideIndex(
                ActiveGuides(new[] { guides[0], guides[3] }),
                Vector3.up
            ) == 1,
            "Changing mast guides must refresh the selection."
        );
    }

    private static FishermansFlyingSailSheetGuideState[] ActiveGuides(Vector3[] positions) =>
        positions
            .Select(position => new FishermansFlyingSailSheetGuideState(position, true, true))
            .ToArray();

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
