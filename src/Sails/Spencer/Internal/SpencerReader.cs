// Reads immutable cloth poses and rigid fittings in the gaff swivel frame.
using System;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using UnityEngine;

namespace MoreSailwindSails.Sails.Spencer
{
    internal enum SpencerMaterial
    {
        Cloth,
        Metal,
        DarkWood,
        Rope,
        Ash,
    }

    internal struct SpencerPart
    {
        internal Vector3 BoundsMin,
            BoundsMax;
        internal Vector3[] Vertices,
            Normals;
        internal Vector2[] UV;
        internal SpencerMaterial[] Materials;
        internal int[][] Triangles;
    }

    internal struct SpencerPose
    {
        internal Vector3[] Vertices,
            Hanks;
    }

    internal sealed class SpencerAssetData
    {
        internal SpencerPart Sail,
            Gaff,
            Block,
            Splice,
            ClewRing,
            TackRing,
            Collars,
            Bracket,
            PeakCollar,
            Standing,
            Deck,
            Jackstay,
            Hank;
        internal HardwareFinish<SpencerMaterial>[] Palette;
        internal CanvasPanel Panel;
        internal Vector2[] Canvas;
        internal SpencerStruck Struck;
        internal SpencerPose[] Poses;
        internal Vector3[] Wind,
            Supports;
        internal float[] SupportWidths;
        internal Vector3 Reef,
            BlockCenter,
            PeakEye;
        internal float SheaveRadius,
            SpliceLength;
        internal float Radius,
            Pivot,
            SupportHeight,
            DeckDrop,
            LineFoot;
    }

    internal sealed class SpencerReader
    {
        private readonly Lazy<SpencerAssetData> data;

        internal SpencerReader(BakedMeshResource resource, BakedMeshResource struck)
        {
            data = new Lazy<SpencerAssetData>(() =>
                resource.Read(r =>
                    Read(r: r, struck: struck.ReadShared(reader => new SpencerStruck(reader)))
                )
            );
        }

        internal SpencerAssetData Create() => data.Value;

        internal static SpencerPart ReadPart(BakeReader r, string name)
        {
            var p = name + ".";
            var vertices = r.Vectors(p + "Vertices");
            var triangles = r.Submeshes<SpencerMaterial>(p, vertices.Length, out var materials);
            return new SpencerPart
            {
                BoundsMin = r.Vector(p + "BoundsMin"),
                BoundsMax = r.Vector(p + "BoundsMax"),
                Vertices = vertices,
                Normals = r.Vectors(p + "Normals", vertices.Length),
                UV = r.UVs(p + "UV", vertices.Length),
                Triangles = triangles,
                Materials = materials,
            };
        }

        private static SpencerAssetData Read(BakeReader r, SpencerStruck struck)
        {
            SpencerPart Part(string name) => ReadPart(r: r, name: name);
            var sail = Part("Sail");
            r.Require(
                sail.Vertices.Length == 272 && sail.Triangles.Length == 1,
                "Expected one 17 by 16 cloth panel"
            );
            r.Require(
                (
                    sail.Vertices[SpencerGeometry.Throat]
                    - struck.Sail.Vertices[SpencerGeometry.Throat]
                ).magnitude < .01f
                    && (
                        sail.Vertices[SpencerGeometry.Peak]
                        - struck.Sail.Vertices[SpencerGeometry.Peak]
                    ).magnitude < .01f,
                "Struck Spencer does not fit the raised gaff"
            );
            var result = new SpencerAssetData
            {
                Sail = sail,
                Bracket = Part("Bracket"),
                Palette = HardwareFinish<SpencerMaterial>.Read(r),
                Canvas = r.UVs("Canvas", sail.Vertices.Length),
                Panel = CanvasPanel.Read(r),
                Gaff = Part("Gaff"),
                Block = Part("Block"),
                Splice = Part("Splice"),
                SpliceLength = r.Float("spliceLength"),
                ClewRing = Part("ClewRing"),
                TackRing = Part("TackRing"),
                BlockCenter = r.Vector("block"),
                PeakEye = r.Vector("peakEye"),
                SheaveRadius = r.Float("sheaveRadius"),
                Collars = Part("Collars"),
                PeakCollar = Part("PeakCollar"),
                Standing = Part("Standing"),
                Deck = Part("Deck"),
                Jackstay = Part("Jackstay"),
                DeckDrop = r.Float("deckDrop"),
                LineFoot = r.Float("lineFoot"),
                Hank = Part("Hank"),
                Struck = struck,
                Radius = r.Float("radius"),
                Pivot = r.Float("pivot"),
                SupportHeight = r.Float("supportHeight"),
                Reef = r.Vector("reef"),
                Wind = r.Vectors("wind", 2),
                SupportWidths = r.Floats("SupportWidths", 2),
                Supports = r.Vectors("supports", 2),
                Poses = r.Records(
                    name: "ReefPoses",
                    expected: 2,
                    read: p => new SpencerPose
                    {
                        Vertices = r.Vectors(p + "Vertices", sail.Vertices.Length),
                        Hanks = r.Vectors(p + "Hanks", 8),
                    }
                ),
            };
            r.Require(
                result.Radius > 0
                    && result.SpliceLength > 0
                    && result.SpliceLength <= result.Splice.BoundsMax.y
                    && result.SheaveRadius > 0
                    && result.SheaveRadius < result.Block.BoundsMax.z
                    && result.DeckDrop > result.LineFoot
                    && result.LineFoot > 0
                    && result.Jackstay.BoundsMax.y > 0
                    && result.Pivot > result.Radius
                    && result.SupportHeight > result.Reef.y,
                "Invalid Spencer mast fittings"
            );
            return result;
        }
    }
}
