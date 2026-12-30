// Selects the Mk.A baked mesh and labels for the shared staysail rig.
namespace MoreSailwindSails.Sails.FishermansStaysail.MkA
{
    internal sealed class FishermansStaysailMkAShape : FishermansStaysailShape
    {
        internal override FishermansStaysailAnimationData CreateAnimation() =>
            FishermansStaysailReader.CreateAnimation(mark: "A");

        internal override string ObjectPrefix => "FishermansStaysailMkA";

        internal override FishermansStaysailMeshData Create(float width, float headSlope) =>
            FishermansStaysailMeshFitting.Fit(
                data: FishermansStaysailReader.Create(mark: "A"),
                width: width,
                headSlope: headSlope
            );
    }
}
