// Owns the fitted mesh arrays and rig data for one staysail instance.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailMeshData
    {
        // Fitting mutates the positions. The cloned template already has UVs and topology.
        internal FishermansStaysailMeshData FittingCopy() =>
            new FishermansStaysailMeshData
            {
                Vertices = (Vector3[])Vertices.Clone(),
                Center = Center,
                WindRotation = WindRotation,
                Animation = Animation,
            };

        internal FishermansStaysailAnimationData Animation;
        internal Vector3[] Vertices;
        internal Vector2[] UV;
        internal int[] Triangles;
        internal BoneWeight[] Weights;
        internal ClothSkinningCoefficient[] Constraints;
        internal Vector3[] Corners;
        internal Vector3[] BonePositions;
        internal Vector3 Center;
        internal Quaternion WindRotation;
    }
}
