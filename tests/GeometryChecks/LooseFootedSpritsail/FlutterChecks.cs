// Checks wind-driven visual movement while preserving the physical sail and attachments.
using System;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.LooseFootedSpritsail;

internal static class FlutterChecks
{
    internal static void Run()
    {
        CheckTopsail(data: LooseFootedSpritsailMkCBakedAsset.Create(), hasSpar: false);
        CheckTopsail(data: LooseFootedSpritsailMkDBakedAsset.Create(), hasSpar: true);
        Console.WriteLine("PASS: Mk.C and Mk.D topsails flutter with fixed mast and spar edges.");
        foreach (bool sailing in new[] { false, true })
        foreach (bool preview in new[] { false, true })
        {
            Check(
                SailFlutter.CanAnimate(
                    sailing: sailing,
                    preview: preview,
                    loading: false,
                    updatingOrder: false,
                    sunk: false
                ) == (sailing || preview),
                "Shipyard animation must not require sailing admission."
            );
            for (int guard = 0; guard < 3; guard++)
                Check(
                    !SailFlutter.CanAnimate(
                        sailing: sailing,
                        preview: preview,
                        loading: guard == 0,
                        updatingOrder: guard == 1,
                        sunk: guard == 2
                    ),
                    "Loading, order updates and sinking must suppress flutter in both modes."
                );
        }
        foreach (float speed in new[] { -16f, -8f, -4f, -0.5f, 0f, 0.5f, 4f, 8f, 16f })
        {
            float load = SailBillow.WindLoad(wind: Vector3.right * speed, normal: Vector3.right);
            Near(actual: load, expected: Math.Abs(speed) < 0.6f ? 0 : Math.Clamp(speed / 8, -1, 1));
            Near(
                actual: SailBillow.WindLoad(wind: Vector3.forward * speed, normal: Vector3.right),
                expected: 0
            );
            Near(
                actual: SailFlutter.SmoothStrength(current: 0.25f, target: load, deltaTime: 0),
                expected: 0.25f
            );
        }
        Near(actual: Strength(capture: 0, speed: 8), expected: 1);
        Near(actual: Strength(capture: 0.15f, speed: 8), expected: 1);
        Near(actual: Strength(capture: 0.25f, speed: 8), expected: 0.5f);
        Near(actual: Strength(capture: 0.35f, speed: 8), expected: 0);
        Near(actual: Strength(capture: 1, speed: 8), expected: 0);
        Near(actual: Strength(capture: 0, speed: 0), expected: 0);
        Near(actual: Strength(capture: 0, speed: 1), expected: 0.5f);
        Near(actual: Strength(capture: 0, speed: 8, shadow: 0), expected: 0);
        Near(actual: Strength(capture: 0, speed: 2, shadow: 0.5f), expected: 0.5f);
        Near(actual: Strength(capture: float.NaN, speed: 8), expected: 0);
        Near(actual: Strength(capture: 0, speed: float.PositiveInfinity), expected: 0);
        Near(actual: Strength(capture: 0, speed: 8, shadow: float.NaN), expected: 0);
        Near(actual: Strength(capture: -1, speed: -2), expected: 0);
        Near(actual: Strength(capture: -1, speed: 8, shadow: 2), expected: 1);

        float smooth = SailFlutter.SmoothStrength(current: 0, target: 1, deltaTime: 1f / 60);
        Check(smooth > 0 && smooth < 0.1f, "Luffing onset must ease in.");
        Near(
            actual: SailFlutter.SmoothStrength(current: smooth, target: 0, deltaTime: 0),
            expected: smooth
        );
        for (int i = 0; i < 300; i++)
            smooth = SailFlutter.SmoothStrength(current: smooth, target: 0, deltaTime: 1f / 60);
        Check(smooth == 0, "Settled flutter must reach exact zero to stop mesh uploads.");
        Near(actual: Ramp(fps: 30), expected: Ramp(fps: 120));

        var data = LooseFootedSpritsailMkABakedAsset.Create();
        float scale = LooseFootedSpritsailFittingGeometry.BaseScale(
            data: data,
            fullGaffHeight: 8.8f
        );
        foreach (float height in new[] { 0.2f, 1f, 3f })
        foreach (float width in new[] { 0.2f, 1f, 3f })
        {
            var rest = LooseFootedSpritsailFittingGeometry.Pose(
                data: data,
                baseScale: scale,
                height: height,
                width: width,
                mastRadius: 0.3f
            );
            var cloth = new LooseFootedSpritsailClothGeometry(data: data, rest: rest);
            float limit = Math.Min((cloth.Clew - cloth.Tack).magnitude * 0.04f, 0.35f);
            foreach (float deployment in new[] { 0f, 0.25f, 0.75f, 1f })
            {
                cloth.Pose(deployment: deployment);
                var saved = (Vector3[])cloth.Vertices.Clone();
                var wave = SailFlutter.Waves(time: 0.37, phase: 1, strength: deployment);
                var later = SailFlutter.Waves(time: 0.71, phase: 1, strength: deployment);
                var other = SailFlutter.Waves(time: 0.37, phase: 2, strength: deployment);
                bool moves = false,
                    differs = false;
                for (int i = 0; i < saved.Length; i++)
                {
                    var visual = cloth.VisualVertex(index: i, flutter: wave);
                    Check(float.IsFinite(visual.x), "Flutter produced an invalid vertex.");
                    Near(actual: visual.y, expected: saved[i].y);
                    Near(actual: visual.z, expected: saved[i].z);
                    Check(
                        Math.Abs(visual.x - saved[i].x) <= limit * deployment + 0.00001f,
                        "Flutter exceeded its size/deployment limit."
                    );
                    Near(
                        actual: cloth.VisualVertex(index: i, flutter: Vector4.zero).x,
                        expected: saved[i].x
                    );
                    moves |=
                        Math.Abs(visual.x - cloth.VisualVertex(index: i, flutter: later).x)
                        > 0.0001f;
                    differs |=
                        Math.Abs(visual.x - cloth.VisualVertex(index: i, flutter: other).x)
                        > 0.0001f;
                    Check(
                        cloth.Vertices[i] == saved[i],
                        "Visual flutter mutated physical geometry."
                    );
                    var source = data.Sail.Vertices[i];
                    if (
                        source.z == data.Sail.Vertices[data.Tack].z
                        || source.z == data.Sail.Vertices[data.Clew].z
                    )
                        Near(actual: visual.x, expected: saved[i].x);
                    // Returning to the same explicit time and phase must reproduce the vertex.
                    Near(actual: cloth.VisualVertex(index: i, flutter: wave).x, expected: visual.x);
                }
                Check(moves == (deployment > 0), "Only deployed cloth should move over time.");
                Check(
                    differs == (deployment > 0),
                    "Instance phases should separate flutter motion."
                );
                foreach (int corner in new[] { data.Throat, data.Tack, data.Peak, data.Clew })
                    Check(
                        cloth.VisualVertex(index: corner, flutter: wave) == saved[corner],
                        "Flutter detached a corner from its support."
                    );
            }
        }
        CheckMirroredFolds();
        Console.WriteLine(
            "PASS: spritsail flutter gating, smoothing, pause, phase, size bounds and visual-only attachments across sizes, deployments and tacks."
        );
    }

