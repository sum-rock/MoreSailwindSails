// Builds a single skinned surface for both rows of reef gear at prefab creation.
using System;
using System.IO;
using System.IO.Compression;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;
using Struck = MoreSailwindSails.Sails.TopsailGaff.Bakes.TopsailGaffStruckBakedAsset;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffReefGeometry
    {
        internal readonly Vector3[] Vertices;
        internal readonly Vector3[] Normals;
        internal readonly BoneWeight[] Weights;
        internal readonly int[] Triangles;

        internal TopsailGaffReefGeometry(TopsailGaffAssetData data)
        {
            int count = 0,
                segments = 0;
            foreach (var line in data.ReefLines)
            {
                count += line.Count;
                segments += line.Closed ? line.Count : line.Count - 1;
            }
            const int sides = RoutedRopeGeometry.Sides;
            Vertices = new Vector3[count * sides];
            Normals = new Vector3[Vertices.Length];
            Weights = new BoneWeight[Vertices.Length];
            Triangles = new int[segments * sides * 6];
            int start = 0,
                index = 0;
            foreach (var line in data.ReefLines)
            {
                var points = new Vector3[line.Count];
                var vertices = new Vector3[line.Count * sides];
                var normals = new Vector3[vertices.Length];
                for (int i = 0; i < points.Length; i++)
                    points[i] = line.Point(index: i);
                if (
                    !RoutedRopeGeometry.Pose(
                        points: points,
                        diameter: line.Diameter,
                        vertices: vertices,
                        normals: normals,
                        closed: line.Closed
                    )
                )
                    throw new InvalidDataException("Degenerate gaff reef line.");
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vertices[start + i] = points[0] + vertices[i];
                    Normals[start + i] = normals[i];
                    Weights[start + i] = line.Weight(index: i / sides);
                }
                foreach (
                    int t in RoutedRopeGeometry.Triangles(count: line.Count, closed: line.Closed)
                )
                    Triangles[index++] = start + t;
                start += vertices.Length;
            }
        }

        internal const int CanvasSize = 1024;

        internal static Color32[] Pixels(TopsailGaffAssetData data)
        {
            var pixels = new byte[CanvasSize * CanvasSize * 3];
            using (var output = new MemoryStream(pixels))
            {
                Decode(Struck.CanvasImage);
                Decode(data.Canvas);
                if (output.Position != pixels.Length)
                    throw new InvalidDataException("Incomplete gaff canvas.");
                void Decode(string encoded)
                {
                    using (var source = new MemoryStream(Convert.FromBase64String(encoded)))
                    using (var image = new GZipStream(source, CompressionMode.Decompress))
                        image.CopyTo(output);
                }
            }
            var colors = new Color32[CanvasSize * CanvasSize];
            for (int i = 0, j = 0; i < colors.Length; i++, j += 3)
                colors[i] = new Color32(pixels[j], pixels[j + 1], pixels[j + 2], 255);
            return colors;
        }
    }

    // Each baked sample has a centre, four bone indices and descending influence weights.
    internal struct TopsailGaffReefLine
    {
        internal readonly float Diameter;
        internal readonly bool Closed;
        private const int Stride = 11;
        private readonly float[] samples;
        internal int Count => samples.Length / Stride;

        internal TopsailGaffReefLine(float diameter, bool closed, float[] samples)
        {
            Diameter = diameter;
            Closed = closed;
            this.samples = samples;
        }

        internal Vector3 Point(int index)
        {
            int i = index * Stride;
            return new Vector3(samples[i], samples[i + 1], samples[i + 2]);
        }

        internal BoneWeight Weight(int index)
        {
            int i = index * Stride;
            return new BoneWeight
            {
                boneIndex0 = (int)samples[i + 3],
                boneIndex1 = (int)samples[i + 4],
                boneIndex2 = (int)samples[i + 5],
                boneIndex3 = (int)samples[i + 6],
                weight0 = samples[i + 7],
                weight1 = samples[i + 8],
                weight2 = samples[i + 9],
                weight3 = samples[i + 10],
            };
        }
    }
}
