using System;
using MoreSailwindSails.Sails.FishermansFlyingSail;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansFlyingSail;

internal static class TravelChecks
{
    internal static void Run()
    {
        float limit = FishermansFlyingSailTravel.MaximumAngle;
        var poses = FishermansFlyingSailBakedMesh.CreateSheet();
        float initial = FootHeading(poses[0]);
        for (int i = 0; i < poses.Length; i++)
        {
            float angle = FootHeading(poses[i]) - initial;
            float fraction = (float)i / (poses.Length - 1);
            foreach (int side in new[] { -1, 1 })
                Check(
                    Math.Abs(FishermansFlyingSailAnimation.SheetEase(angle * side) - fraction)
                        < 1e-5f,
                    "Each authored sheet pose must match its measured angle on both tacks."
                );
        }
        Check(
            limit > 40
                && Math.Abs(limit - (FootHeading(poses[poses.Length - 1]) - initial)) < 1e-5f,
            "Full travel must reach the final sheet pose."
        );
        Check(
            FishermansFlyingSailTravel.Clamp(-89) == -limit
                && FishermansFlyingSailTravel.Clamp(89) == limit,
            "Old saved travel limits must respect the authored arc on each side."
        );
        foreach (float angle in new[] { -40f, -25f, 0f, 15f, 40f })
            Check(
                FishermansFlyingSailTravel.Clamp(angle) == angle,
                "Existing narrower collision limits must remain unchanged."
            );

        Range(-89, 89, -89, 89, -limit, limit);
        Range(-40.5f, 40.5f, -40, 40, -40, 40);
        Range(-89, 89, -20, 30, -20, 30);
        Range(-89, 89, -89, 25, -limit, 25);
        Range(-10.5f, 15.5f, -40, 40, -10.5f, 15.5f);
        // Stale sheet targets entirely beyond a new limit must collapse at
        // the boundary, not push the sail out or invert the joint limits.
        Range(60, 80, -40, 40, 40, 40);
        Range(-80, -60, -40, 40, -40, -40);
        Range(10.5f, 9.5f, -40, 40, 10, 10);

        // Native Update combines the two sheet ranges, then adds signed sway.
        // Exercise independently tightened/eased sheets on both tacks, including
        // one controller still using the previous frame's wider saved limits.
        foreach (float savedMin in new[] { -89f, -40f, -20f })
        foreach (float savedMax in new[] { 89f, 40f, 30f })
        foreach (float left in new[] { 0f, 0.25f, 0.75f, 1f })
        foreach (float right in new[] { 0f, 0.25f, 0.75f, 1f })
        foreach (float sway in new[] { -0.5f, 0f, 0.5f })
        {
            float min = Math.Max(Lerp(-1, savedMin, left), Lerp(-1, -89, right)) - sway;
            float max = Math.Min(Lerp(1, savedMax, left), Lerp(1, 89, right)) + sway;
            FishermansFlyingSailTravel.ConstrainHinge(ref min, ref max, savedMin, savedMax);
            Check(
                min >= -limit && max <= limit && min <= max,
                "Sheet/sway combinations must produce an ordered range within the authored arc."
            );
            Check(
                min >= savedMin && max <= savedMax,
                "Sway must not widen a tighter obstruction limit."
            );
        }
        Console.WriteLine(
            "PASS: authored sheet travel, old saved limits, asymmetric obstructions, independent sheets and bounded native sway."
        );
    }

    private static float FootHeading(UnityEngine.Vector3[] pose)
    {
        var foot = pose[824] - pose[800];
        return (float)(Math.Atan2(foot.y, foot.z) * 180 / Math.PI);
    }

    private static float Lerp(float from, float to, float t) => from + (to - from) * t;

    private static void Range(
        float min,
        float max,
        float allowedMin,
        float allowedMax,
        float expectedMin,
        float expectedMax
    )
    {
        FishermansFlyingSailTravel.ConstrainHinge(ref min, ref max, allowedMin, allowedMax);
        Check(
            min == expectedMin && max == expectedMax,
            $"Unexpected constrained hinge range: [{min}, {max}]."
        );
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
