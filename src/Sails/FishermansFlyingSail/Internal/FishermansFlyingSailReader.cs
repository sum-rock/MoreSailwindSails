// The rest mesh and first sheet sample share a section but own independent arrays.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailReader
    {
        private const int GridVertices =
            (FishermansFlyingSailGeometry.Columns + 1) * (FishermansFlyingSailGeometry.Rows + 1);

        private static readonly BakedMeshResource Resource = BakedMeshResource.Load(
            asset: "FishermansFlyingSailBakedMesh",
            expected: BakeKind.FlyingSail
        );

        internal static FishermansFlyingSailMeshData Create() =>
            Resource.Read(r => new FishermansFlyingSailMeshData
            {
                Vertices = r.Vectors(key: "Sheet.0.Vertices", count: GridVertices),
                UV = r.UVs(key: "UV", count: GridVertices),
                Triangles = r.Triangles(key: "Triangles", vertices: GridVertices),
                Corners = r.Vectors(key: "Corners", count: 4),
                WindCenter = r.Vector("Center"),
                WindRotation = r.Rotation("WindRotation"),
            });

        internal static Vector3[][] CreateSheet() =>
            Resource.Read(r => r.Channel(name: "Sheet", count: 6, vertices: GridVertices));

        internal static Vector3[][] CreateReefIn() =>
            Resource.Read(r => r.Channel(name: "ReefIn", count: 6, vertices: GridVertices));

        internal static Vector3[][] CreateReefOut() =>
            Resource.Read(r => r.Channel(name: "ReefOut", count: 6, vertices: GridVertices));
    }
}
