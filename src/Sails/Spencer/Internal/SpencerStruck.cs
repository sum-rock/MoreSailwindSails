// The gathered panel supplies both the static mesh and the end of the reef stroke.
namespace MoreSailwindSails.Sails.Spencer
{
    internal sealed class SpencerStruck
    {
        internal readonly SpencerPart Sail,
            Ties;
        internal readonly SpencerPose Pose;

        internal SpencerStruck(BakeReader r)
        {
            Sail = SpencerReader.ReadPart(r: r, name: "Sail");
            r.Require(
                Sail.Vertices.Length == 272
                    && Sail.Triangles.Length == 1
                    && Sail.Materials[0] == SpencerMaterial.Cloth,
                "Expected a gathered Spencer cloth panel"
            );
            Ties = SpencerReader.ReadPart(r: r, name: "Ties");
            Pose = new SpencerPose { Vertices = Sail.Vertices, Hanks = r.Vectors("Hanks", 8) };
        }
    }
}
