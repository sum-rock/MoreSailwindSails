// Verifies the authored control surface at samples, between samples and across tacks.
using System;
using System.Linq;
using MoreSailwindSails.Sails.FishermansStaysail;
using static MoreSailwindSails.Tests.GeometryChecks.Utils.BakeParity;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansStaysail;

internal static class AnimationChecks
{
    internal static void Run()
    {
        var struck = Configured("FishermansStaysail", "struckAsset", BakeKind.StaysailStruck)
            .Read(r => new FishermansStaysailStruck(r: r));
        if (
            Math.Abs(struck.Vertices.Min(v => v.z)) > 0.00001f
            || Math.Abs(struck.Vertices.Max(v => v.z) - 1f) > 0.00001f
            || struck.Vertices.Average(v => v.y) >= 0
            || struck.UV.Any(uv => uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1)
        )
            throw new Exception("The gathered staysail must span the unit head and hang below it.");

        // The old 4% substitution must not return, including after repeated furl/unfurl cycles.
        foreach (
            float unroll in new[] { 0f, float.Epsilon, 0.001f, 0.039f, 0.04f, 1f, 0f, 0.001f, 0f }
        )
        {
            bool expectedBundle = unroll == 0f;
            if (FishermansStaysailGeometry.IsFurled(unroll: unroll) != expectedBundle)
                throw new Exception("The struck bundle must appear only at fully reefed.");
        }
        if (!FishermansStaysailGeometry.IsFurled(unroll: -0.001f))
            throw new Exception("Negative deployment must remain furled.");
        foreach (string mark in new[] { "A", "B", "C" })
        {
            var reader = Staysail(mark);
            var cut = reader.Create();
            Check(cut.Animation);
            CheckFitting(cut, reader.Create);
        }
    }

    private static void CheckFitting(
        FishermansStaysailMeshData cut,
        Func<FishermansStaysailMeshData> create
    )
    {
        // Substitute a flat surface without modifying the shared authored samples.
        var flat = cut.Vertices;
        var data = new FishermansStaysailAnimationData
        {
            FootFore = cut.Animation.FootFore,
            FootAft = cut.Animation.FootAft,
            CornerIndices = cut.Animation.CornerIndices,
            Sheet = new[] { flat, flat, flat },
            ReefIn = new[] { flat, flat },
            ReefOut = new[] { flat, flat },
            ReefFractions = new[] { 0f, 1f },
        };
        foreach (float slope in new[] { 0f, 20f, 75f })
        {
            var fitted = FishermansStaysailMeshFitting.Fit(
                data: create(),
                width: 13.8f,
                headSlope: slope
            );
            var animation = new FishermansStaysailAnimation(
                data: data,
                width: 13.8f,
                headSlope: slope
            );
            animation.Pose(deployment: 1, ease: 0, side: 1);
            for (int i = 0; i < flat.Length; i++)
                if ((animation.Vertices[i] - fitted.Vertices[i]).magnitude > 0.0001f)
                    throw new Exception(
                        "Authored slope retargeting disagrees with the fitted cut."
                    );
        }
    }

    private static void CheckPoseChanges(FishermansStaysailAnimationData data)
    {
        var animation = new FishermansStaysailAnimation(data: data, width: 12, headSlope: 15);
        foreach (
            var (deployment, ease, side) in new[]
            {
                (1f, 0f, 0f),
                (1f, 0.4f, 0f),
                (1f, 0.4f, 1f),
                (0.9f, 0.4f, 1f),
                (0.9f, 0.4f, 1f),
                (0.9f, 0.7f, 1f),
                (0.9f, 0.7f, -1f),
                (0f, 0.7f, -1f),
                (0.9f, 0.7f, -1f),
                (1f, 0.7f, -1f),
            }
        )
        {
            var fresh = new FishermansStaysailAnimation(data: data, width: 12, headSlope: 15);
            fresh.Pose(deployment: deployment, ease: ease, side: side);
            animation.Pose(deployment: deployment, ease: ease, side: side);
            for (int i = 0; i < animation.Vertices.Length; i++)
                if (!animation.Vertices[i].Equals(fresh.Vertices[i]))
                    throw new Exception("Cached staysail pose differs from a fresh pose.");
        }
    }

