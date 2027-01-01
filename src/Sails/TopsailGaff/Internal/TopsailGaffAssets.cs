// Owns prefab materials and canvas; installed instances borrow these assets.
using System.Collections.Generic;
using MoreSailwindSails.Sails.Utils;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffAssets : MonoBehaviour
    {
        private readonly List<Material> materials = new List<Material>();

        private Texture2D canvas;

        internal Texture2D Canvas(string resource)
        {
            if (!canvas)
                canvas = SailTexture.Load(resource: resource);
            return canvas;
        }

        internal Mesh ReefMesh(TopsailGaffAssetData data, SailMeshes.Registration meshes)
        {
            var geometry = new TopsailGaffReefGeometry(data: data);
            var reef = meshes.Create(name: "Gaff reef points, cringles and pendants");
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

        internal Material Own(Material material)
        {
            materials.Add(item: material);
            return material;
        }

        private void OnDestroy() => Release();

        internal void Release()
        {
            foreach (var material in materials)
                if (material)
                    Destroy(obj: material);
            if (canvas)
                Destroy(obj: canvas);
            canvas = null;
            materials.Clear();
        }
    }
}
