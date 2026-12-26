// Exercises fitted gaff reefing against the baked gaff poses.
using System;
using MoreSailwindSails.Sails.Gaff;
using MoreSailwindSails.Sails.Gaff.Bakes;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.Gaff;

internal static class GaffChecks
{
    internal static void Run()
    {
        CheckPreviewPlacement();
        Console.WriteLine("Checking Mk.A and Mk.AR gaffs");
        CheckPair(
            create: GaffMkABakedAsset.Create,
            ringtail: GaffMkARBakedAsset.Create(),
            suspended: true,
            gaffLength: 11f,
            length: 10.815f,
            exposedEnd: 1.29f,
            tieZ: -10.4358165f,
            normalZ: -0.34890239f
        );
        Console.WriteLine("Checking Mk.B and Mk.BR gaffs");
        CheckPair(
            create: GaffMkBBakedAsset.Create,
            ringtail: GaffMkBRBakedAsset.Create(),
            suspended: true,
            gaffLength: 12f,
            length: 8.305f,
            exposedEnd: 0.3f,
            tieZ: -8.105493f,
            normalZ: -0.43625031f
        );
        Console.WriteLine("Checking Mk.C and Mk.CR gaffs");
        CheckPair(
            create: GaffMkCBakedAsset.Create,
            ringtail: GaffMkCRBakedAsset.Create(),
            suspended: false,
            gaffLength: 7.2f,
            length: 7.015f,
            exposedEnd: 2.19f,
            tieZ: -6.9078365f,
            normalZ: -0.49779987f
        );
        Console.WriteLine("Checking Mk.D and Mk.DR gaffs");
        CheckPair(
            create: GaffMkDBakedAsset.Create,
            ringtail: GaffMkDRBakedAsset.Create(),
            suspended: false,
            gaffLength: 7.5f,
            length: 7.315f,
            exposedEnd: 7.29f,
            tieZ: -7.1863615f,
            normalZ: -0.48220856f
        );
    }

    private static void CheckPair(
        Func<GaffAssetData> create,
        GaffAssetData ringtail,
        bool suspended,
        float gaffLength,
        float length,
        float exposedEnd,
        float tieZ,
        float normalZ
    )
    {
        // A literal constructor per mesh vertex makes the startup factory expensive to JIT.
        int ilBytes = create.Method.GetMethodBody().GetILAsByteArray().Length;
        if (ilBytes > 16384)
            throw new Exception($"Gaff startup factory grew to {ilBytes:N0} bytes of IL.");
        Console.WriteLine($"PASS: gaff startup factory is {ilBytes:N0} bytes of IL.");
        var standard = create();
        foreach (var cut in new[] { standard, ringtail })
        {
            CheckInitialSize(data: cut);
            CheckStruckHardware(data: cut, length: gaffLength);
            CheckRoll(
                data: cut,
                length: length,
                exposedEnd: exposedEnd,
                tieZ: tieZ,
                normalZ: normalZ
            );
        }
        CheckTopsail(data: standard);
        CheckRingtail(data: ringtail, suspended: suspended);
    }

    private static void CheckStruckHardware(GaffAssetData data, float length)
    {
        var shaft = GaffStruckBakedAsset.Shaft;
        var heel = GaffStruckBakedAsset.Heel;
        var tip = GaffStruckBakedAsset.Tip;
        var offset = data.StruckTipOffset;
        var route = new Vector3(x: 0, y: -0.018199f, z: -length - 0.103073f);
        if (
            Math.Abs(shaft.BoundsMin.z * data.StruckShaftScale + length) > 1e-5f
            || Math.Abs(shaft.BoundsMax.z * data.StruckShaftScale) > 1e-5f
            || Math.Abs(heel.BoundsMax.z - 0.137354f) > 5e-6f
            || Math.Abs(tip.BoundsMin.z + offset.z + length + 0.1291295f) > 5e-6f
            || Math.Abs(tip.BoundsMax.z + offset.z + length - 0.201351f) > 5e-6f
            || (data.StruckHalyardRoute - route).magnitude > 5e-6f
        )
            throw new Exception(
                "Struck gaff shaft, caps or halyard route moved away from their seats."
            );
    }