    private static void Check(FishermansStaysailAnimationData data)
    {
        CheckPoseChanges(data: data);
        var animation = new FishermansStaysailAnimation(data: data, width: 1, headSlope: 20);
        for (int sample = 0; sample < data.ReefFractions.Length; sample++)
        for (int side = -1; side <= 1; side += 2)
        for (int ease = 0; ease <= 1; ease++)
        {
            animation.Pose(deployment: 1 - data.ReefFractions[sample], ease: ease, side: side);
            var expected = (ease == 0 ? data.ReefIn : data.ReefOut)[sample];
            for (int i = 0; i < expected.Length; i++)
            {
                var point = expected[i];
                point.y *= side;
                if ((point - animation.Vertices[i]).magnitude > 1e-5f)
                    throw new Exception("Authored reef sample changed.");
            }
        }
        for (int sheet = 0; sheet < 3; sheet++)
        {
            animation.Pose(deployment: 1, ease: sheet * 0.5f, side: 1);
            for (int i = 0; i < animation.Vertices.Length; i++)
                if ((animation.Vertices[i] - data.Sheet[sheet][i]).magnitude > 1e-5f)
                    throw new Exception("Authored sheet sample changed.");
        }
        // Between reef keys, the endpoint surfaces blend linearly; above 25%
        // reef there is no deployed midpoint correction.
        const int interval = 3;
        float reefMiddle = (data.ReefFractions[interval] + data.ReefFractions[interval + 1]) * 0.5f;
        animation.Pose(deployment: 1 - reefMiddle, ease: 0.3f, side: 1);
        for (int i = 0; i < animation.Vertices.Length; i++)
        {
            var inside = (data.ReefIn[interval][i] + data.ReefIn[interval + 1][i]) * 0.5f;
            var outside = (data.ReefOut[interval][i] + data.ReefOut[interval + 1][i]) * 0.5f;
            if ((animation.Vertices[i] - (inside * 0.7f + outside * 0.3f)).magnitude > 1e-5f)
                throw new Exception("Combined sheet/reef interpolation changed.");
        }
        if (
            data.CornerIndices.Length != 4
            || data.CornerIndices[3] != 824
            || data.ReefFractions[5] != 200f / 220f
            || data.ReefFractions[6] != 1
        )
            throw new Exception("Authored attachments or reef timing changed.");
        foreach (float width in new[] { 0.25f, 13.8f, 40f })
        foreach (float slope in new[] { 0f, 20f, 75f })
        {
            animation = new FishermansStaysailAnimation(data: data, width: width, headSlope: slope);
            for (int reef = 0; reef <= 20; reef++)
            for (int sheet = 0; sheet <= 10; sheet++)
            {
                animation.Pose(deployment: 1 - reef / 20f, ease: sheet / 10f, side: 0.4f);
                foreach (var point in animation.Vertices)
                    if (!float.IsFinite(point.sqrMagnitude))
                        throw new Exception("Non-finite fitted animation.");
            }
        }
        // Near fully reefed, use the final authored interval without substituting a bundle.
        foreach (float deployment in new[] { 0f, 0.001f, 0.039f, 0.04f, 0.041f, 0f })
        foreach (int side in new[] { -1, 1 })
        {
            animation = new FishermansStaysailAnimation(data: data, width: 1, headSlope: 20);
            animation.Pose(deployment: deployment, ease: 0.3f, side: side);
            int last = data.ReefFractions.Length - 1;
            float blend =
                (1 - deployment - data.ReefFractions[last - 1])
                / (1 - data.ReefFractions[last - 1]);
            for (int i = 0; i < animation.Vertices.Length; i++)
            {
                var inside = data.ReefIn[last - 1][i] * (1 - blend) + data.ReefIn[last][i] * blend;
                var outside =
                    data.ReefOut[last - 1][i] * (1 - blend) + data.ReefOut[last][i] * blend;
                var expected = inside * 0.7f + outside * 0.3f;
                expected.y *= side;
                if ((animation.Vertices[i] - expected).magnitude > 1e-5f)
                    throw new Exception("Fully reefed transition must follow authored samples.");
            }
        }
        if (
            FishermansStaysailAnimation.SheetEase(angle: -30, minimum: -60, maximum: 80) != 0.5f
            || FishermansStaysailAnimation.SheetEase(angle: 60, minimum: -60, maximum: 80) != 0.75f
        )
            throw new Exception("Asymmetric sheet travel mapping changed.");
        Console.WriteLine(
            "PASS: Staysail authored sheet/reef samples, tack mirroring and fitted animation."
        );
    }
}
