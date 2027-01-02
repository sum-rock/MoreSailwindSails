// Exercises fitting groups and moving line anchors independently of Unity rendering.
using System;
using System.Linq;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.LooseFootedSpritsail;

internal static class FittingDetailChecks
{
    internal static void Run()
    {
        foreach (
            var data in new[]
            {
                Utils.BakeParity.Spritsail("A").Create(),
                Utils.BakeParity.Spritsail("B").Create(),
                Utils.BakeParity.Spritsail("C").Create(),
                Utils.BakeParity.Spritsail("D").Create(),
            }
        )
        {
            var stowed = data.Struck.Fittings;
            if (
                !stowed.Any(f => f.Kind == SpritsailMount.Bundle)
                || !stowed.Any(f => f.Kind == SpritsailMount.Rail)
            )
                throw new Exception("Struck fittings need gaskets and a stowed rail.");
            int brails = data.HasTopsail ? 4 : 3;
            var filtered = data.VisibleRoutes(showReefingRopes: false);
            if (
                data.VisibleRoutes(showReefingRopes: true) != data.Routes
                || filtered.Length != data.Routes.Length - brails
                || !filtered.SequenceEqual(data.Routes.Where(r => !r.Name.StartsWith("Brail")))
            )
                throw new Exception("Hiding brails must preserve all other spritsail routes.");
            if (
                data.Fittings.Count(f => f.IsBrailCringle) != brails
                || data.Fittings.Any(f => f.IsBrailCringle != f.Name.EndsWith("leech cringle"))
                || filtered.Any(r => r.Anchors.Any(i => i >= 0 && data.Fittings[i].IsBrailCringle))
            )
                throw new Exception(
                    "Only the brail leech cringles should disappear with the brails."
                );
            if (
                data.CanvasUV.Length != data.Sail.Vertices.Length
                || data.CanvasUV.Any(p => !(p.x > 0 && p.x < 1 && p.y > 0 && p.y < 1))
                || (
                    data.HasTopsail
                    && data.CanvasUV.Where(
                            (p, i) => (p.x > 608f / 1024) != (i >= data.TopsailVertexStart)
                        )
                        .Any()
                )
                || data.Routes.Count(r => r.Name.StartsWith("Brail")) != brails
                || data.Fittings.Count(f => f.Kind == SpritsailMount.Hoop) != brails + 3
                || data.Routes.Any(r => r.Topsail) != data.HasTopsail
            )
                throw new Exception("Incomplete panel layout, brails or hoops.");
            foreach (var f in data.Fittings.Concat(stowed))
            {
                var m = f.Mesh;
                if (
                    m.Vertices.Length == 0
                    || m.Vertices.Length != m.Normals.Length
                    || m.Materials.Length != m.SubmeshTriangles.Length
                    || m.Materials.Any(material => !data.Palette.Any(p => p.Material == material))
                    || m.SubmeshTriangles.Any(t =>
                        t.Length == 0
                        || t.Length % 3 != 0
                        || t.Any(i => i < 0 || i >= m.Vertices.Length)
                    )
                )
                    throw new Exception($"Invalid fitting mesh {f.Name}.");
            }
            var frames = data.Fittings.Select(f => f.Mesh.RestTransform).ToArray();
            var pose = LooseFootedSpritsailFittingGeometry.Pose(
                data: data,
                baseScale: 1,
                height: 1,
                width: 1,
                mastRadius: .3f
            );
            var cloth = new LooseFootedSpritsailClothGeometry(data: data, rest: pose);
            var visual = new Vector3[cloth.Vertices.Length];
            foreach (float set in new[] { 1f, .9f, .8f, .45f, .01f })
            foreach (float side in new[] { -1f, 1f })
            {
                cloth.Pose(deployment: set);
                for (int i = 0; i < visual.Length; i++)
                    visual[i] = cloth.VisualVertex(
                        index: i,
                        flutter: new Vector4(.02f, .03f, .01f, .02f),
                        foldSide: side
                    );
                for (int i = 0; i < frames.Length; i++)
                {
                    var fitting = data.Fittings[i];
                    if (fitting.Kind == SpritsailMount.Sprit)
                        frames[i] = cloth.Sprit;
                    if (fitting.Kind == SpritsailMount.Yard && cloth.TopsailVisible)
                        frames[i] = cloth.SparPose(deployment: set);
                }
                foreach (var route in data.Routes)
                {
                    if (route.Topsail && !cloth.TopsailVisible)
                        continue;
                    if (
                        route.Points.Length != route.Anchors.Length
                        || route.Width <= 0
                        || route.Anchors.Any(a =>
                            a >= 0 && !cloth.TopsailVisible && data.Fittings[a].Topsail
                        )
                    )
                        throw new Exception($"Invalid active anchors for {route.Name}.");
                    var points = Enumerable
                        .Range(0, route.Points.Length)
                        .Select(i =>
                            route.Point(index: i, fittings: frames, cloth: visual, scale: 1)
                        )
                        .ToArray();
                    if (route.Name.StartsWith("Brail"))
                    {
                        int mid = (points.Length - 2) / 2;
                        if (
                            data.Fittings[route.Anchors[0]].Kind != SpritsailMount.Hoop
                            || data.Fittings[route.Anchors.Last()].Kind != SpritsailMount.Rail
                        )
                            throw new Exception(
                                "Brail must run between its hoop and belaying pin."
                            );
                        for (int i = 1; i < mid; i++)
                        {
                            int index = -route.Anchors[i] - 1;
                            if (
                                index < 0
                                || index >= visual.Length
                                || (
                                    points[i] + points[2 * mid - i] - visual[index] * 2
                                ).sqrMagnitude > 1e-8f
                            )
                                throw new Exception("Brail lost a rendered fold.");
                        }
                    }
                    int count = points.Length * RoutedRopeGeometry.Sides;
                    var vertices = new Vector3[count];
                    if (
                        !RoutedRopeGeometry.Pose(
                            points: points,
                            diameter: route.Width,
                            vertices: vertices,
                            normals: new Vector3[count],
                            closed: route.Closed
                        ) || vertices.Any(v => !float.IsFinite(v.sqrMagnitude))
                    )
                        throw new Exception($"Invalid rope mesh for {route.Name}.");
                }
            }
        }
        Console.WriteLine(
            "PASS: spritsail hardware, canvas, brails and purchases on both tacks through reefing."
        );
    }
}