    // Original spar clearances and the reduced Blender roll in assembly space.
    private static void CheckRoll(
        GaffAssetData data,
        float length,
        float exposedEnd,
        float tieZ,
        float normalZ
    )
    {
        var roll = GaffStruckBakedAsset.Roll;
        float Z(float z) => data.StruckOffset + z * data.StruckScale;
        var boom = data.Boom;
        var bottom = boom.RestTransform.MultiplyPoint3x4(boom.BoundsMin);
        int tie = roll.SubmeshTriangles[Array.IndexOf(roll.Materials, GaffMaterial.Black)][0];
        var normal = roll.Normals[tie];
        normal.z /= data.StruckScale;
        if (
            Math.Abs(Z(roll.BoundsMax.z) + 0.395f) > 5e-6f
            || Math.Abs(data.StruckLength - length) > 5e-6f
            || Math.Abs(Z(roll.BoundsMin.z) - bottom.z - exposedEnd) > 5e-6f
            || Math.Abs(roll.BoundsMin.y - bottom.y - 0.00856486f) > 5e-6f
            || Math.Abs(Z(roll.Vertices[tie].z) - tieZ) > 5e-6f
            || Math.Abs(normal.normalized.z - normalZ) > 1e-6f
        )
            throw new Exception(
                "Struck gaff roll, tie or exposed boom differs from its authored cut."
            );
    }

    private static void CheckPreviewPlacement()
    {
        var data = GaffMkDRBakedAsset.Create();
        foreach (float topRadius in new[] { 0.2f, 0.1f })
        {
            var vertices = new[]
            {
                new Vector3(0.2f, 0, -40),
                new Vector3(0, 0.2f, -40),
                new Vector3(topRadius, 0, 0),
            };
            foreach (float requested in new[] { 0f, 20f, 40f })
            {
                float height = MastFittingGeometry.PreviewHeight(
                    requestedHeight: requested,
                    minimumHeight: 15,
                    maximumHeight: MastFittingGeometry.MaximumHeight(
                        mastHeight: 40,
                        supportHeight: 45,
                        rise: 10
                    )
                );
                if (height != Math.Max(15, Math.Min(35, requested)))
                    throw new Exception("Gaff travel must respect the boom and topsail limits.");
                float Sample(float offset) =>
                    MastFittingGeometry.MastRadius(
                        vertices: vertices,
                        triangles: new[] { 0, 1, 2 },
                        matrix: Matrix4x4.identity,
                        center: Vector3.forward * (height - 40 + offset),
                        axis: Vector3.forward
                    );
                foreach (float resize in new[] { 1f, 1.5f })
                {
                    float vertical = GaffFittingGeometry.BaseScale(data: data) * resize;
                    var seats = GaffFittingGeometry.JawRadii(
                        data: data,
                        verticalScale: vertical,
                        sample: Sample
                    );
                    float minimum = GaffFittingGeometry.MinimumHeight(
                        data: data,
                        verticalScale: vertical
                    );
                    float expected = 0.2f + (topRadius - 0.2f) * (height - minimum) / 40;
                    var spar = data.ReefPoses[0].GaffSparTransform;
                    float throat = GaffFittingGeometry.Corner(data: data, index: data.Throat).y;
                    float pivot = GaffFittingGeometry
                        .GaffJawPosition(
                            heelHeight: (spar.m13 - throat) * vertical,
                            rotation: GaffTransform.Rotation(matrix: spar),
                            reach: data.GaffJawReach * seats.gaff / data.ReferenceMastRadius
                        )
                        .y;
                    if (
                        Math.Abs(seats.boom - expected) > 1e-5f
                        || Math.Abs(seats.gaff - Sample(pivot)) > 1e-5f
                        || (topRadius < 0.2f && seats.gaff >= seats.boom)
                    )
                        throw new Exception(
                            "Each jaw must fit its own deployed seat after movement or resizing."
                        );
                }
            }
        }
    }

