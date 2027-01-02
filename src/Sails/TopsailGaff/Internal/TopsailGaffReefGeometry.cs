// Builds a single skinned surface for both rows of reef gear at prefab creation.
using System;
using System.IO;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffReefGeometry
    {
        internal readonly Vector3[] Vertices;
        internal readonly Vector3[] Normals;
        internal readonly BoneWeight[] Weights;
        internal readonly int[] Triangles;

        internal TopsailGaffReefGeometry(TopsailGaffAssetData data, bool showReefingRopes)
        {
            var lines = showReefingRopes
                ? data.ReefLines
                : Array.FindAll(
                    data.ReefLines,
                    line => line.IsCringle(boom: data.ReefAnchors.Length)
                );
            int count = 0,
                segments = 0;
            foreach (var line in lines)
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
            foreach (var line in lines)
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
    }

    // Each baked sample has a centre, four bone indices and descending influence weights.
    internal struct TopsailGaffReefLine
    {
        internal readonly float Diameter;
        internal readonly bool Closed;
        private const int Stride = 11;
        private readonly float[] samples;
        internal int Count => samples.Length / Stride;

        // Boom turns are also closed loops. Only cringles follow the cloth alone.
        internal bool IsCringle(int boom)
        {
            if (!Closed)
                return false;
            for (int i = 0; i < Count; i++)
            {
                var w = Weight(index: i);
                if (
                    (w.boneIndex0 == boom && w.weight0 > 0)
                    || (w.boneIndex1 == boom && w.weight1 > 0)
                    || (w.boneIndex2 == boom && w.weight2 > 0)
                    || (w.boneIndex3 == boom && w.weight3 > 0)
                )
                    return false;
            }
            return true;
        }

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
