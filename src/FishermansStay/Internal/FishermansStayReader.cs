// Read reference dimensions once and supply fresh hardware arrays to the stay registry.
namespace MoreSailwindSails.FishermansStay
{
    internal static class FishermansStayReader
    {
        private static readonly BakedMeshResource Resource = BakedMeshResource.Load(
            asset: "FishermansStayBakedMesh",
            expected: BakeKind.Stay
        );
        internal static readonly float RopeLength = Resource.Read(r => r.Float("RopeLength"));
        internal static readonly float RopeRadius = Resource.Read(r => r.Float("RopeRadius"));
        internal static readonly float CollarHalfHeight = Resource.Read(r =>
            r.Float("CollarHalfHeight")
        );
        internal static readonly float CollarInnerRadius = Resource.Read(r =>
            r.Float("CollarInnerRadius")
        );
        internal static readonly float CollarOuterRadius = Resource.Read(r =>
            r.Float("CollarOuterRadius")
        );

        internal static FishermansStayMeshData CreateRope() => Part("Rope.");

        internal static FishermansStayMeshData CreateCollar() => Part("Collar.");

        private static FishermansStayMeshData Part(string prefix) =>
            Resource.Read(r =>
            {
                var vertices = r.Vectors(prefix + "Vertices");
                return new FishermansStayMeshData
                {
                    Vertices = vertices,
                    Normals = r.Vectors(key: prefix + "Normals", count: vertices.Length),
                    UV = r.UVs(key: prefix + "UV", count: vertices.Length),
                    Triangles = r.Triangles(key: prefix + "Triangles", vertices: vertices.Length),
                };
            });
    }
}