    private static void CheckTopsail(GaffAssetData data)
    {
        foreach (
            var part in new[]
            {
                data.Boom,
                data.GaffSpar,
                GaffStruckBakedAsset.Shaft,
                data.BoomJaws,
                data.GaffJaws,
                GaffStruckBakedAsset.Jaws,
            }
        )
            CheckWoodAtlas(part: part);
        Console.WriteLine("PASS: gaff wood stays inside the unpainted area of medi_small_paint.");
        foreach (float scale in new[] { 0.2f, 1f, 3f })
        {
            CheckRigging(data: data, radius: 0.1641f, height: scale, width: scale);
            CheckJaws(data: data, radius: 0.1641f, width: scale, height: scale);
        }
        CheckRigging(data: data, radius: 0.12f, height: 0.7f, width: 1.3f);
        CheckRigging(data: data, radius: 0.21f, height: 1.4f, width: 0.8f);
        Console.WriteLine(
            "PASS: cloth and spars share the mainsail scale before shipyard resizing."
        );
        CheckJaws(data: data, radius: 0.1641f, width: 0.85f);
        CheckJaws(data: data, radius: 0.21f, width: 0.85f);
        CheckJaws(data: data, radius: 0.12f, width: 2f);
        CheckJaws(data: data, radius: 0.25f, width: 0.5f);
        Console.WriteLine(
            "PASS: boom jaws fit their seat and gaff jaws retain their struck diameter through reefing."
        );
        var fit = GaffFittingGeometry.Pose(data: data, height: 1.2f, width: 0.8f, mastRadius: 0.3f);
        var cloth = new GaffClothGeometry(data: data, rest: fit);
        CheckFlutter(data: data, cloth: cloth);
        cloth.Pose(deployment: 0.801f);
        if (!cloth.TopsailVisible)
            throw new Exception("Gaff topsail struck early.");
        cloth.Pose(deployment: 0.8f);
        if (
            cloth.TopsailVisible
            || cloth.AreaFraction >= 1
            || data.WindCenterMain.Value.Position.y >= data.WindCenter.Position.y
        )
            throw new Exception("Gaff topsail or windcenter transition lost.");
        float peak = cloth.Peak.y;
        float spar = cloth.GaffSparPose(deployment: 0.8f).m13;
        var struckTopsailPose = (UnityEngine.Vector3[])cloth.Vertices.Clone();
        foreach (float deployment in new[] { 0.775f, 0.75f })
        {
            cloth.Pose(deployment: deployment);
            if (cloth.TopsailVisible || cloth.GaffSparPose(deployment: deployment).m13 != spar)
                throw new Exception("Gaff should hold its pose from 20% to 25% reefed.");
            for (int i = 0; i < cloth.Vertices.Length; i++)
                if ((cloth.Vertices[i] - struckTopsailPose[i]).sqrMagnitude > 1e-10f)
                    throw new Exception("Cloth moved during the topsail reefing pause.");
        }
        cloth.Pose(deployment: 0.74f);
        if (cloth.Peak.y >= peak || cloth.GaffSparPose(deployment: 0.74f).m13 >= spar)
            throw new Exception("Mainsail reefing should resume immediately after the pause.");
        cloth.Pose(deployment: 0);
        if (cloth.Peak.y >= peak || cloth.GaffSparPose(deployment: 0).m13 >= spar)
            throw new Exception(
                "Expected the mainsail and gaff to lower into the struck assembly."
            );
        float rise = GaffFittingGeometry.TopsailRise(data: data, scale: 1);
        if (
            !(
                rise > 0
                && MastFittingGeometry.FitsMast(
                    minimumHeight: 20,
                    rise: rise,
                    installHeight: 20,
                    mastHeight: 20,
                    supportHeight: 20 + rise
                )
            )
        )
            throw new Exception("Connected topmast must support the gaff topsail.");
        Console.WriteLine(
            "PASS: Gaff staged reefing, lower sensor, struck assembly and topmast fitting."
        );
    }

