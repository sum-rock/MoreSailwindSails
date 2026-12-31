// Checks the swivel-relative fitting and reef stroke against the embedded Mk.A bake.
using System;
using System.Linq;
using MoreSailwindSails.Sails.Spencer;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Tests.GeometryChecks;

internal static class SpencerChecks
{
    internal static void Run()
    {
        var data = new SpencerReader(
            resource: Utils.BakeParity.Configured("SpencerMkA", "asset", BakeKind.Spencer),
            struck: Utils.BakeParity.Configured("Spencer", "struckAsset", BakeKind.SpencerStruck)
        ).Create();
        var geometry = new SpencerGeometry(data: data);
        float scale = SpencerGeometry.BaseScale(data: data, height: 8.8f);
        if (
            Math.Abs((data.Deck.BoundsMin.y - data.DeckDrop) * scale + 8.8f) > .001f
            || data.PeakCollar.BoundsMax.y <= 0
            || data.SupportHeight < data.Gaff.BoundsMax.y
            || data.SupportWidths.Length != data.Supports.Length
            || data.SupportWidths.Any(w => !(w > 0))
            || data.Pivot <= data.Radius
            || SpencerGeometry.Area(data.Sail) < 80
        )
            throw new Exception("Invalid Spencer fitting");
        CheckRoll(data, geometry);
        CheckJackstay(data);
        CheckTackle(data);
        CheckSplices(data);
        CheckFinishes(data);
        CheckCollars(data, scale);
        float previous = 1,
            clew = float.MinValue;
        for (int i = 0; i <= 100; i++)
        {
            geometry.Pose(deployment: 1 - i / 100f);
            var sheet = geometry.Vertices[SpencerGeometry.Clew];
            if (
                !float.IsFinite(geometry.AreaFraction)
                || geometry.AreaFraction > previous + .0001f
                || sheet.y <= clew
                || Math.Abs(geometry.Vertices[0].y - data.Sail.Vertices[0].y) > .001f
            )
                throw new Exception(
                    $"Invalid Spencer reef at {i}%: {geometry.AreaFraction} after {previous}"
                );
            previous = geometry.AreaFraction;
            clew = sheet.y;
            foreach (
                int index in new[]
                {
                    SpencerGeometry.Throat,
                    SpencerGeometry.Peak,
                    SpencerGeometry.Tack,
                    SpencerGeometry.Clew,
                    51,
                }
            )
            {
                var visual = geometry.VisualVertex(
                    index: index,
                    deployment: 1 - i / 100f,
                    side: -1,
                    flutter: .25f
                );
                if ((visual - geometry.Vertices[index]).magnitude > .0001f)
                    throw new Exception("Spencer flutter moved a tied vertex");
            }
            if (i % 50 == 0)
            {
                int pose = i / 50;
                if (
                    (
                        geometry.Vertices[SpencerGeometry.Clew]
                        - (pose == 2 ? data.Struck.Pose : data.Poses[pose]).Vertices[
                            SpencerGeometry.Clew
                        ]
                    ).magnitude > .001f
                    || (pose < 2 && (geometry.WindCenter - data.Wind[pose]).magnitude > .001f)
                )
                    throw new Exception("Spencer pose mismatch");
                for (int h = 0; h < 8; h++)
                    if (
                        (geometry.Hanks[h] - geometry.Vertices[(2 * h + 1) * 17]).y
                        is > .001f
                            or < -.001f
                    )
                        throw new Exception($"Spencer hank {h} detached at {i}%");
                if (
                    i == 0 && previous != 1
                    || i == 50 && (previous <= 0 || previous >= 1)
                    || i == 100 && previous != 0
                )
                    throw new Exception("Spencer reef force endpoints");
            }
        }
        Console.WriteLine(
            "PASS: Spencer canvas, hardware palette, tapered collars, deck jackstay, fitted height, supported gaff, reef poses, sliding hanks, wind center and projected area."
        );
    }

