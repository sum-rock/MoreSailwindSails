// Exercises fitted gaff reefing against the baked gaff poses.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.TopsailGaff;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.TopsailGaff;

internal static class TopsailGaffChecks
{
    private const float FullGaffHeight = 8.8f;

    internal static void Run()
    {
        CheckPreviewPlacement();
        CheckUpperSeats();
        Console.WriteLine("Checking Mk.A and Mk.AR gaffs");
        CheckPair(
            create: Utils.BakeParity.Gaff("A").Create,
            ringtail: Utils.BakeParity.Gaff("AR").Create(),
            suspended: true,
            gaffLength: 11f,
            length: 10.815f,
            exposedEnd: 1.29f,
            tieZ: -10.435894f,
            normalZ: -0.34891471f
        );
        Console.WriteLine("Checking Mk.B and Mk.BR gaffs");
        CheckPair(
            create: Utils.BakeParity.Gaff("B").Create,
            ringtail: Utils.BakeParity.Gaff("BR").Create(),
            suspended: true,
            gaffLength: 12f,
            length: 8.305f,
            exposedEnd: 0.3f,
            tieZ: -8.105552f,
            normalZ: -0.43626451f
        );
        Console.WriteLine("Checking Mk.C and Mk.CR gaffs");
        CheckPair(
            create: Utils.BakeParity.Gaff("C").Create,
            ringtail: Utils.BakeParity.Gaff("CR").Create(),
            suspended: false,
            gaffLength: 7.2f,
            length: 7.015f,
            exposedEnd: 2.19f,
            tieZ: -6.907887f,
            normalZ: -0.49781494f
        );
        Console.WriteLine("Checking Mk.D and Mk.DR gaffs");
        CheckPair(
            create: Utils.BakeParity.Gaff("D").Create,
            ringtail: Utils.BakeParity.Gaff("DR").Create(),
            suspended: false,
            gaffLength: 7.5f,
            length: 7.315f,
            exposedEnd: 7.29f,
            tieZ: -7.186414f,
            normalZ: -0.48222345f
        );
    }

    private static void CheckUpperSeats()
    {
        var sections = new List<StayShaftGeometry>
        {
            new StayShaftGeometry(
                bottom: new Vector3(-0.3f, 9, 0),
                top: new Vector3(-0.3f, 15, 0),
                radius: 0.06f
            ),
            new StayShaftGeometry(
                bottom: new Vector3(0.2f, 4, 0.15f),
                top: new Vector3(0.5f, 10, 0.15f),
                radius: 0.10f
            ),
        };
        var swing = new Quaternion(0, 0.70710678f, 0, 0.70710678f);
        (Vector3 center, Vector3 axis, float radius) Seat(float height) =>
            MastFittingGeometry.UpperSeat(
                sections: sections,
                baseHead: 5,
                height: height,
                swing: swing,
                baseRadius: 0.2f
            );
        var lower = Seat(5);
        var upper = Seat(7);
        var next = Seat(12);
        if (
            lower.radius != 0.2f
            || lower.center != Vector3.up * 5
            || upper.radius != 0.10f
            || (upper.center - new Vector3(0.15f, 7, -0.35f)).magnitude > 0.00001f
            || (upper.axis - new Vector3(0, 1, -0.05f).normalized).magnitude > 0.00001f
            || Seat(9.5f).radius != 0.10f
            || next.radius != 0.06f
            || (next.center - new Vector3(0, 12, 0.3f)).magnitude > 0.00001f
        )
            throw new Exception(
                "Upper fittings left their supporting section during sail rotation."
            );
        sections.Clear();
        if (Seat(7).center != Vector3.up * 7 || Seat(7).radius != 0.2f)
            throw new Exception("Removing a topmast left a stale fitting offset.");
    }

