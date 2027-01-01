using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.FishermansStay;
using MoreSailwindSails.FishermansStay.Configuration.Boats;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansStay;

// Exercises attachment fitting using synthetic meshes; no proprietary game geometry is stored here.
internal static class DonorMeshChecks
{
    internal static void Run()
    {
        var points = new List<Vector3>();
        var triangles = new List<int>();
        Tube(points, triangles, -10, 0, 0.04f, 0.04f);
        int ropeEnd = points.Count;
        Ring(points, triangles, -10);
        int foreEnd = points.Count;
        Ring(points, triangles, 0);
        int used = points.Count;
        points.Add(new Vector3(900, 800, 700));
        var originalPoints = points.ToArray();
        var originalTriangles = triangles.ToArray();
        foreach (bool reverse in new[] { false, true })
        {
            var input = reverse ? points.AsEnumerable().Reverse().ToArray() : points.ToArray();
            var indices = triangles.Select(i => reverse ? points.Count - 1 - i : i).ToArray();
            var regions = FishermansStayMeshRegions.Partition(vertices: input, triangles: indices);
            for (int i = 0; i < points.Count; i++)
            {
                int original = reverse ? points.Count - 1 - i : i;
                int expected =
                    original < ropeEnd ? 0
                    : original < foreEnd ? 1
                    : original < used ? 2
                    : -1;
                Check(
                    regions[i] == expected,
                    "Combined mesh extraction lost a rope/collar region or included unused vertices."
                );
            }
            // Independent submeshes must retain their original vertex/channel indices and winding.
            var selected = Enumerable
                .Range(0, 3)
                .SelectMany(region =>
                    FishermansStayMeshRegions.Select(
                        triangles: indices,
                        regions: regions,
                        region: region
                    )
                )
                .ToArray();
            Check(
                selected.SequenceEqual(indices),
                "Region selection changed winding or original channel association."
            );
            Check(
                FishermansStayMeshRegions
                    .Select(triangles: Array.Empty<int>(), regions: regions, region: 1)
                    .Length == 0,
                "Empty material submesh rejected."
            );
        }
        Check(
            points.SequenceEqual(originalPoints) && triangles.SequenceEqual(originalTriangles),
            "Donor arrays were modified."
        );
        var ring = points.Skip(ropeEnd).Take(foreEnd - ropeEnd).ToArray();
        var sanbuq = SanbuqStays
            .Definition.Stays.SelectMany(group => group.Variants)
            .Single(stay => stay.MountIndex == 140);
        var seat = FishermansStayGeometry.CollarCenter(
            point: sanbuq.ForePoint,
            offset: sanbuq.ForeCollarOffset,
            axis: Vector3.forward,
            halfHeight: 0.12f
        );
        Check(
            (seat - new Vector3(0, 0, sanbuq.ForePoint.z)).magnitude < 0.00001f,
            "A taller Sanbuq coil must stay centered at the rope attachment."
        );
        var tip = FishermansStayGeometry.CollarCenter(
            point: Vector3.up,
            offset: Vector3.down * 0.05f,
            axis: Vector3.up,
            halfHeight: 0.12f
        );
        Check(
            Math.Abs(tip.y + 0.12f - 1) < 0.00001f,
            "A taller masthead coil must stay below the tip."
        );
        foreach (float scale in new[] { 0.5f, 1f, 3f })
        foreach (bool raked in new[] { false, true })
        {
            var shifted = ring.Select(p =>
                    Rotate((p + new Vector3(0, 0, 10)) * scale, raked) + new Vector3(4, -7, 12)
                )
                .ToArray();
            var frame = new FishermansStayCollarFrame(points: shifted);
            var axis = Rotate(Vector3.forward, raked);
            Check(
                Math.Abs(Vector3.Dot(frame.Axis, axis)) > 0.9999f,
                "Collar plane did not follow the raked donor."
            );
            Check(
                (frame.Center - new Vector3(4, -7, 12)).magnitude < 0.0001f,
                "Collar opening is not centered."
            );
            Check(
                Math.Abs(frame.InnerRadius - 0.18f * scale) < 0.0001f,
                "Collar opening changed with its donor pose."
            );
            Check(
                Math.Abs(frame.HalfHeight - 0.04f * scale) < 0.0001f,
                "Collar height changed with its donor pose."
            );
            foreach (
                float radius in new[] { 0.09f, sanbuq.ForeCollarRadius, sanbuq.AftCollarRadius }
            )
            {
                var fit = FishermansStayGeometry.CollarScale(radius: radius, frame: frame);
                Check(
                    Math.Abs(fit.x * frame.InnerRadius - radius) < 0.0001f
                        && fit.y == fit.x
                        && fit.z == fit.x,
                    "Fitting the coil to a mast must preserve the proportions of each rope turn."
                );
            }
            foreach (var point in shifted)
            {
                var local = frame.Point(point: point);
                var restored =
                    frame.Center
                    + frame.Right * local.x
                    + frame.Up * local.y
                    + frame.Axis * local.z;
                Check(
                    (restored - point).magnitude < 0.0001f,
                    "Canonical collar conversion distorted the native shape."
                );
            }
        }
        Check(
            FishermansStayMeshRegions.Partition(
                vertices: points.Take(ropeEnd).ToArray(),
                triangles: triangles.Take(ropeEnd).ToArray()
            ) == null,
            "A standalone rope must stay intact."
        );
        Console.WriteLine(
            "PASS: donor rope and collar separation, seams, winding, raked openings and shaft fit."
        );
    }

    private static Vector3 Rotate(Vector3 p, bool raked) =>
        raked ? new Vector3(p.x * 0.8f + p.z * 0.6f, p.y, -p.x * 0.6f + p.z * 0.8f) : p;

    private static void Triangle(
        List<Vector3> points,
        List<int> triangles,
        Vector3 a,
        Vector3 b,
        Vector3 c
    )
    {
        // Deliberately split every triangle's vertices, like the native hard-normal seams.
        foreach (var point in new[] { a, b, c })
        {
            triangles.Add(points.Count);
            points.Add(point);
        }
    }

    private static Vector3 Polar(int angle, float radius, float z)
    {
        double radians = angle * Math.PI / 4;
        return new Vector3((float)Math.Cos(radians) * radius, (float)Math.Sin(radians) * radius, z);
    }

    private static void Tube(
        List<Vector3> points,
        List<int> triangles,
        float low,
        float high,
        float bottomRadius,
        float topRadius
    )
    {
        for (int i = 0; i < 8; i++)
        {
            var a = Polar(i, bottomRadius, low);
            var b = Polar(i + 1, bottomRadius, low);
            var c = Polar(i, topRadius, high);
            var d = Polar(i + 1, topRadius, high);
            Triangle(points, triangles, a, b, c);
            Triangle(points, triangles, b, d, c);
        }
    }

    private static void Ring(List<Vector3> points, List<int> triangles, float height)
    {
        for (int i = 0; i < 8; i++)
        for (int side = 0; side < 4; side++)
        {
            Vector3 Point(int angle, int corner) =>
                Polar(
                    angle,
                    corner % 4 < 2 ? 0.18f : 0.22f,
                    height + (corner % 4 == 0 || corner % 4 == 3 ? -0.04f : 0.04f)
                );
            var a = Point(i, side);
            var b = Point(i + 1, side);
            var c = Point(i, side + 1);
            var d = Point(i + 1, side + 1);
            Triangle(points, triangles, a, b, c);
            Triangle(points, triangles, b, d, c);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
