// The rest mesh and first sheet sample share a section but own independent arrays.
namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal sealed class FishermansFlyingSailReader
    {
        private const int GridVertices =
            (FishermansFlyingSailGeometry.Columns + 1) * (FishermansFlyingSailGeometry.Rows + 1);

        private readonly BakedMeshResource resource;

        internal FishermansFlyingSailReader(BakedMeshResource resource) => this.resource = resource;

        internal FishermansFlyingSailMeshData Create() =>
            resource.Read(r => new FishermansFlyingSailMeshData
            {
                Animation = resource.ReadShared(reader => new FishermansFlyingSailAnimation(
                    sheet: reader.Channel(name: "Sheet", count: 6, vertices: GridVertices),
                    reefIn: reader.Channel(name: "ReefIn", count: 6, vertices: GridVertices),
                    reefOut: reader.Channel(name: "ReefOut", count: 6, vertices: GridVertices)
                )),
                Vertices = r.Vectors(key: "Sheet.0.Vertices", count: GridVertices),
                UV = r.UVs(key: "UV", count: GridVertices),
                Triangles = r.Triangles(key: "Triangles", vertices: GridVertices),
                Corners = r.Vectors(key: "Corners", count: 4),
                WindCenter = r.Vector("Center"),
                WindRotation = r.Rotation("WindRotation"),
            });
    }
}