    private static void CheckPair(
        Func<TopsailGaffAssetData> create,
        TopsailGaffAssetData ringtail,
        bool suspended,
        float gaffLength,
        float length,
        float exposedEnd,
        float tieZ,
        float normalZ
    )
    {
        var standard = create();
        foreach (var cut in new[] { standard, ringtail })
        {
            CheckDetails(data: cut);
            CheckReefGear(data: cut);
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

    private static void CheckReefGear(TopsailGaffAssetData data)
    {
        if (
            data.CanvasUV.Length != data.Sail.Vertices.Length
            || data.CanvasUV.Any(p => !(p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1))
        )
            throw new Exception("Deployed gaff UVs must stay within the canvas.");

        var mesh = new TopsailGaffReefGeometry(data: data, showReefingRopes: true);
        int boom = data.ReefAnchors.Length;
        var cringles = new TopsailGaffReefGeometry(data: data, showReefingRopes: false);
        // Each current cut has eight closed turns around the boom. The other loops are cringles.
        var loops = data.ReefLines.Where(l => l.Closed).ToArray();
        int expected = (loops.Length - 8) * 12 * RoutedRopeGeometry.Sides;
        if (
            mesh.Vertices.Length != data.ReefLines.Sum(l => l.Count) * RoutedRopeGeometry.Sides
            || cringles.Vertices.Length != expected
            || cringles.Triangles.Length != expected * 6
            || cringles.Triangles.Any(i => i < 0 || i >= expected)
            || cringles.Weights.Any(w => w.boneIndex0 == boom)
        )
            throw new Exception("Hiding gaff reefing ropes must keep only cloth-bound cringles.");
        if (
            data.ReefAnchors.Any(i => i < 0 || i >= data.TopsailVertexStart)
            || data.ReefLines.Count(l => l.Closed) < 16
            || mesh.Vertices.Length == 0
            || mesh.Vertices.Length >= 65536
            || mesh.Triangles.Any(i => i < 0 || i >= mesh.Vertices.Length)
            || mesh.Normals.Any(n => !(Math.Abs(n.sqrMagnitude - 1) < .001f))
            || !mesh.Weights.Any(w => w.boneIndex0 == boom && w.weight0 == 1)
        )
            throw new Exception("Expected closed cringles and boom turns in one finite reef mesh.");
        foreach (var w in mesh.Weights)
        {
            if (
                w.boneIndex0 > boom
                || w.boneIndex1 > boom
                || w.boneIndex2 > boom
                || w.boneIndex3 > boom
                || !(
                    w.weight0 >= w.weight1
                    && w.weight1 >= w.weight2
                    && w.weight2 >= w.weight3
                    && w.weight3 >= 0
                )
                || Math.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1) > 1e-5f
            )
                throw new Exception("Invalid reef attachment weights.");
        }
        // Each free reef point should sit just off the surface reconstructed
        // from its three cloth bones. The fourth bone belongs to the boom.
        foreach (var line in data.ReefLines)
            for (int i = 0; i < line.Count; i++)
            {
                var w = line.Weight(index: i);
                if (w.weight3 > 0 || w.boneIndex0 == boom)
                    continue;
                Vector3 Rest(int bone) => data.Sail.Vertices[data.ReefAnchors[bone]];
                var p = Rest(w.boneIndex0) * w.weight0;
                if (w.weight1 > 0)
                    p += Rest(w.boneIndex1) * w.weight1;
                if (w.weight2 > 0)
                    p += Rest(w.boneIndex2) * w.weight2;
                var d = line.Point(index: i) - p;
                if (!(Math.Abs(d.x) < .1f && Math.Abs(d.y) < .0001f && Math.Abs(d.z) < .0001f))
                    throw new Exception($"Reef point detached from its sail triangle by {d}.");
            }
        Console.WriteLine(
            $"PASS: canvas atlas and shared reef mesh with {boom} cloth anchors and {mesh.Vertices.Length} vertices."
        );
    }

    private static void CheckStruckHardware(TopsailGaffAssetData data, float length)
    {
        var shaft = data.Struck.Shaft;
        var heel = data.Struck.Heel;
        var tip = data.Struck.Tip;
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
        TopsailGaffAssetData data,
        float length,
        float exposedEnd,
        float tieZ,
        float normalZ
    )
    {
        var roll = data.Struck.Roll;
        var cloth = Array.IndexOf(roll.Materials, TopsailGaffMaterial.Cloth);
        if (roll.SubmeshTriangles[cloth].Any(i => roll.UV[i].y != .5f))
            throw new Exception("The gaff roll must sample the centre of the struck texture.");
        float Z(float z) => data.StruckOffset + z * data.StruckScale;
        var boom = data.Boom;
        var bottom = boom.RestTransform.MultiplyPoint3x4(boom.BoundsMin);
        int tie = roll.SubmeshTriangles[Array.IndexOf(roll.Materials, TopsailGaffMaterial.Black)][
            0
        ];
        var normal = roll.Normals[tie];
        normal.z /= data.StruckScale;
        if (
            Math.Abs(Z(roll.BoundsMax.z) + 0.395f) > 5e-6f
            || Math.Abs(data.StruckLength - length) > 5e-6f
            || Math.Abs(Z(roll.BoundsMin.z) - bottom.z - exposedEnd) > 5e-6f
            || Math.Abs(roll.BoundsMin.y - bottom.y - 0.01022744f) > 5e-6f
            || Math.Abs(Z(roll.Vertices[tie].z) - tieZ) > 5e-6f
            || Math.Abs(normal.normalized.z - normalZ) > 1e-6f
        )
            throw new Exception(
                "Struck gaff roll, tie or exposed boom differs from its authored cut."
            );
    }

    private static void CheckPreviewPlacement()
    {
        var data = Utils.BakeParity.Gaff("DR").Create();
        foreach (float topRadius in new[] { 0.2f, 0.1f })
        {
            // The shaft continues below the usable 40 m installation range.
            var vertices = new[]
            {
                new Vector3(0.2f, 0, -41),
                new Vector3(0, 0.2f, -41),
                new Vector3(topRadius, 0, 0),
            };
            foreach (float resize in new[] { 1f, 1.5f, 3f })
            {
                float luff = FullGaffHeight * resize;
                foreach (float height in new[] { luff - 0.1f, luff, 35f })
                {
                    float Sample(float offset) =>
                        MastFittingGeometry.MastRadius(
                            vertices: vertices,
                            triangles: new[] { 0, 1, 2 },
                            matrix: Matrix4x4.identity,
                            center: Vector3.forward * (height - 40 + offset),
                            axis: Vector3.forward
                        );
                    float vertical =
                        TopsailGaffFittingGeometry.BaseScale(data: data, baseHeight: FullGaffHeight)
                        * resize;
                    var seats = TopsailGaffFittingGeometry.JawRadii(
                        data: data,
                        verticalScale: vertical,
                        sample: Sample
                    );
                    float jawDepth =
                        (
                            TopsailGaffFittingGeometry.Corner(data: data, index: data.Throat).y
                            - data.BoomJaws.RestTransform.m13
                        ) * vertical;
                    float expected = 0.2f + (topRadius - 0.2f) * (height + 1 - jawDepth) / 41;
                    var spar = data.ReefPoses[0].GaffSparTransform;
                    float throat = TopsailGaffFittingGeometry
                        .Corner(data: data, index: data.Throat)
                        .y;
                    float pivot = TopsailGaffFittingGeometry
                        .GaffJawPosition(
                            heelHeight: (spar.m13 - throat) * vertical,
                            rotation: TopsailGaffTransform.Rotation(matrix: spar),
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

    private static void CheckTopsail(TopsailGaffAssetData data)
    {
        foreach (
            var part in new[]
            {
                data.Boom,
                data.GaffSpar,
                data.Struck.Shaft,
                data.BoomJaws,
                data.GaffJaws,
                data.Struck.Jaws,
            }
        )
            CheckWood(part: part);
        Console.WriteLine("PASS: gaff spars and jaws retain wood faces and finite UVs.");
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
        CheckJaws(data: data, radius: 0.1641f, width: 1f, baseHeight: FullGaffHeight * 1.25f);
        Console.WriteLine(
            "PASS: boom jaws fit their seat and gaff jaws retain their struck diameter through reefing."
        );
        var fit = TopsailGaffFittingGeometry.Pose(
            data: data,
            baseScale: TopsailGaffFittingGeometry.BaseScale(data: data, baseHeight: FullGaffHeight),
            height: 1.2f,
            width: 0.8f,
            mastRadius: 0.3f
        );
        var cloth = new TopsailGaffClothGeometry(data: data, rest: fit);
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
        float rise = TopsailGaffFittingGeometry.TopsailRise(data: data, scale: 1);
        if (
            !(
                rise > 0
                && MastFittingGeometry.FitsTopsail(
                    luff: 20,
                    installHeight: 20,
                    maximumHeight: MastFittingGeometry.MaximumHeight(
                        mastHeight: 20,
                        supportHeight: 20 + rise,
                        rise: rise
                    )
                )
            )
        )
            throw new Exception("Connected topmast must support the gaff topsail.");
        Console.WriteLine(
            "PASS: Gaff staged reefing, lower sensor, struck assembly and topmast fitting."
        );
    }

    // Each marker should match the area centroid of the panels still set.
    private static void CheckWindCenters(TopsailGaffAssetData data)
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
            TopsailGaffWindCenter center;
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

    private static void CheckRingtailPlayback(TopsailGaffAssetData data)
    {
        var fit = TopsailGaffFittingGeometry.Pose(
            data: data,
            baseScale: TopsailGaffFittingGeometry.BaseScale(data: data, baseHeight: FullGaffHeight),
            height: 1.2f,
            width: .85f,
            mastRadius: .16f
        );
        var cloth = new TopsailGaffClothGeometry(data: data, rest: fit);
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
        var adjusted = new TopsailGaffClothGeometry(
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

    private static void CheckGatheredCloth(TopsailGaffAssetData data)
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
        var cloth = new TopsailGaffClothGeometry(data: data, rest: Matrix4x4.identity);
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

    private static void CheckRingtail(TopsailGaffAssetData data, bool suspended)
    {
        CheckWindCenters(data: data);
        CheckGatheredCloth(data: data);
        CheckRingtailPlayback(data: data);
        CheckWood(part: data.RingtailClub);
        CheckWood(part: data.RingtailBoom);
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

    private static void CheckFlutter(TopsailGaffAssetData data, TopsailGaffClothGeometry cloth)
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

    private static void CheckInitialSize(TopsailGaffAssetData data)
    {
        float scale = TopsailGaffFittingGeometry.BaseScale(data: data, baseHeight: FullGaffHeight);
        float area = TopsailGaffFittingGeometry.BaseArea(data: data, scale: scale);
        float rise = TopsailGaffFittingGeometry.TopsailRise(data: data, scale: scale);
        foreach (float support in new[] { 25f, 40f })
        {
            float top = MastFittingGeometry.MaximumHeight(
                mastHeight: 25,
                supportHeight: support,
                rise: rise
            );
            if (Math.Abs(top - Math.Min(25, support - rise)) > 1e-5f)
                throw new Exception(
                    "New gaff previews must start at the highest supported position."
                );
        }
        foreach (float radius in new[] { 0.08f, 0.1641f, 0.3f })
        {
            var fit = TopsailGaffFittingGeometry.Pose(
                data: data,
                baseScale: scale,
                height: 1,
                width: 1,
                mastRadius: radius
            );
            Vector3 Point(int index) =>
                fit.MultiplyPoint3x4(
                    point: TopsailGaffFittingGeometry.Corner(data: data, index: index)
                );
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

    private static void CheckDetails(TopsailGaffAssetData data)
    {
        foreach (var material in Enum.GetValues<TopsailGaffMaterial>())
        {
            var finish = Array.Find(data.Palette, f => f.Material == material);
            if (
                finish.Color.sqrMagnitude <= 0
                || Math.Abs(finish.Smoothness - 0.35f) > 1e-5f
                || finish.Metallic != (material == TopsailGaffMaterial.Metal ? 0.5f : 0)
            )
                throw new Exception($"Missing or changed Blender finish for {material}.");
        }
        foreach (
            var part in new[]
            {
                data.GaffJaws,
                data.BoomJaws,
                data.BoomFittings,
                data.GaffSpar,
                data.TopBlock,
                data.SheetBlock,
                data.Struck.Jaws,
                data.Struck.Fittings,
                data.Struck.ThroatBlock,
                data.Struck.PeakBlock,
                data.Struck.TopsailBlock,
                data.Struck.PinRails,
            }
        )
        foreach (
            var material in new[]
            {
                TopsailGaffMaterial.Ash,
                TopsailGaffMaterial.Metal,
                TopsailGaffMaterial.Black,
            }
        )
            if (Array.IndexOf(part.Materials, material) < 0)
                throw new Exception($"Missing {material} fittings.");
        // The cheeks flare sideways around the mast, staying in line with the spar in profile.
        var jaws = data.GaffJaws;
        int wood = Array.IndexOf(array: jaws.Materials, value: TopsailGaffMaterial.DarkWood);
        foreach (int index in jaws.SubmeshTriangles[wood])
            if (Math.Abs(jaws.Vertices[index].y) > 0.085f)
                throw new Exception("Gaff jaw bends away from the spar axis.");
        foreach (var sample in data.ReefPoses)
        {
            var rotation = TopsailGaffTransform.Rotation(matrix: sample.GaffSparTransform);
            foreach (var vertex in jaws.Vertices)
            {
                var point = rotation * vertex;
                if (
                    point.x * point.x + point.z * point.z
                    < data.ReferenceMastRadius * data.ReferenceMastRadius
                )
                    throw new Exception(
                        "Rigid gaff jaws or parrel intersect the mast while reefing."
                    );
            }
        }
        CheckClothEdges(data: data);
        if (data.SheetPath.Length != 8 || data.Routes.Length != 5 || data.Struck.Routes.Length != 5)
            throw new Exception("Missing sheeting or halyard paths.");
        for (int i = 0; i < data.Routes.Length; i++)
        {
            var route = data.Routes[i];
            var struck = data.Struck.Routes[i];
            var blocks = new[]
            {
                data.Struck.ThroatBlock,
                data.Struck.PeakBlock,
                data.Struck.TopsailBlock,
            };
            foreach (var path in new[] { route, struck })
            {
                if (path.Anchors.Contains('M') != (i < blocks.Length))
                    throw new Exception("A halyard lost its mast block.");
                for (int j = 0; j < path.Anchors.Length; j++)
                {
                    if (path.Anchors[j] != 'M')
                        continue;
                    var block = blocks[i];
                    var lead = path.Points[j] - Vector3.up * block.RestTransform.m13;
                    if (
                        lead.x < block.BoundsMin.x
                        || lead.x > block.BoundsMax.x
                        || lead.y < block.BoundsMin.y
                        || lead.y > block.BoundsMax.y
                        || lead.z < block.BoundsMin.z
                        || lead.z > block.BoundsMax.z
                    )
                        throw new Exception($"Misaligned {path.Name} upper block.");
                }
            }
            CheckPin(rails: data.Struck.PinRails, route: route);
            CheckPin(rails: data.Struck.PinRails, route: struck);
            if (
                route.Name != struck.Name
                || route.Points.Length != struck.Points.Length
                || route.Points.Length != route.Anchors.Length
                || struck.Anchors.Contains('C')
            )
                throw new Exception("Rigging cannot switch to the struck spar.");
        }
    }

    private static void CheckClothEdges(TopsailGaffAssetData data)
    {
        // Interior edges occur twice. Only the panel boundaries remain after pairing.
        var boundary = new HashSet<(int a, int b)>();
        var triangles = data.Sail.SubmeshTriangles[0];
        for (int i = 0; i < triangles.Length; i += 3)
        for (int j = 0; j < 3; j++)
        {
            int a = triangles[i + j];
            int b = triangles[i + (j + 1) % 3];
            var edge = a < b ? (a, b) : (b, a);
            if (!boundary.Add(edge))
                boundary.Remove(edge);
        }
        if (data.HoopVertices.Length != 6)
            throw new Exception("Expected three mast hoops per panel.");
        int topEnd = data.HasRingtail ? data.RingtailVertexStart : data.Sail.Vertices.Length;
        for (int i = 0; i < data.HoopVertices.Length; i++)
        {
            int v = data.HoopVertices[i];
            if (
                (i < 3 ? v >= data.TopsailVertexStart : v < data.TopsailVertexStart)
                || v >= topEnd
                || !boundary.Any(e => e.a == v || e.b == v)
            )
                throw new Exception("Hoop must meet its sail hem.");
        }
    }

    private static void CheckPin(TopsailGaffMeshPart rails, TopsailGaffRoute route)
    {
        var end = route.Points[^1];
        // The ash pins extend through the dark wood rails. Require a pin directly
        // above and below each fall, even if the rail itself spans the endpoint.
        int ash = Array.IndexOf(rails.Materials, TopsailGaffMaterial.Ash);
        bool above = false,
            below = false;
        foreach (int index in rails.SubmeshTriangles[ash])
        {
            var delta = rails.Vertices[index] - end;
            if (delta.x * delta.x + delta.z * delta.z > 0.016f * 0.016f)
                continue;
            above |= delta.y > 0.09f;
            below |= delta.y < -0.09f;
        }
        if (route.Anchors[^1] != 'P' || !above || !below)
            throw new Exception($"{route.Name} must terminate on a lower mast belaying pin.");
    }

    private static void CheckWood(TopsailGaffMeshPart part)
    {
        int wood = Array.IndexOf(array: part.Materials, value: TopsailGaffMaterial.DarkWood);
        if (wood < 0 || part.SubmeshTriangles[wood].Length == 0)
            throw new Exception("Missing gaff wood faces.");
        foreach (int index in part.SubmeshTriangles[wood])
        {
            var uv = part.UV[index];
            if (!float.IsFinite(uv.x) || !float.IsFinite(uv.y))
                throw new Exception("Gaff wood has invalid texture coordinates.");
        }
    }

    private static void CheckRigging(
        TopsailGaffAssetData data,
        float radius,
        float height,
        float width
    )
    {
        float baseScale = TopsailGaffFittingGeometry.BaseScale(
            data: data,
            baseHeight: FullGaffHeight
        );
        var fit = TopsailGaffFittingGeometry.Pose(
            data: data,
            baseScale: baseScale,
            height: height,
            width: width,
            mastRadius: radius
        );
        var resize = new Vector3(x: height, y: height, z: width);
        if ((TopsailGaffTransform.Scale(matrix: fit) - resize * baseScale).magnitude > 1e-5f)
            throw new Exception("Cloth must follow the mainsail scale and shipyard percentages.");
        foreach (var part in new[] { data.Boom, data.GaffSpar, data.Struck.Shaft })
        {
            var spar = part.RestTransform;
            var local = TopsailGaffTransform.Scale(matrix: spar);
            var rotation = TopsailGaffTransform.Rotation(matrix: spar);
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
        var position = TopsailGaffFittingGeometry.SparPosition(
            spar: boom,
            assemblyOffset: fit.m23,
            assemblyWidth: fit.m22,
            reach: reach
        );
        var scale = TopsailGaffTransform.Scale(matrix: boom);
        var bounds = TopsailGaffFittingGeometry.BoomBounds(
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
        int wood = Array.IndexOf(array: data.Boom.Materials, value: TopsailGaffMaterial.DarkWood);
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

    private static void CheckJaws(
        TopsailGaffAssetData data,
        float radius,
        float width,
        float height = 1,
        float baseHeight = FullGaffHeight
    )
    {
        var fit = TopsailGaffFittingGeometry.Pose(
            data: data,
            baseScale: TopsailGaffFittingGeometry.BaseScale(data: data, baseHeight: baseHeight),
            height: height,
            width: width,
            mastRadius: radius
        );
        var boomPose = TopsailGaffTransform.TRS(
            pos: Vector3.up * (fit.m13 + data.BoomJaws.RestTransform.m13 * fit.m11),
            q: Quaternion.identity,
            s: TopsailGaffFittingGeometry.JawScale(data: data, radius: radius)
        );
        CheckRigidScale(
            jaws: data.BoomJaws,
            pose: boomPose,
            scale: radius / data.ReferenceMastRadius
        );
        CheckBoomWrap(jaws: data.BoomJaws, pose: boomPose, radius: radius);
        // At native minimum height, the tack is at the boundary and the jaw sits below it.
        float tack = fit.MultiplyPoint3x4(
            point: TopsailGaffFittingGeometry.Corner(data: data, index: data.Tack)
        ).y;
        if (Math.Abs(tack + baseHeight * height) > 1e-5f || boomPose.m13 >= tack)
            throw new Exception("The jaw must remain below the native luff boundary.");
        float upperRadius = radius * 0.8f;
        var upperScale = TopsailGaffFittingGeometry.JawScale(data: data, radius: upperRadius);
        float gaffScale = upperRadius / data.ReferenceMastRadius;
        CheckRigidScale(
            jaws: data.Struck.Jaws,
            pose: TopsailGaffTransform.TRS(
                pos: Vector3.up * (fit.m13 + data.Struck.Jaws.RestTransform.m13 * fit.m11),
                q: Quaternion.identity,
                s: upperScale
            ),
            scale: gaffScale
        );
        var cloth = new TopsailGaffClothGeometry(data: data, rest: fit);
        foreach (float deployment in new[] { 1f, 0.8f, 0.55f, 0.225f, 0.05f })
        {
            var spar = cloth.GaffSparPose(deployment: deployment);
            var rotation = TopsailGaffTransform.Rotation(matrix: spar);
            float heel = fit.m13 + spar.m13 * fit.m11;
            var pivot = TopsailGaffFittingGeometry.GaffJawPosition(
                heelHeight: heel,
                rotation: rotation,
                reach: data.GaffJawReach * upperScale.z
            );
            var pose = TopsailGaffTransform.TRS(pos: pivot, q: rotation, s: upperScale);
            var heelPoint = pose.MultiplyPoint3x4(point: Vector3.back * data.GaffJawReach);
            var sparPosition = TopsailGaffFittingGeometry.SparPosition(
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

    private static void CheckRigidScale(TopsailGaffMeshPart jaws, Matrix4x4 pose, float scale)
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

    private static void CheckBoomWrap(TopsailGaffMeshPart jaws, Matrix4x4 pose, float radius)
    {
        // The bolt ends span 0.454 m on the 0.3 m reference mast. The parrel crosses in front.
        float halfWidth = (jaws.BoundsMax.x - jaws.BoundsMin.x) * pose.m00 / 2;
        if (halfWidth < 1.50f * radius || halfWidth > 1.53f * radius)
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