    private static void CheckTopsail(LooseFootedSpritsailAssetData data, bool hasSpar)
    {
        var rest = LooseFootedSpritsailFittingGeometry.Pose(
            data: data,
            baseScale: 0.5f,
            height: 1.2f,
            width: 0.8f,
            mastRadius: 0.3f
        );
        var cloth = new LooseFootedSpritsailClothGeometry(data: data, rest: rest);
        var waves = SailFlutter.Waves(time: 0.25, phase: 0, strength: 1);
        foreach (float deployment in new[] { 1f, 0.9f })
        {
            cloth.Pose(deployment: deployment);
            var saved = (Vector3[])cloth.Vertices.Clone();
            float main = 0;
            float upper = 0;
            for (int i = 0; i < saved.Length; i++)
            {
                var visual = cloth.VisualVertex(index: i, flutter: waves);
                float motion = Math.Abs(visual.x - saved[i].x);
                Check(
                    float.IsFinite(motion) && (cloth.Vertices[i] - saved[i]).sqrMagnitude == 0,
                    "Flutter corrupted the physical pose."
                );
                int local = i - data.TopsailVertexStart;
                if (local < 0)
                    main = Math.Max(main, motion);
                else
                {
                    // Mk.D vertices 17–29 follow the mast and 30–35 follow the short spar.
                    bool pinned = hasSpar
                        ? local < 4 || (local >= 17 && local <= 35)
                        : local < 3 || data.Sail.Vertices[i].z == 0;
                    if (pinned)
                        Check(motion < 1e-5f, $"Flutter detached topsail vertex {local}.");
                    if (data.Sail.Vertices[i].y > data.Sail.Vertices[data.Peak].y)
                        upper = Math.Max(upper, motion);
                }
            }
            Check(main > 0.01f && upper > 0.01f, "Both spritsail panels must flutter.");
        }
    }