    private static void CheckRoll(SpencerAssetData data, SpencerGeometry geometry)
    {
        geometry.Pose(deployment: 0);
        var roll = data.Struck.Sail;
        var throat = data.Sail.Vertices[SpencerGeometry.Throat];
        var peak = data.Sail.Vertices[SpencerGeometry.Peak];
        float Drop(Vector3 point) =>
            throat.y + (peak.y - throat.y) * (point.z - throat.z) / (peak.z - throat.z) - point.y;
        foreach (var point in roll.Vertices.Concat(geometry.Vertices))
            if (Math.Abs(point.x) > .42f || Drop(point) is < -.01f or > .85f)
                throw new Exception("Struck Spencer must gather tightly under the raised gaff.");
        if (
            roll.BoundsMax.x - roll.BoundsMin.x < .4f
            || geometry.Hanks[0].y - geometry.Hanks[7].y > .4f
            || roll.UV.Any(uv => !float.IsFinite(uv.x) || !float.IsFinite(uv.y))
        )
            throw new Exception("Invalid Spencer roll, canvas layout or hank spacing.");
        foreach (
            int corner in new[]
            {
                SpencerGeometry.Throat,
                SpencerGeometry.Peak,
                SpencerGeometry.Tack,
                SpencerGeometry.Clew,
            }
        )
            if (!roll.Vertices.Any(v => (v - geometry.Vertices[corner]).magnitude < .001f))
                throw new Exception("Spencer roll misses a corner of the reef target.");
        foreach (var point in geometry.Vertices)
            if (!roll.Vertices.Any(v => (v - point).magnitude < .12f))
                throw new Exception("Spencer reef target leaves the roll.");
    }

    private static void CheckSplices(SpencerAssetData data)
    {
        var eye = data.Splice;
        if (
            !eye.Materials.Contains(SpencerMaterial.Metal)
            || !eye.Materials.Contains(SpencerMaterial.Rope)
            || eye.BoundsMin.y >= 0
            || eye.BoundsMax.y < data.SpliceLength
            || eye.BoundsMax.y - data.SpliceLength > .01f
        )
            throw new Exception("Peak support needs a thimble, rope bight and overlapping tail.");
        foreach (var pin in data.Supports)
        {
            if (
                !data.Gaff.Vertices.Any(v => v.x > .04f && (v - pin).magnitude < .08f)
                || !data.Gaff.Vertices.Any(v => v.x < -.04f && (v - pin).magnitude < .08f)
            )
                throw new Exception("Missing clevis cheek at the peak support.");
            foreach (float side in new[] { -1f, 0f, 1f })
            foreach (float width in new[] { .2f, 1f, 3f })
            {
                var lead = new Vector3(side, data.SupportHeight, side * .6f / width);
                var direction = SpencerGeometry.SpliceDirection(pin: pin, lead: lead);
                var projected = lead - pin;
                projected.x = 0;
                if (
                    direction.x != 0
                    || Vector3.Dot(direction, projected.normalized) < .9999f
                    || direction.y <= 0
                )
                    throw new Exception("Splice must pivot on the pin toward its mast lead.");
            }
        }
    }

