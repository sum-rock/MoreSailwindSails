// Decode fresh fitting arrays and share the authored samples for each cut.
namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailReader
    {
        private const int GridVertices =
            (FishermansStaysailGeometry.Columns + 1) * (FishermansStaysailGeometry.Rows + 1);

        private readonly BakedMeshResource resource;

        internal FishermansStaysailReader(BakedMeshResource resource) => this.resource = resource;

        internal FishermansStaysailMeshData Create() =>
            resource.Read(r => new FishermansStaysailMeshData
            {
                Animation = resource.ReadShared(ReadAnimation),
                Vertices = r.Vectors(key: "Vertices", count: GridVertices),
                UV = r.UVs(key: "UV", count: GridVertices),
                Triangles = r.Triangles(key: "Triangles", vertices: GridVertices),
                Center = r.Vector("Center"),
                WindRotation = r.Rotation("WindRotation"),
            });

        private static FishermansStaysailAnimationData ReadAnimation(BakeReader r)
        {
            var corners = r.VertexIndices(key: "CornerIndices", vertices: GridVertices, count: 4);
            var fractions = r.Floats("ReefFractions");
            return new FishermansStaysailAnimationData
            {
                FootFore = r.Float("FootFore"),
                FootAft = r.Float("FootAft"),
                CornerIndices = corners,
                ReefFractions = fractions,
                Sheet = r.Channel(name: "Sheet", count: 3, vertices: GridVertices),
                ReefIn = r.Channel(name: "ReefIn", count: fractions.Length, vertices: GridVertices),
                ReefOut = r.Channel(
                    name: "ReefOut",
                    count: fractions.Length,
                    vertices: GridVertices
                ),
            };
        }
    }
}