    private static void CheckMirroredFolds()
    {
        var data = LooseFootedSpritsailMkABakedAsset.Create();
        var rest = LooseFootedSpritsailFittingGeometry.Pose(
            data: data,
            baseScale: 1,
            height: 1.3f,
            width: 0.7f,
            mastRadius: 0.3f
        );
        var cloth = new LooseFootedSpritsailClothGeometry(data: data, rest: rest);
        bool mirrored = false;
        foreach (float deployment in new[] { 0.002f, 0.125f, 0.25f, 0.5f, 0.75f, 1f })
        {
            cloth.Pose(deployment: deployment);
            var saved = (Vector3[])cloth.Vertices.Clone();
            for (int i = 0; i < saved.Length; i++)
            {
                var starboard = cloth.VisualVertex(index: i, flutter: Vector4.zero, foldSide: 1);
                var port = cloth.VisualVertex(index: i, flutter: Vector4.zero, foldSide: -1);
                var source = rest.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[i]);
                var tack = rest.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Tack]);
                var clew = rest.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Clew]);
                var throat = rest.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Throat]);
                var peak = rest.Sail.MultiplyPoint3x4(point: data.Sail.Vertices[data.Peak]);
                float u = Math.Clamp((source.z - tack.z) / (clew.z - tack.z), 0, 1);
                float bottom = tack.y + (clew.y - tack.y) * u;
                float top = throat.y + (peak.y - throat.y) * u;
                float v = Math.Clamp((source.y - bottom) / (top - bottom), 0, 1);
                float surface = Vector3
                    .Lerp(
                        a: Vector3.Lerp(a: saved[data.Tack], b: saved[data.Throat], t: v),
                        b: Vector3.Lerp(a: saved[data.Clew], b: saved[data.Peak], t: v),
                        t: u
                    )
                    .x;
                Check(starboard == saved[i], "Starboard must retain the authored pose.");
                Near(actual: port.x + starboard.x, expected: surface * 2);
                Near(actual: port.y, expected: starboard.y);
                Near(actual: port.z, expected: starboard.z);
                Check(cloth.Vertices[i] == saved[i], "Mirroring changed physical geometry.");
                mirrored |= Math.Abs(port.x - starboard.x) > 0.001f;
            }
            foreach (
                int corner in new[]
                {
                    data.Tack,
                    data.Throat,
                    data.Peak,
                    data.Clew,
                    data.SheetVertex,
                }
            )
                Check(
                    cloth.VisualVertex(index: corner, flutter: Vector4.zero, foldSide: -1)
                        == saved[corner],
                    "Port mirroring moved an attachment."
                );
        }
        Check(mirrored, "Port tack never mirrored the authored folds.");
        float side = 1;
        float portPressure = SailBillow.WindLoad(wind: Vector3.right * 8, normal: -Vector3.right);
        for (int frame = 0; frame < 400; frame++)
        {
            float next = SailBillow.FoldSide(
                current: side,
                pressure: portPressure,
                deltaTime: 1f / 60
            );
            Check(next <= side && side - next < 0.1f, "Tack transition snapped or reversed.");
            side = next;
        }
        Check(side == -1, "Port airflow must select the mirrored pose.");
        Near(actual: SailBillow.FoldSide(current: side, pressure: 0, deltaTime: 1), expected: side);
        Near(actual: SailBillow.FoldSide(current: side, pressure: 1, deltaTime: 0), expected: side);
        for (int frame = 0; frame < 400; frame++)
            side = SailBillow.FoldSide(current: side, pressure: 1, deltaTime: 1f / 60);
        Check(side == 1, "Starboard tack must recover the authored pose.");
        Console.WriteLine(
            "PASS: port fold mirroring, fixed attachments, physical isolation, smooth tack reversal and calm/pause retention."
        );
    }

    private static float Strength(float capture, float speed, float shadow = 1) =>
        SailFlutter.Strength(capturedWind: capture, windSpeed: speed, shadow: shadow);

    private static float Ramp(int fps)
    {
        float value = 0;
        for (int i = 0; i < fps; i++)
            value = SailFlutter.SmoothStrength(current: value, target: 1, deltaTime: 1f / fps);
        return value;
    }

    private static void Near(float actual, float expected) =>
        Check(Math.Abs(actual - expected) < 0.00001f, $"Expected {expected}, got {actual}.");

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
