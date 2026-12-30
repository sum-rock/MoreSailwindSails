// Selects the Mk.C baked mesh and labels for the shared staysail rig.
namespace MoreSailwindSails.Sails.FishermansStaysail.MkC
{
    internal sealed class FishermansStaysailMkCShape : FishermansStaysailShape
    {
        internal override FishermansStaysailAnimationData CreateAnimation() =>
            FishermansStaysailReader.CreateAnimation(mark: "C");

        internal override string ObjectPrefix => "FishermansStaysailMkC";

        internal override FishermansStaysailMeshData Create(float width, float headSlope) =>
            FishermansStaysailMeshFitting.Fit(
                data: FishermansStaysailReader.Create(mark: "C"),
                width: width,
                headSlope: headSlope
            );
    }
}
