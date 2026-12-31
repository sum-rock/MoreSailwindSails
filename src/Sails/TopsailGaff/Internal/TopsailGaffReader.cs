// Reconstruct TopsailGaff parts and share only the immutable visuals of a cut.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffReader
    {
        private readonly BakedMeshResource resource;
        private readonly Lazy<TopsailGaffAssetData> shared;

        internal TopsailGaffReader(BakedMeshResource resource, BakedMeshResource struck)
        {
            this.resource = resource;
            shared = new Lazy<TopsailGaffAssetData>(() =>
                resource.Read(r => new TopsailGaffAssetData
                {
                    Struck = struck.ReadShared(reader => new TopsailGaffStruck(reader)),
                    Routes = Routes(r),
                    Palette = Palette(r),
                    Canvas = r.Text("Canvas"),
                })
            );
        }

        internal TopsailGaffAssetData Create() => resource.Read(Read);

        internal static TopsailGaffMeshPart Part(BakeReader r, string name)
        {
            var p = name + ".";
            var vertices = r.Vectors(p + "Vertices");
            var triangles = r.Submeshes<TopsailGaffMaterial>(p, vertices.Length, out var materials);
            return new TopsailGaffMeshPart
            {
                Vertices = vertices,
                Normals = r.Vectors(key: p + "Normals", count: vertices.Length),
                UV = r.UVs(key: p + "UV", count: vertices.Length),
                BoundsMin = r.Vector(p + "BoundsMin"),
                BoundsMax = r.Vector(p + "BoundsMax"),
                RestTransform = r.Matrix(p + "RestTransform"),
                Materials = materials,
                SubmeshTriangles = triangles,
            };
        }

        internal static TopsailGaffFinish[] Palette(BakeReader r) =>
            r.Records(
                name: "Palette",
                read: p => new TopsailGaffFinish
                {
                    Material = r.Label<TopsailGaffMaterial>(p + "name"),
                    Color = r.Vector(p + "color"),
                    Metallic = r.Float(p + "metallic"),
                    Smoothness = r.Float(p + "smoothness"),
                }
            );

        private static TopsailGaffWindCenter Wind(BakeReader r, string name) =>
            new TopsailGaffWindCenter
            {
                Position = r.Vector(name + ".Position"),
                Rotation = r.Rotation(name + ".Rotation"),
            };

        internal static TopsailGaffRoute[] Routes(BakeReader r) =>
            r.Records(
                name: "Routes",
                read: p =>
                {
                    var anchors = r.Text(p + "path");
                    return new TopsailGaffRoute
                    {
                        Name = r.Text(p + "name"),
                        Anchors = anchors,
                        Corner = r.Int(p + "corner"),
                        Width = r.Float(p + "width"),
                        Points = r.Vectors(key: p + "points", count: anchors.Length),
                    };
                }
            );

        private static TopsailGaffRingtailPose? Ringtail(BakeReader r, string p)
        {
            if (!r.Has(p + "ClubTransform"))
                return null;
            var halyard = r.Vectors(key: p + "Halyard", count: 2);
            var tie = r.Vectors(key: p + "ClewTie", count: 2);
            return new TopsailGaffRingtailPose
            {
                ClubTransform = r.Matrix(p + "ClubTransform"),
                BoomTransform = r.Matrix(p + "BoomTransform"),
                ClubTiesVisible = r.Flag(p + "ClubTiesVisible"),
                HalyardStart = halyard[0],
                HalyardEnd = halyard[1],
                ClewTieStart = tie[0],
                ClewTieEnd = tie[1],
            };
        }

        private TopsailGaffAssetData Read(BakeReader r)
        {
            var sail = Part(r: r, name: "Sail");
            int count = sail.Vertices.Length;
            var visuals = shared.Value;
            var data = new TopsailGaffAssetData
            {
                Sail = sail,
                Struck = visuals.Struck,
                Canvas = visuals.Canvas,
                Routes = visuals.Routes,
                Palette = visuals.Palette,
                WindCenter = Wind(r: r, name: "WindCenter"),
                Tack = r.Index(key: "Tack", length: count),
                Throat = r.Index(key: "Throat", length: count),
                Peak = r.Index(key: "Peak", length: count),
                Clew = r.Index(key: "Clew", length: count),
                Boom = Part(r: r, name: "Boom"),
                GaffSpar = Part(r: r, name: "GaffSpar"),
                BoomFittings = Part(r: r, name: "BoomFittings"),
                BoomJaws = Part(r: r, name: "BoomJaws"),
                GaffJaws = Part(r: r, name: "GaffJaws"),
                TopBlock = Part(r: r, name: "TopBlock"),
                SheetBlock = Part(r: r, name: "SheetBlock"),
                GaffLength = r.Float("GaffLength"),
                BoomLength = r.Float("BoomLength"),
                GaffJawReach = r.Float("GaffJawReach"),
                ReferenceMastRadius = r.Float("ReferenceMastRadius"),
                TopsailStrikeFraction = r.Float("TopsailStrikeFraction"),
                HalyardRoute = r.Vector("HalyardRoute"),
                HalyardTie = r.Vector("HalyardTie"),
                SheetLineAttachment = r.Vector("SheetLineAttachment"),

                CanvasUV = r.UVs(key: "CanvasUV", count: count),
                ReefAnchors = r.VertexIndices(key: "ReefAnchors", vertices: count),
                ReefLines = r.Records(
                    name: "ReefLines",
                    read: p =>
                    {
                        var samples = r.Floats(p + "samples");
                        r.Require(
                            samples.Length > 0 && samples.Length % 11 == 0,
                            p + "invalid reef samples"
                        );
                        return new TopsailGaffReefLine(
                            diameter: r.Float(p + "diameter"),
                            closed: r.Flag(p + "closed"),
                            samples: samples
                        );
                    }
                ),
                HoopVertices = r.VertexIndices(key: "HoopVertices", vertices: count),
                SheetPath = r.Vectors("SheetPath"),
                ReefFractions = r.Floats("ReefFractions"),
            };
            data.ReefPoses = r.Records(
                name: "ReefPoses",
                read: p => new TopsailGaffReefPose
                {
                    Vertices = r.Vectors(key: p + "Vertices", count: count),
                    GaffSparTransform = r.Matrix(p + "GaffSparTransform"),
                    Ringtail = Ringtail(r: r, p: p),
                },
                expected: data.ReefFractions.Length
            );
            if (r.Has("RingtailVertexStart"))
            {
                data.RingtailVertexStart = r.Index(key: "RingtailVertexStart", length: count);
                data.RingtailTriangleStart = r.Index(
                    key: "RingtailTriangleStart",
                    length: sail.SubmeshTriangles[0].Length
                );
                data.RingtailStrikeFraction = r.Float("RingtailStrikeFraction");
                data.WindCenterMainTop = Wind(r: r, name: "WindCenterMainTop");
                data.RingtailBoom = Part(r: r, name: "RingtailBoom");
                data.RingtailClub = Part(r: r, name: "RingtailClub");
                data.RingtailClubTies = Part(r: r, name: "RingtailClubTies");
                data.RingtailBoomLashings = Part(r: r, name: "RingtailBoomLashings");
                if (r.Has("ForwardHalyard"))
                {
                    var points = r.Vectors(key: "ForwardHalyard", count: 2);
                    data.ForwardHalyard = (points[0], points[1]);
                }
            }

            if (r.Has("TopsailVertexStart"))
            {
                data.TopsailVertexStart = r.Index(key: "TopsailVertexStart", length: count);
                data.TopsailTriangleStart = r.Index(
                    key: "TopsailTriangleStart",
                    length: sail.SubmeshTriangles[0].Length
                );
                data.WindCenterMain = Wind(r: r, name: "WindCenterMain");
            }
            foreach (var route in data.Routes)
                if (route.Anchors.Contains("C"))
                    r.Require(
                        route.Corner >= 0 && route.Corner < count - data.TopsailVertexStart,
                        route.Name + ": invalid corner"
                    );
            return data;
        }
    }
}
