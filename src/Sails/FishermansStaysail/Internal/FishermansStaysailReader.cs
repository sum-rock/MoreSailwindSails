// Decode independent fitting and animation arrays for each staysail shape.
namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailReader
    {
        private const int GridVertices =
            (FishermansStaysailGeometry.Columns + 1) * (FishermansStaysailGeometry.Rows + 1);

        private static BakedMeshResource Resource(string mark) =>
            BakedMeshResource.Load(
                asset: "FishermansStaysailMk" + mark + "BakedMesh",
                expected: BakeKind.Staysail
            );

        internal static FishermansStaysailMeshData Create(string mark) =>
            Resource(mark)
                .Read(r => new FishermansStaysailMeshData
                {
                    Vertices = r.Vectors(key: "Vertices", count: GridVertices),
                    UV = r.UVs(key: "UV", count: GridVertices),
                    Triangles = r.Triangles(key: "Triangles", vertices: GridVertices),
                    Center = r.Vector("Center"),
                    WindRotation = r.Rotation("WindRotation"),
                });

        internal static FishermansStaysailAnimationData CreateAnimation(string mark) =>
            Resource(mark)
                .Read(r =>
                {
                    var corners = r.VertexIndices(
                        key: "CornerIndices",
                        vertices: GridVertices,
                        count: 4
                    );
                    var fractions = r.Floats("ReefFractions");
                    return new FishermansStaysailAnimationData
                    {
                        FootFore = r.Float("FootFore"),
                        FootAft = r.Float("FootAft"),
                        CornerIndices = corners,
                        ReefFractions = fractions,
                        Sheet = r.Channel(name: "Sheet", count: 3, vertices: GridVertices),
                        ReefIn = r.Channel(
                            name: "ReefIn",
                            count: fractions.Length,
                            vertices: GridVertices
                        ),
                        ReefOut = r.Channel(
                            name: "ReefOut",
                            count: fractions.Length,
                            vertices: GridVertices
                        ),
                    };
                });
    }
}
