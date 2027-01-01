// Exercise the actual bake retention rules and simulate Unity lifetimes with counted objects.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.Spencer;
using MoreSailwindSails.Sails.Utils.Resources;

namespace MoreSailwindSails.Tests.GeometryChecks.Utils;

internal static class MeshLifecycleChecks
{
    internal static void Run()
    {
        var gaff = BakeParity.Gaff("AR").Create();
        CheckOwnership(gaff.Struck.Hoop);
        CheckCloth(gaff, gaff.Sail);
        if (
            gaff.Sail.Materials != null
            || gaff.CanvasUV != null
            || gaff.ReefLines != null
            || gaff.ReefPoses[0].Vertices.Length == 0
        )
            throw new Exception(
                "Gaff reef construction and playback data must have different lifetimes."
            );

        var sprit = BakeParity.Spritsail("D").Create();
        CheckCloth(sprit, sprit.Sail, MeshUsage.AnimatedClothWithoutUV);
        sprit.Sprit.Finish(usage: MeshUsage.RenderWithFittingVertices);
        sprit.Spar.Finish(usage: MeshUsage.RenderOnly);
        if (
            sprit.Sprit.Vertices.Length == 0
            || sprit.Sprit.Normals != null
            || sprit.Spar.Vertices != null
            || !sprit.HasTopsail
        )
            throw new Exception("Spritsail fitting needs the sprit vertices and spar presence.");

        var spencer = new SpencerReader(
            resource: BakeParity.Configured("SpencerMkA", "asset", BakeKind.Spencer),
            struck: BakeParity.Configured("Spencer", "struckAsset", BakeKind.SpencerStruck)
        ).Create();
        CheckCloth(spencer, spencer.Sail);
        spencer.Struck.Sail.Finish(usage: MeshUsage.RenderOnly);
        new SpencerGeometry(data: spencer).Pose(deployment: .5f);

        var stay = BakeParity.Staysail("B").Create().FittingCopy();
        var first = FishermansStaysailMeshFitting.Fit(
            data: stay.FittingCopy(),
            width: 5,
            headSlope: 20
        );
        var second = FishermansStaysailMeshFitting.Fit(
            data: stay.FittingCopy(),
            width: 7,
            headSlope: 30
        );
        if (
            ReferenceEquals(first.Vertices, second.Vertices)
            || first.Animation != second.Animation
            || stay.Triangles != null
            || stay.UV != null
        )
            throw new Exception(
                "Staysail fitting must isolate mutable vertices and reuse animation."
            );

        var flying = BakeParity.FlyingSail().Create();
        var runtime = flying.AnimationOnly();
        if (
            runtime.Animation != flying.Animation
            || runtime.Vertices != null
            || runtime.Triangles != null
            || runtime.UV != null
        )
            throw new Exception("Flying sail retained construction geometry.");
        Console.WriteLine(
            "PASS: shared mesh rollback, teardown and runtime geometry across all five families."
        );
    }

    private static void CheckCloth(
        ISailBake bake,
        SailMeshPart part,
        MeshUsage usage = MeshUsage.AnimatedCloth
    )
    {
        part.Finish(usage: default);
        if (part.Normals == null)
            throw new Exception("Unspecified mesh use must preserve readability.");
        bake.Finish();
        part.Finish(usage: usage);
        part.ReleaseMaterials();
        if (
            part.Normals != null
            || part.Vertices.Length == 0
            || part.SubmeshTriangles[0].Length == 0
            || (part.UV != null) != (usage == MeshUsage.AnimatedCloth)
        )
            throw new Exception("Cloth lost runtime geometry.");
    }

    private static void CheckOwnership(SailMeshPart hoop)
    {
        var destroyed = new List<object>();
        using var directory = new MeshSet<object>(destroy: destroyed.Add);
        using var first = new MeshSet<object>(destroy: destroyed.Add);
        var mesh = new object();
        object Build()
        {
            first.Own(mesh: mesh);
            return mesh;
        }
        object Duplicate() => throw new Exception("Shared hoop was rebuilt.");
        first.GetOrCreate(key: hoop.Key, directory: directory, create: Build);
        first.GetOrCreate(key: hoop.Key, directory: directory, create: Duplicate);
        first.TransferTo(directory: directory);
        first.Dispose();
        hoop.Finish(usage: MeshUsage.RenderOnly);
        var next = BakeParity.Gaff("B").Create().Struck.Hoop;
        if (
            next.Vertices != null
            || next.Normals != null
            || next.UV != null
            || next.SubmeshTriangles != null
        )
            throw new Exception("Shared part retained construction arrays.");
        using var failed = new MeshSet<object>(destroy: destroyed.Add);
        var extra = new object();
        failed.Own(mesh: extra);
        if (failed.GetOrCreate(key: next.Key, directory: directory, create: Duplicate) != mesh)
            throw new Exception("Later cut lost the shared mesh.");
        failed.Dispose();
        failed.Dispose();
        if (!destroyed.SequenceEqual(new[] { extra }))
            throw new Exception("Rollback must destroy only the failed cut's meshes.");
        directory.Dispose();
        directory.Dispose();
        if (!destroyed.SequenceEqual(new[] { extra, mesh }))
            throw new Exception("Directory teardown must release each mesh once.");
        hoop.Key.Resource.ClearShared();
        var rebuilt = BakeParity.Gaff("AR").Create().Struck.Hoop;
        if (rebuilt.Key != hoop.Key || rebuilt.Vertices.Length == 0)
            throw new Exception("A new directory cannot reconstruct its own mesh.");
    }
}
