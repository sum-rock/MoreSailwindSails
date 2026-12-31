using System;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using static MoreSailwindSails.Tests.GeometryChecks.Utils.BakeParity;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansFlyingSail;

internal static class TravelChecks
{
    private static readonly FishermansFlyingSailAnimation animation = FlyingSail()
        .Create()
        .Animation;
    private static FishermansFlyingSailTravel Travel => animation.Travel;

    internal static void Run()
    {
        float limit = Travel.MaximumAngle;
        var poses = animation.Sheet;
        float initial = HeadHeading(poses[0]);
        for (int i = 0; i < poses.Length; i++)
        {
            float angle = HeadHeading(poses[i]) - initial;
            float fraction = (float)i / (poses.Length - 1);
            foreach (int side in new[] { -1, 1 })
                Check(
                    Math.Abs(animation.SheetEase(angle * side) - fraction) < 1e-5f,
                    "Each authored sheet pose must match its measured angle on both tacks."
                );
        }
        Check(
            limit > 0
                && Math.Abs(limit - Math.Abs(HeadHeading(poses[poses.Length - 1]) - initial))
                    < 1e-5f,
            "Full travel must reach the final sheet pose."
        );
        Check(
            Travel.Clamp(-89) == -limit && Travel.Clamp(89) == limit,
            "Old saved travel limits must respect the authored arc on each side."
        );
        foreach (float angle in new[] { -limit, -limit / 2, 0f, limit / 3, limit })
            Check(
                Travel.Clamp(angle) == angle,
                "Existing narrower collision limits must remain unchanged."
            );

        Range(-89, 89, -89, 89, -limit, limit);
        float leftLimit = -limit / 2;
        float rightLimit = limit / 3;
        Range(-89, 89, leftLimit, rightLimit, leftLimit, rightLimit);
        Range(-89, 89, -89, rightLimit, -limit, rightLimit);
        Range(leftLimit, rightLimit, -limit, limit, leftLimit, rightLimit);
        // Stale targets outside the fitted range collapse at the nearest boundary.
        Range(limit, 89, leftLimit, rightLimit, rightLimit, rightLimit);
        Range(-89, -limit, leftLimit, rightLimit, leftLimit, leftLimit);
        Range(1, -1, -limit, limit, 0, 0);

        // Native Update combines the two sheet ranges, then adds signed sway.
        // Exercise independently tightened/eased sheets on both tacks, including
        // one controller still using the previous frame's wider saved limits.
        foreach (float savedMin in new[] { -89f, -limit, leftLimit })
        foreach (float savedMax in new[] { 89f, limit, rightLimit })
        foreach (float left in new[] { 0f, 0.25f, 0.75f, 1f })
        foreach (float right in new[] { 0f, 0.25f, 0.75f, 1f })
        foreach (float sway in new[] { -0.5f, 0f, 0.5f })
        {
            float min = Math.Max(Lerp(-1, savedMin, left), Lerp(-1, -89, right)) - sway;
            float max = Math.Min(Lerp(1, savedMax, left), Lerp(1, 89, right)) + sway;
            Travel.ConstrainHinge(ref min, ref max, savedMin, savedMax);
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

    private static float HeadHeading(UnityEngine.Vector3[] pose)
    {
        var head = pose[24] - pose[0];
        return (float)(Math.Atan2(head.y, head.z) * 180 / Math.PI);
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
        Travel.ConstrainHinge(ref min, ref max, allowedMin, allowedMax);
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
