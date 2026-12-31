// Holds the detailed roll and the matching end pose of the animated cloth grid.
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
                Sail.Vertices.Length > 0
                    && Sail.Triangles.Length == 1
                    && Sail.Materials[0] == SpencerMaterial.Cloth,
                "Expected a gathered Spencer cloth panel"
            );
            Ties = SpencerReader.ReadPart(r: r, name: "Ties");
            Pose = new SpencerPose
            {
                Vertices = r.Vectors("ReefTarget", 272),
                Hanks = r.Vectors("Hanks", 8),
            };
        }
    }
}
