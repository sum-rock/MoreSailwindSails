// Reads the cloth and ties as one indexed mesh in the fitted stay frame.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailStruck
    {
        internal readonly Vector3[] Vertices,
            Normals;
        internal readonly Vector2[] UV;
        internal readonly int[] Triangles;

        internal FishermansStaysailStruck(BakeReader r)
        {
            Vertices = r.Vectors(key: "Vertices");
            Normals = r.Vectors(key: "Normals", count: Vertices.Length);
            UV = r.UVs(key: "UV", count: Vertices.Length);
            Triangles = r.Triangles(key: "Triangles", vertices: Vertices.Length);
        }
    }
}