    private static void CheckTackle(SpencerAssetData data)
    {
        if (
            !data.Block.Materials.Contains(SpencerMaterial.Ash)
            || !data.Block.Materials.Contains(SpencerMaterial.Metal)
            || !data.Block.Materials.Contains(SpencerMaterial.Rope)
            || !data.ClewRing.Materials.Contains(SpencerMaterial.Metal)
            || data.BlockCenter.x - data.Block.BoundsMax.x <= data.Reef.x
        )
            throw new Exception(
                "Spencer requires stropped blocks clear of the spar and a lined clew."
            );
        var geometry = new SpencerGeometry(data: data);
        var points = new Vector3[SpencerSheave.PointCount];
        foreach (float side in new[] { -1f, 1f })
        foreach (float width in new[] { .2f, 1f, 3f })
            for (int i = 0; i <= 20; i++)
            {
                geometry.Pose(deployment: i / 20f);
                var size = new Vector3(width, 1, width);
                var mast = new Vector3(side * .25f, 4, -.15f);
                var gaff = Vector3.Scale(a: size, b: data.BlockCenter);
                var clew = Vector3.Scale(a: size, b: geometry.Vertices[SpencerGeometry.Clew]);
                var winch = new Vector3(side * 1.5f, -10, 1);
                float radius = (data.SheaveRadius + .012f) * Math.Min(width, 1);
                var blocks = SpencerSheave.Route(
                    points: points,
                    winch: winch,
                    mast: mast,
                    gaff: gaff,
                    clew: clew,
                    radius: radius
                );
                if (points[0] != winch || points[points.Length - 1] != clew)
                    throw new Exception("Spencer halyard lost an endpoint.");
                CheckBlock(start: 1, center: mast, block: blocks.mast);
                CheckBlock(start: 1 + SpencerSheave.Samples, center: gaff, block: blocks.gaff);

                void CheckBlock(int start, Vector3 center, SpencerSheave block)
                {
                    var axle = Vector3.Cross(lhs: block.Up, rhs: block.Forward);
                    int end = start + SpencerSheave.Samples - 1;
                    for (int j = start; j <= end; j++)
                    {
                        var delta = points[j] - center;
                        if (
                            !float.IsFinite(delta.magnitude)
                            || Math.Abs(delta.magnitude - radius) > 1e-5f
                            || Math.Abs(Vector3.Dot(delta, axle)) > 1e-5f
                        )
                            throw new Exception("Halyard left the sheave groove.");
                    }
                    foreach (int j in new[] { start, end })
                    {
                        var lead = (points[j == start ? j - 1 : j + 1] - points[j]).normalized;
                        if (
                            Math.Abs(Vector3.Dot((points[j] - center).normalized, lead)) > .001f
                            || Math.Abs(Vector3.Dot(axle, lead)) > .001f
                        )
                            throw new Exception(
                                "Halyard must approach both sheaves tangentially between the cheeks."
                            );
                    }
                }
            }
        Console.WriteLine(
            "PASS: Spencer block cheeks, sheave contacts and clew lead across both tacks and full reef travel."
        );
    }

    private static void CheckJackstay(SpencerAssetData data)
    {
        var swivel = new Vector3(0, 0, -data.Pivot);
        var deck = swivel - Vector3.up * data.DeckDrop;
        var rest = SpencerGeometry.JackstayFit(
            data: data,
            swivel: swivel,
            deck: deck,
            verticalScale: 1,
            baseScale: 1
        );
        if (
            Math.Abs((rest.head - rest.foot).magnitude - data.Jackstay.BoundsMax.y) > .0001f
            || Math.Abs(rest.hardwareScale - 1) > .0001f
            || data.Deck.BoundsMin.y >= 0
            || data.Deck.BoundsMax.y < data.LineFoot
        )
            throw new Exception("Jackstay must match the authored deck bolt and strop.");
        foreach (float scale in new[] { .2f, 1f, 2f })
        foreach (float lift in new[] { 0f, 6f })
        {
            var anchor = new Vector3(.12f, -data.DeckDrop * scale - lift, -.55f);
            var fit = SpencerGeometry.JackstayFit(
                data: data,
                swivel: swivel,
                deck: anchor,
                verticalScale: scale,
                baseScale: 1
            );
            if (
                (fit.head - swivel - (rest.head - swivel) * scale).magnitude > .0001f
                || (fit.hank - swivel - (rest.hank - swivel) * scale).magnitude > .0001f
                || (fit.foot - Vector3.up * (data.LineFoot * fit.hardwareScale) - anchor).magnitude
                    > .0001f
                || fit.hardwareScale <= 0
                || fit.hardwareScale > 1
                || fit.foot.y >= fit.hank.y
                || (lift > 0 && fit.hardwareScale != 1)
            )
                throw new Exception(
                    "Offset deck fitting moved the hanks or stretched the deadeyes."
                );
        }
    }

