// Samples the three normalized Blender channels into an instance-owned vertex buffer.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailAnimation
    {
        private static readonly Vector3[][] Sheet = FishermansFlyingSailBakedMesh.CreateSheet();
        private static readonly Vector3[][] ReefIn = FishermansFlyingSailBakedMesh.CreateReefIn();
        private static readonly Vector3[][] ReefOut = FishermansFlyingSailBakedMesh.CreateReefOut();

        internal static void Pose(
            Vector3[] vertices,
            float deployment,
            float ease,
            float side,
            float width
        )
        {
            float sheet = Mathf.Clamp01(ease) * (Sheet.Length - 1);
            int s = System.Math.Min((int)sheet, Sheet.Length - 2);
            float reef = (1 - Mathf.Clamp01(deployment)) * (ReefIn.Length - 1);
            int r = System.Math.Min((int)reef, ReefIn.Length - 2);
            for (int i = 0; i < vertices.Length; i++)
            {
                var start =
                    r == 0
                        ? Vector3.Lerp(Sheet[s][i], Sheet[s + 1][i], sheet - s)
                        : Vector3.Lerp(ReefIn[r][i], ReefOut[r][i], ease);
                var end = Vector3.Lerp(ReefIn[r + 1][i], ReefOut[r + 1][i], ease);
                var point = Vector3.Lerp(start, end, reef - r);
                point.y *= side;
                vertices[i] = point * width;
            }
        }
    }
}
