// Builds the skinned reef gear from the cut's authored anchors and paths.
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal static class TopsailGaffAssets
    {
        internal static Mesh ReefMesh(TopsailGaffAssetData data, SailResources resources)
        {
            var geometry = new TopsailGaffReefGeometry(
                data: data,
                showReefingRopes: Plugin.ShowReefingRopes
            );
            var reef = resources.CreateMesh(name: "Gaff reef points, cringles and pendants");
            reef.vertices = geometry.Vertices;
            reef.normals = geometry.Normals;
            reef.triangles = geometry.Triangles;
            var bindPoses = new Matrix4x4[data.ReefAnchors.Length + 1];
            for (int i = 0; i < data.ReefAnchors.Length; i++)
                bindPoses[i] = Matrix4x4.identity;
            bindPoses[data.ReefAnchors.Length] = data.Boom.RestTransform.inverse;
            reef.bindposes = bindPoses;
            reef.boneWeights = geometry.Weights;
            return reef;
        }
    }
}
