// Owns the Flying Sail mesh arrays and rest rig data.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal sealed class FishermansFlyingSailMeshData
    {
        internal FishermansFlyingSailMeshData AnimationOnly() =>
            new FishermansFlyingSailMeshData { Animation = Animation };

        internal FishermansFlyingSailAnimation Animation;
        internal Vector3[] Vertices;
        internal Vector2[] UV;
        internal int[] Triangles;
        internal Vector3[] Corners;
        internal Vector3 WindCenter;
        internal Quaternion WindRotation;
    }
}
