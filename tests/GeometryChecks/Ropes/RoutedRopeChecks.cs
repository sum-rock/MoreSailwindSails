using System;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks.Ropes;

// Verifies rope volume, lighting normals and topology independently of Unity rendering.
internal static class RoutedRopeChecks
{
    internal static void Run()
    {
        CheckLuffTie();
        CheckLocalRoute();
        CheckRoute(
            points: new[]
            {
                Vector3.zero,
                Vector3.right * 2,
                new Vector3(3, 1, 1),
                new Vector3(2, 3, -1),
                new Vector3(0, 2, 0),
            },
            diameter: 0.028f,
            closed: true
        );
        foreach (
            var axis in new[] { Vector3.up, Vector3.forward, new Vector3(2, -3, 4).normalized }
        )
        foreach (float diameter in new[] { 0.02f, 0.05f, 0.075f })
            CheckRoute(points: new[] { Vector3.zero, axis * 2, axis * 4 }, diameter: diameter);

        var coil = Enumerable
            .Range(start: 0, count: 97)
            .Select(i => new Vector3(
                x: 0.4f * Mathf.Cos(f: i * 6 * Mathf.PI / 96),
                y: i * 0.003f,
                z: 0.4f * Mathf.Sin(f: i * 6 * Mathf.PI / 96)
            ))
            .ToArray();
        CheckRoute(points: coil, diameter: 0.06f);
        CheckRoute(
            points: new[] { Vector3.zero, Vector3.up * 4, new Vector3(3, 2, 1) },
            diameter: 0.05f
        );

        // Repeated nodes and exact reversals must remain finite, with a round cross-section.
        CheckRoute(
            points: new[] { Vector3.zero, Vector3.zero, Vector3.up, Vector3.up, Vector3.zero },
            diameter: 0.05f,
            checkFaces: false
        );
        foreach (
            var points in new[]
            {
                Array.Empty<Vector3>(),
                new[] { Vector3.zero },
                new[] { Vector3.one, Vector3.one },
                new[] { Vector3.zero, new Vector3(float.NaN, 0, 0) },
                new[] { Vector3.zero, new Vector3(0, float.PositiveInfinity, 0) },
            }
        )
            Require(
                value: !Pose(points: points, diameter: 0.05f),
                message: "Invalid/collapsed route must be hidden."
            );
        foreach (float diameter in new[] { 0, -1, float.NaN, float.PositiveInfinity })
            Require(
                value: !Pose(points: new[] { Vector3.zero, Vector3.one }, diameter: diameter),
                message: "Invalid width must be hidden."
            );
        Console.WriteLine(
            "PASS: round rope diameters, outward triangle winding, unit normals, coils, bends, translation, repeated/reversed nodes and invalid routes; rendering remains an in-game check."
        );
    }

    private static void CheckLocalRoute()
    {
        var route = new LocalRopeRoute(count: 3, closed: true) { Visible = true };
        route.SetPosition(index: 1, position: Vector3.right);
        route.SetPosition(index: 2, position: Vector3.up);
        Require(
            value: route.Refresh(useTubes: true, width: 0.02f) && !route.TubeCurrent,
            message: "First display must build the tube."
        );
        route.TubeCurrent = true;
        for (int frame = 0; frame < 600; frame++)
        {
            route.SetPosition(index: 1, position: Vector3.right);
            Require(
                value: !route.Refresh(useTubes: true, width: 0.02f),
                message: "Unchanged local route requested another upload."
            );
        }
        Require(
            value: route.Refresh(useTubes: false, width: 0.02f)
                && route.Refresh(useTubes: true, width: 0.02f)
                && route.TubeCurrent,
            message: "A graphics toggle must reuse a current mesh."
        );
        route.Visible = false;
        Require(
            value: route.Refresh(useTubes: true, width: 0.02f)
                && !route.Refresh(useTubes: true, width: 0.02f),
            message: "Hide only once."
        );
        route.Visible = true;
        Require(
            value: route.Refresh(useTubes: true, width: 0.02f) && route.TubeCurrent,
            message: "A hidden mesh should be reusable."
        );
        route.Hide();
        Require(
            value: route.Refresh(useTubes: true, width: 0.02f) && route.TubeCurrent,
            message: "Restore the visual after disable."
        );
        Require(
            value: route.Refresh(useTubes: true, width: 0.03f) && !route.TubeCurrent,
            message: "Resizing must invalidate the tube."
        );
        route.TubeCurrent = true;
        route.SetPosition(index: 1, position: Vector3.forward);
        Require(
            value: route.Refresh(useTubes: false, width: 0.03f)
                && route.Refresh(useTubes: true, width: 0.03f)
                && !route.TubeCurrent,
            message: "Do not reuse a stale tube after flat-line motion."
        );
        Console.WriteLine(
            "PASS: 600 unchanged local rope frames without refresh, live mode switches, hiding, resizing and movement."
        );
    }

