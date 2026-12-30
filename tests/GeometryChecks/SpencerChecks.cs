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
            BakedMeshResource.Load(asset: "SpencerMkABakedAsset", expected: BakeKind.Spencer)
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
        CheckJackstay(data);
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
                        - data.Poses[pose].Vertices[SpencerGeometry.Clew]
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
                data.Standing,
                data.Deck,
                data.Jackstay,
                data.Collars,
                data.Bracket,
                data.PeakCollar,
                data.Hank,
                data.Ties,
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