    private static void CheckFinishes(SpencerAssetData data)
    {
        if (
            data.Canvas.Length != data.Sail.Vertices.Length
            || data.Panel.Doubler <= data.Panel.Cringle
            || data.Panel.Cringle <= 0
            || data.Panel.Seam <= 0
            || data.Panel.Darkening.x <= 0
            || data.Canvas.Any(p => !float.IsFinite(p.x) || !float.IsFinite(p.y) || p.y < 0)
            || data.Canvas[SpencerGeometry.Clew].x < 2
            || data.Sail.UV[SpencerGeometry.Clew].x != 1
        )
            throw new Exception("Spencer needs independent canvas and flutter coordinates.");
        foreach (
            int corner in new[]
            {
                SpencerGeometry.Throat,
                SpencerGeometry.Tack,
                SpencerGeometry.Peak,
                SpencerGeometry.Clew,
            }
        )
            if (data.Canvas[corner].y != 0)
                throw new Exception("Missing reinforced Spencer corner.");
        var finishes = data.Palette.ToDictionary(f => f.Material);
        foreach (
            var part in new[]
            {
                data.Gaff,
                data.Block,
                data.Splice,
                data.ClewRing,
                data.TackRing,
                data.Standing,
                data.Deck,
                data.Jackstay,
                data.Collars,
                data.Bracket,
                data.PeakCollar,
                data.Hank,
                data.Struck.Ties,
            }
        )
        foreach (var material in part.Materials)
            if (!finishes.ContainsKey(material))
                throw new Exception($"Missing Spencer finish for {material}.");
        if (
            finishes[SpencerMaterial.Metal].Metallic <= 0
            || finishes[SpencerMaterial.DarkWood].Metallic != 0
            || finishes[SpencerMaterial.Rope].Metallic != 0
        )
            throw new Exception("Invalid Spencer hardware finish.");
    }

    private static void CheckCollars(SpencerAssetData data, float scale)
    {
        // A tapered shaft edge running from radius .24 at -2 to .12 at +10.
        var vertices = new[]
        {
            new Vector3(.24f, -2, 0),
            new Vector3(.12f, 10, 0),
            new Vector3(0, -2, .24f),
        };
        var triangles = new[] { 0, 1, 2 };
        float Sample(float height) =>
            MastFittingGeometry.MastRadius(
                vertices: vertices,
                triangles: triangles,
                matrix: Matrix4x4.identity,
                center: Vector3.up * height,
                axis: Vector3.up
            );
        foreach (float vertical in new[] { scale * .5f, scale, scale * 1.5f })
        {
            var seats = SpencerGeometry.CollarRadii(
                data: data,
                verticalScale: vertical,
                sample: Sample
            );
            if (
                Math.Abs(seats.truss - .22f) > 1e-5f
                || Math.Abs(seats.bracket - (.22f + .0029f * vertical)) > 1e-5f
                || Math.Abs(seats.peak - (.22f - data.SupportHeight * vertical * .01f)) > 1e-5f
            )
                throw new Exception("Spencer must measure each collar at its own fitted height.");
            foreach (
                var (part, radius) in new[]
                {
                    (data.Collars, seats.truss),
                    (data.Bracket, seats.bracket),
                    (data.PeakCollar, seats.peak),
                }
            )
            {
                var fit = SpencerGeometry.CollarScale(
                    radius: radius,
                    reference: data.Radius,
                    verticalScale: vertical
                );
                float inner = part.Vertices.Min(p =>
                    new Vector3(p.x * fit.x, 0, p.z * fit.z).magnitude
                );
                if (inner < radius || inner > radius + .003f || fit.y != vertical)
                    throw new Exception("Spencer collar must clear and closely follow the shaft.");
            }
        }
    }
}