    private static void CheckLuffTie()
    {
        var tie = new LuffTie();
        foreach (
            var corner in new[]
            {
                Vector3.zero,
                new Vector3(0, 2, -0.18f),
                new Vector3(0, 3, -0.18f),
                new Vector3(0, 3, -0.3f),
            }
        )
        {
            Require(
                value: tie.Update(corner: corner) && !tie.Update(corner: corner),
                message: "Only a changed luff attachment should rebuild its loop."
            );
            var points = tie.Points;
            Require(
                value: points.Length == 19
                    && points[0].Equals(corner)
                    && points[18].Equals(corner)
                    && points[1].Equals(points[17]),
                message: "The mast loop must close and return to the sail."
            );
            for (int i = 1; i <= 16; i++)
            {
                var midpoint = (points[i] + points[i + 1]) * 0.5f;
                midpoint.y = 0;
                Require(
                    value: points[i].y == corner.y
                        && Math.Abs(midpoint.magnitude - Math.Max(0.01f, -corner.z)) < 1e-6f,
                    message: "The luff tie must slide at the corner height and circumscribe the mast."
                );
            }
            CheckRoute(points: points, diameter: 0.02f, checkFaces: false);
        }

        var motion = Matrix4x4.identity;
        motion.m00 = motion.m22 = 0;
        motion.m02 = 1;
        motion.m20 = -1;
        motion.m03 = 2000;
        Require(
            value: LuffTie.IsRigid(motion: motion),
            message: "Boat rotation and translation should reuse the tube."
        );
        motion.m20 = 1;
        Require(
            value: !LuffTie.IsRigid(motion: motion),
            message: "Mirroring must invalidate winding."
        );
        motion.m20 = -2;
        Require(
            value: !LuffTie.IsRigid(motion: motion),
            message: "Scaling must invalidate rope diameter."
        );
        motion.m20 = -1;
        motion.m01 = 0.2f;
        Require(
            value: !LuffTie.IsRigid(motion: motion),
            message: "Shear must invalidate rope diameter."
        );
    }

    private static bool Pose(Vector3[] points, float diameter) =>
        RoutedRopeGeometry.Pose(
            points: points,
            diameter: diameter,
            vertices: new Vector3[points.Length * RoutedRopeGeometry.Sides],
            normals: new Vector3[points.Length * RoutedRopeGeometry.Sides]
        );

    private static void CheckRoute(
        Vector3[] points,
        float diameter,
        bool checkFaces = true,
        bool closed = false
    )
    {
        int sides = RoutedRopeGeometry.Sides;
        var vertices = new Vector3[points.Length * sides];
        var normals = new Vector3[vertices.Length];
        Require(
            value: RoutedRopeGeometry.Pose(
                points: points,
                diameter: diameter,
                closed: closed,
                vertices: vertices,
                normals: normals
            ),
            message: "Valid route was hidden."
        );
        for (int ring = 0; ring < points.Length; ring++)
        {
            var center = points[ring] - points[0];
            var average = Vector3.zero;
            for (int side = 0; side < sides; side++)
            {
                int index = ring * sides + side;
                var radial = vertices[index] - center;
                Require(
                    value: Math.Abs(radial.magnitude - diameter / 2) < 1e-5f,
                    message: "Rope lost its circular diameter."
                );
                Require(
                    value: Math.Abs(normals[index].magnitude - 1) < 1e-5f
                        && Vector3.Dot(lhs: radial.normalized, rhs: normals[index]) > 0.999f,
                    message: "Rope lighting normal is invalid."
                );
                average += vertices[index] / sides;
            }
            Require(
                value: (average - center).magnitude < 1e-5f,
                message: "Rope moved off its authored route."
            );
        }
        var triangles = RoutedRopeGeometry.Triangles(count: points.Length, closed: closed);
        Require(
            value: triangles.Length == (closed ? points.Length : points.Length - 1) * sides * 6,
            message: "Rope segment topology changed."
        );
        if (closed)
        {
            int last = vertices.Length - sides;
            var seam = triangles.Skip(triangles.Length - sides * 6).Distinct().ToArray();
            Require(
                value: seam.Length == sides * 2 && seam.All(i => i < sides || i >= last),
                message: "A closed rope must connect every last-ring vertex to the first ring."
            );
        }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i],
                b = triangles[i + 1],
                c = triangles[i + 2];
            Require(
                value: new[] { a, b, c }.All(index => index >= 0 && index < vertices.Length),
                message: "Rope triangle escaped its vertices."
            );
            if (checkFaces)
                Require(
                    value: Vector3.Dot(
                        lhs: Vector3.Cross(
                            lhs: vertices[b] - vertices[a],
                            rhs: vertices[c] - vertices[a]
                        ),
                        rhs: normals[a] + normals[b] + normals[c]
                    ) > 0,
                    message: "Rope triangle is inside out or collapsed."
                );
        }
        var translated = new Vector3[vertices.Length];
        var shift = new Vector3(20, -10, 30);
        Require(
            value: RoutedRopeGeometry.Pose(
                points: points.Select(p => p + shift).ToArray(),
                diameter: diameter,
                closed: closed,
                vertices: translated,
                normals: new Vector3[vertices.Length]
            ),
            message: "Translated route was hidden."
        );
        for (int i = 0; i < vertices.Length; i++)
            Require(
                value: (vertices[i] - translated[i]).magnitude < 1e-5f,
                message: "Translation distorted rope geometry."
            );
    }

    private static void Require(bool value, string message)
    {
        if (!value)
            throw new Exception(message: message);
    }
}
