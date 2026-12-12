// Exercises fitted gaff reefing against the baked Mk.A poses.
using System;
using MoreSailwindSails.Sails.Gaff;
using MoreSailwindSails.Sails.Gaff.MkA;

namespace MoreSailwindSails.Tests.GeometryChecks.Gaff;

internal static class TopsailGaffChecks
{
    internal static void Run()
    {
        // A literal constructor per mesh vertex makes the startup factory expensive to JIT.
        Func<GaffAssetData> create = TopsailGaffMkABakedAsset.Create;
        int ilBytes = create.Method.GetMethodBody().GetILAsByteArray().Length;
        if (ilBytes > 16384)
            throw new Exception($"Gaff startup factory grew to {ilBytes:N0} bytes of IL.");
        Console.WriteLine($"PASS: gaff startup factory is {ilBytes:N0} bytes of IL.");
        var data = TopsailGaffMkABakedAsset.Create();
        var fit = GaffFittingGeometry.Pose(
            data: data,
            baseScale: 1,
            height: 1.2f,
            width: 0.8f,
            mastRadius: 0.3f
        );
        var cloth = new GaffClothGeometry(data: data, rest: fit);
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
        if (
            cloth.Peak.y >= peak
            || cloth.GaffSparPose(deployment: 0).m13 >= spar
            || data.Struck.Vertices.Length == 0
        )
            throw new Exception(
                "Expected the mainsail and gaff to lower into the struck assembly."
            );
        float rise = GaffFittingGeometry.TopsailRise(data: data, scale: 1);
        if (
            !(
                rise > 0
                && GaffFittingGeometry.FitsMast(
                    luff: 20,
                    rise: rise,
                    installHeight: 20,
                    mastHeight: 20,
                    supportHeight: 20 + rise
                )
            )
        )
            throw new Exception("Connected topmast must support the gaff topsail.");
        Console.WriteLine(
            "PASS: Mk.A gaff staged reefing, lower sensor, struck assembly and topmast fitting."
        );
    }
}