    // Each marker should match the area centroid of the panels still set.
    private static void CheckWindCenters(GaffAssetData data)
    {
        var vertices = data.Sail.Vertices;
        var triangles = data.Sail.SubmeshTriangles[0];
        var moment = Vector3.zero;
        float area = 0;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            var a = vertices[triangles[i]];
            var b = vertices[triangles[i + 1]];
            var c = vertices[triangles[i + 2]];
            float weight = Vector3.Cross(lhs: b - a, rhs: c - a).magnitude / 2;
            moment += (a + b + c) * (weight / 3);
            area += weight;
            GaffWindCenter center;
            if (i + 3 == data.TopsailTriangleStart)
                center = data.WindCenterMain.Value;
            else if (i + 3 == data.RingtailTriangleStart)
                center = data.WindCenterMainTop.Value;
            else if (i + 3 == triangles.Length)
                center = data.WindCenter;
            else
                continue;
            if ((center.Position - moment / area).magnitude > 0.002f)
                throw new Exception($"Wind center does not match cloth through index {i + 2}.");
        }
        Console.WriteLine("PASS: wind centers match all three sail plans.");
    }

    private static void CheckRingtailPlayback(GaffAssetData data)
    {
        var fit = GaffFittingGeometry.Pose(data: data, height: 1.2f, width: .85f, mastRadius: .16f);
        var cloth = new GaffClothGeometry(data: data, rest: fit);
        var waves = SailFlutter.Waves(time: 0.25, phase: 0, strength: 1);
        float fullPeak = cloth.Peak.y;
        float motion = 0;
        for (int i = data.RingtailVertexStart; i < cloth.Vertices.Length; i++)
        {
            var uv = data.Sail.UV[i];
            var point = cloth.VisualVertex(index: i, flutter: waves, foldSide: -1);
            float delta = (point - cloth.Vertices[i]).magnitude;
            if ((uv.y == 1 || (uv.y == 0 && (uv.x == 0 || uv.x == 1))) && delta > .001f)
                throw new Exception("Ringtail flutter or fold reversal broke an attachment.");
            motion = Math.Max(
                motion,
                Math.Abs(cloth.VisualVertex(index: i, flutter: waves).x - cloth.Vertices[i].x)
            );
        }
        if (motion < .001f)
            throw new Exception("No ringtail flutter.");
        var raised = cloth.Ringtail.Value;
        var boomOffset = new Vector3(x: 0, y: 0, z: -.15f);
        var gaffOffset = new Vector3(x: 0, y: -.3f, z: .4f);
        var adjusted = new GaffClothGeometry(
            data: data,
            rest: fit,
            boomOffset: boomOffset,
            gaffOffset: gaffOffset
        );
        var rig = adjusted.Ringtail.Value;
        if (
            (rig.HalyardStart - raised.HalyardStart - gaffOffset).magnitude > .0001f
            || (rig.ClewTieEnd - raised.ClewTieEnd - boomOffset).magnitude > .0001f
        )
            throw new Exception("Ringtail lines lost their fitted spar offsets.");
        for (int i = data.RingtailVertexStart; i < cloth.Vertices.Length; i++)
        {
            var shift = Vector3.Lerp(a: boomOffset, b: gaffOffset, t: data.Sail.UV[i].y);
            if (
                (
                    adjusted.Vertices[i] - cloth.Vertices[i] - fit.MultiplyVector(vector: shift)
                ).magnitude > .0001f
            )
                throw new Exception("Ringtail cloth lost its fitted spar offsets.");
        }
        cloth.Pose(deployment: .85f);
        var lowering = cloth.Ringtail.Value;
        if (
            lowering.ClubTiesVisible
            || lowering.ClubTransform.m13 >= raised.ClubTransform.m13
            || lowering.BoomTransform.m23 <= raised.BoomTransform.m23
            || lowering.HalyardEnd.y >= raised.HalyardEnd.y
            || lowering.ClewTieStart.z <= raised.ClewTieStart.z
        )
            throw new Exception("Ringtail rigging did not follow the lowering cloth.");

        float previousArea = 1;
        foreach (float set in new[] { .8f, .55f })
        {
            cloth.Pose(deployment: set);
            var points = (Vector3[])cloth.Vertices.Clone();
            float area = cloth.AreaFraction;
            if (area <= 0 || area >= previousArea)
                throw new Exception("Reefing did not reduce gaff area.");
            previousArea = area;
            foreach (float offset in new[] { .025f, .05f })
            {
                cloth.Pose(deployment: set - offset);
                if (Math.Abs(cloth.AreaFraction - area) > 1e-5f)
                    throw new Exception("Area changed during a hold.");
                for (int i = 0; i < cloth.VisibleVertexCount; i++)
                    if ((points[i] - cloth.Vertices[i]).sqrMagnitude > 1e-9f)
                        throw new Exception("Visible panels moved during a hold.");
            }
        }
        for (int i = 0; i <= 1000; i++)
        {
            float set = i / 1000f;
            cloth.Pose(deployment: set);
            bool ringtail = set > .8f;
            bool top = set > .55f;
            var center =
                ringtail ? data.WindCenter
                : top ? data.WindCenterMainTop.Value
                : data.WindCenterMain.Value;
            int count =
                ringtail ? data.Sail.SubmeshTriangles[0].Length
                : top ? data.RingtailTriangleStart
                : data.TopsailTriangleStart;
            if (
                cloth.Ringtail.HasValue != ringtail
                || cloth.TopsailVisible != top
                || cloth.VisibleTriangleCount != count
                || (cloth.WindCenter.Position - center.Position).sqrMagnitude > 1e-10f
                || !MastFittingGeometry.Finite(value: cloth.AreaFraction)
                || (set >= .5f && Math.Abs(cloth.Peak.y - fullPeak) > .0001f)
            )
                throw new Exception($"Incorrect sail plan at {set} deployment.");
        }
        if (!cloth.Ringtail.Value.ClubTiesVisible || cloth.AreaFraction != 1)
            throw new Exception("Reopening failed to restore the full ringtail.");
        Console.WriteLine("PASS: reefing, deployment, flutter, rigging, wind centers and area.");
    }

    private static void CheckGatheredCloth(GaffAssetData data)
    {
        // Measure the fabric itself. Its projected area should fall as it folds.
        float Surface(Vector3[] vertices)
        {
            var triangles = data.Sail.SubmeshTriangles[0];
            float area = 0;
            for (int i = data.RingtailTriangleStart; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                area += Vector3.Cross(lhs: b - a, rhs: c - a).magnitude / 2;
            }
            return area;
        }

        float restArea = Surface(vertices: data.Sail.Vertices);
        var cloth = new GaffClothGeometry(data: data, rest: Matrix4x4.identity);
        // Include the interpolation between poses, allowing a little solver stretch.
        for (int i = 0; i < 240; i++)
        {
            float reef = data.RingtailStrikeFraction * i / 240;
            cloth.Pose(deployment: 1 - reef);
            float ratio = Surface(vertices: cloth.Vertices) / restArea;
            if (!MastFittingGeometry.Finite(value: ratio) || Math.Abs(ratio - 1) > .03f)
                throw new Exception(
                    $"Ringtail fabric area changed to {ratio:P1} at {reef:P1} reef."
                );
        }
    }

    private static void CheckRingtail(GaffAssetData data, bool suspended)
    {
        CheckWindCenters(data: data);
        CheckGatheredCloth(data: data);
        CheckRingtailPlayback(data: data);
        CheckWoodAtlas(part: data.RingtailClub);
        CheckWoodAtlas(part: data.RingtailBoom);
        var triangles = data.Sail.SubmeshTriangles[0];
        if (
            !data.HasRingtail
            || data.RingtailVertexStart <= data.TopsailVertexStart
            || data.RingtailTriangleStart <= data.TopsailTriangleStart
            || data.RingtailTriangleStart >= triangles.Length
            || data.RingtailBoomLashings.Vertices.Length == 0
            || data.RingtailClubTies.Vertices.Length == 0
        )
            throw new Exception("Missing ringtail cloth or rigging.");
        for (int i = 0; i < triangles.Length; i++)
            if ((i >= data.RingtailTriangleStart) != (triangles[i] >= data.RingtailVertexStart))
                throw new Exception("Ringtail triangles cross the cloth boundary.");

        if (data.RingtailStrikeFraction != 0.2f || data.TopsailStrikeFraction != 0.45f)
            throw new Exception("Unexpected reefing stages.");
        var poses = data.ReefPoses;
        var fractions = data.ReefFractions;
        for (int i = 0; i < poses.Length; i++)
        {
            if (
                poses[i].Vertices.Length != data.Sail.Vertices.Length
                || poses[i].Ringtail.HasValue != (fractions[i] <= 0.2f)
                || (i > 0 && fractions[i] <= fractions[i - 1])
            )
                throw new Exception("Invalid pose or ringtail timing.");
        }
        foreach (float end in new[] { 0.2f, data.TopsailStrikeFraction })
        {
            int index = Array.IndexOf(array: fractions, value: end);
            if (index < 0 || Math.Abs(fractions[index + 1] - end - 0.05f) > 1e-6f)
                throw new Exception("Missing reefing hold.");
            for (int i = 0; i < data.Sail.Vertices.Length; i++)
                if ((poses[index].Vertices[i] - poses[index + 1].Vertices[i]).sqrMagnitude > 1e-10f)
                    throw new Exception("Cloth moved during a hold.");
        }
        var set = poses[0].Ringtail.Value;
        if (data.ForwardHalyard.HasValue != suspended)
            throw new Exception("Only suspended ringtail yards need a forward halyard.");
        if (data.ForwardHalyard is { } anchors)
        {
            var start = poses[0].GaffSparTransform.MultiplyPoint3x4(point: anchors.Gaff);
            var end = set.ClubTransform.MultiplyPoint3x4(point: anchors.Club);
            var middle = set.ClubTransform.MultiplyPoint3x4(
                point: (data.RingtailClub.BoundsMin + data.RingtailClub.BoundsMax) / 2
            );
            if (
                start.y >= set.HalyardStart.y
                || start.y <= end.y
                || end.z <= middle.z
                || set.HalyardEnd.z >= middle.z
            )
                throw new Exception(
                    "Suspended yard lifts must straddle its midpoint and lead upward."
                );
        }
        var down = poses[Array.IndexOf(array: fractions, value: 0.2f)].Ringtail.Value;
        if (
            !set.ClubTiesVisible
            || down.ClubTiesVisible
            || down.ClubTransform.m13 >= set.ClubTransform.m13
            || down.BoomTransform.m23 <= set.BoomTransform.m23
            || down.ClewTieStart.z <= set.ClewTieStart.z
            || down.HalyardEnd.y >= set.HalyardEnd.y
        )
            throw new Exception("Rigging failed to come in with the ringtail.");
        Console.WriteLine("PASS: ringtail mesh, moving rigging and staged reefing holds.");
    }

    private static void CheckFlutter(GaffAssetData data, GaffClothGeometry cloth)
    {
        var waves = SailFlutter.Waves(time: 0.25, phase: 0, strength: 1);
        foreach (float deployment in new[] { 1f, 0.9f })
        {
            cloth.Pose(deployment: deployment);
            float main = 0;
            float upper = 0;
            for (int i = 0; i < cloth.Vertices.Length; i++)
            {
                var point = cloth.Vertices[i];
                var visual = cloth.VisualVertex(index: i, flutter: waves);
                float motion = Math.Abs(visual.x - point.x);
                if (i < data.TopsailVertexStart)
                    main = Math.Max(main, motion);
                else if (data.Sail.Vertices[i].y > data.Sail.Vertices[data.Peak].y)
                    upper = Math.Max(upper, motion);
                if (
                    i >= data.TopsailVertexStart
                    && i < data.TopsailVertexStart + 3
                    && motion > 1e-5f
                )
                    throw new Exception("Flutter moved a topsail corner.");
            }
            if (main < 0.01f || upper < 0.01f)
                throw new Exception("The same flutter wave must move both gaff panels.");
        }
    }

    private static void CheckInitialSize(GaffAssetData data)
    {
        float scale = GaffFittingGeometry.BaseScale(data: data);
        float area = GaffFittingGeometry.BaseArea(data: data, scale: scale);
        float rise = GaffFittingGeometry.TopsailRise(data: data, scale: scale);
        float minimum = GaffFittingGeometry.MinimumHeight(data: data, verticalScale: scale);
        float jawDrop =
            (
                GaffFittingGeometry.Corner(data: data, index: data.Tack).y
                - data.BoomJaws.RestTransform.m13
            ) * scale;
        if (jawDrop <= 0 || Math.Abs(minimum - (8.8f + jawDrop)) > 1e-5f)
            throw new Exception(
                "The boom jaw must determine the lower placement limit on every gaff cut."
            );
        foreach (float support in new[] { 25f, 40f })
        {
            float top = MastFittingGeometry.PreviewHeight(
                requestedHeight: 25,
                minimumHeight: minimum,
                maximumHeight: MastFittingGeometry.MaximumHeight(
                    mastHeight: 25,
                    supportHeight: support,
                    rise: rise
                )
            );
            if (Math.Abs(top - Math.Min(25, support - rise)) > 1e-5f)
                throw new Exception(
                    "New gaff previews must start at the highest supported position."
                );
        }
        foreach (float radius in new[] { 0.08f, 0.1641f, 0.3f })
        {
            var fit = GaffFittingGeometry.Pose(data: data, height: 1, width: 1, mastRadius: radius);
            Vector3 Point(int index) =>
                fit.MultiplyPoint3x4(point: GaffFittingGeometry.Corner(data: data, index: index));
            if (Math.Abs(Point(data.Throat).y - Point(data.Tack).y - 8.8f) > 1e-5f)
                throw new Exception("Every gaff must have an 8.8 m mainsail luff at 100%.");
            float fittedArea = 0;
            foreach (var triangles in data.Sail.SubmeshTriangles)
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = Point(triangles[i]);
                    fittedArea +=
                        Vector3
                            .Cross(
                                lhs: Point(triangles[i + 1]) - a,
                                rhs: Point(triangles[i + 2]) - a
                            )
                            .magnitude / 2;
                }
            if (Math.Abs(fittedArea - area) > area * 1e-5f)
                throw new Exception("Mast diameter changed the fitted sail area.");
        }
    }

    private static void CheckWoodAtlas(GaffMeshPart part)
    {
        // The Full Gaff boom uses a painted atlas. Reserve a margin around its plain wood.
        int wood = Array.IndexOf(array: part.Materials, value: GaffMaterial.DarkWood);
        if (wood < 0 || part.SubmeshTriangles[wood].Length == 0)
            throw new Exception("Missing gaff wood faces.");
        foreach (int index in part.SubmeshTriangles[wood])
        {
            var uv = part.UV[index];
            if (!(uv.x >= 0.81f && uv.x <= 0.844f && uv.y >= 0.4f && uv.y <= 0.6f))
                throw new Exception("Gaff wood UVs reach outside the plain wood region.");
        }
    }

    private static void CheckRigging(GaffAssetData data, float radius, float height, float width)
    {
        float baseScale = GaffFittingGeometry.BaseScale(data: data);
        var fit = GaffFittingGeometry.Pose(
            data: data,
            height: height,
            width: width,
            mastRadius: radius
        );
        var resize = new Vector3(x: height, y: height, z: width);
        if ((GaffTransform.Scale(matrix: fit) - resize * baseScale).magnitude > 1e-5f)
            throw new Exception("Cloth must follow the mainsail scale and shipyard percentages.");
        foreach (var part in new[] { data.Boom, data.GaffSpar, GaffStruckBakedAsset.Shaft })
        {
            var spar = part.RestTransform;
            var local = GaffTransform.Scale(matrix: spar);
            var rotation = GaffTransform.Rotation(matrix: spar);
            foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
            {
                var actual = fit.MultiplyVector(
                    vector: rotation * Vector3.Scale(a: axis, b: local)
                );
                var expected =
                    Vector3.Scale(a: resize, b: spar.MultiplyVector(vector: axis)) * baseScale;
                if ((actual - expected).magnitude > 1e-5f)
                    throw new Exception("Rigging must fit uniformly before the shipyard resize.");
            }
        }
        var boom = data.Boom.RestTransform;
        float reach =
            (data.BoomJaws.RestTransform.m23 - boom.m23) * radius / data.ReferenceMastRadius;
        var position = GaffFittingGeometry.SparPosition(
            spar: boom,
            assemblyOffset: fit.m23,
            assemblyWidth: fit.m22,
            reach: reach
        );
        var scale = GaffTransform.Scale(matrix: boom);
        var bounds = GaffFittingGeometry.BoomBounds(
            boom: data.Boom,
            assembly: fit,
            position: position,
            localScale: scale
        );
        if (Math.Abs(fit.MultiplyPoint3x4(point: position).z + reach) > 1e-5f)
            throw new Exception("Boom heel moved away from its jaws.");
        var sheet = fit.MultiplyPoint3x4(
            point: position + Vector3.Scale(a: data.SheetLineAttachment, b: scale)
        );
        foreach (var point in new[] { sheet, bounds.center })
        {
            foreach (float angle in new[] { 15f, 45f, 85f })
            {
                var left = MastFittingGeometry
                    .PivotRotation(center: Vector3.zero, axis: Vector3.up, degrees: angle)
                    .MultiplyPoint3x4(point: point);
                var right = MastFittingGeometry
                    .PivotRotation(center: Vector3.zero, axis: Vector3.up, degrees: -angle)
                    .MultiplyPoint3x4(point: point);
                if (Math.Abs(left.x + right.x) > 1e-4f || Math.Abs(left.z - right.z) > 1e-4f)
                    throw new Exception(
                        "Boom clearance and sheet travel must mirror across the centerline."
                    );
            }
        }
        if (
            Math.Abs(bounds.size.y - bounds.size.x) > 1e-5f
            || Math.Abs(bounds.center.y - fit.MultiplyPoint3x4(point: position).y) > 1e-5f
        )
            throw new Exception("The halyard tie enlarged or shifted the boom clearance box.");
        int wood = Array.IndexOf(array: data.Boom.Materials, value: GaffMaterial.DarkWood);
        foreach (int index in data.Boom.SubmeshTriangles[wood])
        {
            var point = data.Boom.Vertices[index];
            var delta =
                fit.MultiplyPoint3x4(point: position + Vector3.Scale(a: point, b: scale))
                - bounds.center;
            if (
                Math.Abs(delta.x) > bounds.extents.x
                || Math.Abs(delta.y) > bounds.extents.y
                || Math.Abs(delta.z) > bounds.extents.z
            )
                throw new Exception("Fitted boom exceeds the shipyard clearance box.");
        }
    }

    private static void CheckJaws(GaffAssetData data, float radius, float width, float height = 1)
    {
        var fit = GaffFittingGeometry.Pose(
            data: data,
            height: height,
            width: width,
            mastRadius: radius
        );
        var boomPose = GaffTransform.TRS(
            pos: Vector3.up * (fit.m13 + data.BoomJaws.RestTransform.m13 * fit.m11),
            q: Quaternion.identity,
            s: GaffFittingGeometry.JawScale(data: data, radius: radius)
        );
        CheckRigidScale(
            jaws: data.BoomJaws,
            pose: boomPose,
            scale: radius / data.ReferenceMastRadius
        );
        CheckBoomWrap(jaws: data.BoomJaws, pose: boomPose, radius: radius);
        float minimum = GaffFittingGeometry.MinimumHeight(data: data, verticalScale: fit.m11);
        if (Math.Abs(boomPose.m13 + minimum) > 1e-5f)
            throw new Exception("The lowest placement must seat the boom jaws at the mast foot.");
        float upperRadius = radius * 0.8f;
        var upperScale = GaffFittingGeometry.JawScale(data: data, radius: upperRadius);
        float gaffScale = upperRadius / data.ReferenceMastRadius;
        CheckRigidScale(
            jaws: GaffStruckBakedAsset.Jaws,
            pose: GaffTransform.TRS(
                pos: Vector3.up * (fit.m13 + GaffStruckBakedAsset.Jaws.RestTransform.m13 * fit.m11),
                q: Quaternion.identity,
                s: upperScale
            ),
            scale: gaffScale
        );
        var cloth = new GaffClothGeometry(data: data, rest: fit);
        foreach (float deployment in new[] { 1f, 0.8f, 0.55f, 0.225f, 0.05f })
        {
            var spar = cloth.GaffSparPose(deployment: deployment);
            var rotation = GaffTransform.Rotation(matrix: spar);
            float heel = fit.m13 + spar.m13 * fit.m11;
            var pivot = GaffFittingGeometry.GaffJawPosition(
                heelHeight: heel,
                rotation: rotation,
                reach: data.GaffJawReach * upperScale.z
            );
            var pose = GaffTransform.TRS(pos: pivot, q: rotation, s: upperScale);
            var heelPoint = pose.MultiplyPoint3x4(point: Vector3.back * data.GaffJawReach);
            var sparPosition = GaffFittingGeometry.SparPosition(
                spar: spar,
                assemblyOffset: fit.m23,
                assemblyWidth: fit.m22,
                reach: data.GaffJawReach * upperScale.z
            );
            if (
                pivot.x != 0
                || pivot.z != 0
                || (heelPoint - fit.MultiplyPoint3x4(point: sparPosition)).magnitude > 1e-5f
            )
                throw new Exception(
                    "Gaff jaws must remain centered on the mast and meet the spar heel."
                );
            CheckRigidScale(jaws: data.GaffJaws, pose: pose, scale: gaffScale);
        }
    }

    private static void CheckRigidScale(GaffMeshPart jaws, Matrix4x4 pose, float scale)
    {
        foreach (var triangles in jaws.SubmeshTriangles)
            for (int i = 0; i < triangles.Length; i += 3)
            for (int edge = 0; edge < 3; edge++)
            {
                var a = jaws.Vertices[triangles[i + edge]];
                var b = jaws.Vertices[triangles[i + (edge + 1) % 3]];
                var fitted = pose.MultiplyVector(vector: b - a);
                if (!(Math.Abs(fitted.magnitude - (b - a).magnitude * scale) < 1e-5f))
                    throw new Exception("Jaw edges must all use the same scale.");
            }
    }

    private static void CheckBoomWrap(GaffMeshPart jaws, Matrix4x4 pose, float radius)
    {
        // Check the visible outside of the wrap, including the bridge ahead of the mast.
        float halfWidth = (jaws.BoundsMax.x - jaws.BoundsMin.x) * pose.m00 / 2;
        if (halfWidth < 1.2f * radius || halfWidth > 1.35f * radius)
            throw new Exception("Boom jaws lost their authored width relative to the mast.");
        foreach (var triangles in jaws.SubmeshTriangles)
            for (int i = 0; i < triangles.Length; i += 3)
            for (int edge = 0; edge < 3; edge++)
            {
                var a = pose.MultiplyPoint3x4(point: jaws.Vertices[triangles[i + edge]]);
                var b = pose.MultiplyPoint3x4(point: jaws.Vertices[triangles[i + (edge + 1) % 3]]);
                if (a.x * b.x <= 0 && a.z > radius && b.z > radius)
                    return;
            }
        throw new Exception("Boom jaws must cross the centerline forward of the mast.");
    }
}
