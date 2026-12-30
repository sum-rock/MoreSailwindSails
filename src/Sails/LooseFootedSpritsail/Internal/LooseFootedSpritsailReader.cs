// Reconstruct LooseFootedSpritsail parts and share only the immutable visuals of a cut.
using System;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailReader
    {
        private readonly BakedMeshResource resource;
        private readonly Lazy<LooseFootedSpritsailAssetData> shared;

        internal LooseFootedSpritsailReader(BakedMeshResource resource)
        {
            this.resource = resource;
            shared = new Lazy<LooseFootedSpritsailAssetData>(() =>
                resource.Read(r => new LooseFootedSpritsailAssetData
                {
                    Routes = Routes(r),
                    Palette = Palette(r),
                    Canvas = r.UVs("Canvas"),
                    Fittings = Fittings(r),
                })
            );
        }

        internal LooseFootedSpritsailAssetData Create() => resource.Read(Read);

        internal static LooseFootedSpritsailMeshPart Part(BakeReader r, string name, bool uv = true)
        {
            var p = name + ".";
            var vertices = r.Vectors(p + "Vertices");
            var triangles = r.Submeshes<LooseFootedSpritsailMaterial>(
                p,
                vertices.Length,
                out var materials
            );
            return new LooseFootedSpritsailMeshPart
            {
                Vertices = vertices,
                Normals = r.Vectors(key: p + "Normals", count: vertices.Length),
                UV = uv ? r.UVs(key: p + "UV", count: vertices.Length) : null,
                BoundsMin = r.Vector(p + "BoundsMin"),
                BoundsMax = r.Vector(p + "BoundsMax"),
                RestTransform = r.Matrix(p + "RestTransform"),
                Materials = materials,
                SubmeshTriangles = triangles,
            };
        }

        internal static SpritsailFinish[] Palette(BakeReader r) =>
            r.Records(
                name: "Palette",
                read: p => new SpritsailFinish
                {
                    Material = r.Label<LooseFootedSpritsailMaterial>(p + "name"),
                    Color = r.Vector(p + "color"),
                    Metallic = r.Float(p + "metallic"),
                    Smoothness = r.Float(p + "smoothness"),
                }
            );

        private static LooseFootedSpritsailWindCenter Wind(BakeReader r, string name) =>
            new LooseFootedSpritsailWindCenter
            {
                Position = r.Vector(name + ".Position"),
                Rotation = r.Rotation(name + ".Rotation"),
            };

        internal static SpritsailFitting[] Fittings(BakeReader r) =>
            r.Records(
                name: "Fittings",
                read: p => new SpritsailFitting
                {
                    Name = r.Text(p + "name"),
                    Kind = r.Label<SpritsailMount>(p + "kind"),
                    Vertex = r.Int(p + "vertex"),
                    Topsail = r.Flag(p + "top"),
                    Mesh = Part(r: r, name: p + "Mesh", uv: false),
                }
            );

        private static SpritsailRoute[] Routes(BakeReader r) =>
            r.Records(
                name: "Routes",
                read: p =>
                {
                    var anchors = r.Indices(p + "anchors");
                    return new SpritsailRoute
                    {
                        Name = r.Text(p + "name"),
                        Anchors = anchors,
                        Material = r.Label<LooseFootedSpritsailMaterial>(p + "material"),
                        Closed = r.Flag(p + "closed"),
                        Topsail = r.Flag(p + "top"),
                        Width = r.Float(p + "width"),
                        Points = r.Vectors(key: p + "points", count: anchors.Length),
                    };
                }
            );

        private LooseFootedSpritsailAssetData Read(BakeReader r)
        {
            var sail = Part(r: r, name: "Sail");
            int count = sail.Vertices.Length;
            var visuals = shared.Value;
            var data = new LooseFootedSpritsailAssetData
            {
                Sail = sail,
                Canvas = visuals.Canvas,
                Routes = visuals.Routes,
                Palette = visuals.Palette,
                WindCenter = Wind(r: r, name: "WindCenter"),
                Tack = r.Index(key: "Tack", length: count),
                Throat = r.Index(key: "Throat", length: count),
                Peak = r.Index(key: "Peak", length: count),
                Clew = r.Index(key: "Clew", length: count),
                SheetVertex = r.Index(key: "SheetVertex", length: count),
                Sprit = Part(r: r, name: "Sprit"),
                RotationPlate = Part(r: r, name: "RotationPlate"),
                SnotterAssembly = Part(r: r, name: "SnotterAssembly"),
                MastRadius = r.Float("MastRadius"),
                CollarInnerRadius = r.Float("CollarInnerRadius"),
                ReefLineAttachment = r.Vector("ReefLineAttachment"),
                SheetLineAttachment = r.Vector("SheetLineAttachment"),

                Fittings = visuals.Fittings,
                Panel = new CanvasPanel
                {
                    Seam = r.Float("Panel.seam"),
                    Doubler = r.Float("Panel.doubler"),
                    Cringle = r.Float("Panel.cringle"),
                    Darkening = r.Vector("Panel.darkening"),
                },
                ReefFractions = r.Has("ReefFractions") ? r.Floats("ReefFractions") : null,
            };
            bool spar = r.Has("Spar.Vertices");
            if (spar)
                data.Spar = Part(r: r, name: "Spar");
            data.ReefPoses = r.Records(
                name: "ReefPoses",
                read: p => new LooseFootedSpritsailReefPose
                {
                    Vertices = r.Vectors(key: p + "Vertices", count: count),
                    SpritRotation = r.Rotation(p + "SpritRotation"),
                    SparTransform = spar ? r.Matrix(p + "SparTransform") : default,
                },
                expected: data.ReefFractions?.Length
            );
            foreach (var fitting in data.Fittings)
                if (fitting.Kind == SpritsailMount.Corner)
                    r.Require(
                        fitting.Vertex >= 0 && fitting.Vertex < count,
                        fitting.Name + ": invalid corner vertex"
                    );
            foreach (var route in data.Routes)
            foreach (int anchor in route.Anchors)
                r.Require(
                    anchor >= -count && anchor < data.Fittings.Length,
                    route.Name + ": invalid anchor"
                );

            if (r.Has("TopsailVertexStart"))
            {
                data.TopsailVertexStart = r.Index(key: "TopsailVertexStart", length: count);
                data.TopsailTriangleStart = r.Index(
                    key: "TopsailTriangleStart",
                    length: sail.SubmeshTriangles[0].Length
                );
                data.WindCenterMain = Wind(r: r, name: "WindCenterMain");
            }
            return data;
        }
    }
}
