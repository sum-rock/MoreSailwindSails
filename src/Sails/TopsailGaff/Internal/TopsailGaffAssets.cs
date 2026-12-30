// Owns only prefab-created meshes and materials; installed instances borrow these assets.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffAssets : MonoBehaviour
    {
        // Each baked part has a distinct vertex array. Shared parts retain that
        // array across cuts, while each deforming cloth has its own vertices.
        private readonly Dictionary<Vector3[], Mesh> meshes = new Dictionary<Vector3[], Mesh>();
        private readonly List<Material> materials = new List<Material>();

        private Texture2D canvas;
        private Mesh reef;

        internal Texture2D Canvas(TopsailGaffAssetData data)
        {
            if (canvas)
                return canvas;
            const int size = TopsailGaffReefGeometry.CanvasSize;
            canvas = new Texture2D(
                width: size,
                height: size,
                textureFormat: TextureFormat.RGBA32,
                mipChain: true,
                linear: true
            )
            {
                name = "Gaff canvas",
                wrapMode = TextureWrapMode.Clamp,
            };
            // The bake contains only the base image. Apply generates the smaller levels.
            canvas.SetPixels32(TopsailGaffReefGeometry.Pixels(data: data), 0);
            canvas.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return canvas;
        }

        internal Mesh ReefMesh(TopsailGaffAssetData data)
        {
            if (reef)
                return reef;
            var geometry = new TopsailGaffReefGeometry(data: data);
            reef = new Mesh { name = "Gaff reef points, cringles and pendants" };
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

        internal Mesh GetMesh(string name, TopsailGaffMeshPart data)
        {
            if (meshes.TryGetValue(key: data.Vertices, value: out var existing))
                return existing;
            var mesh = new Mesh { name = name };
            try
            {
                mesh.vertices = data.Vertices;
                mesh.normals = data.Normals;
                mesh.uv = data.UV;
                mesh.subMeshCount = data.SubmeshTriangles.Length;
                for (int i = 0; i < data.SubmeshTriangles.Length; i++)
                    mesh.SetTriangles(triangles: data.SubmeshTriangles[i], submesh: i);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                meshes.Add(key: data.Vertices, value: mesh);
            }
            catch
            {
                Destroy(obj: mesh);
                throw;
            }
            return mesh;
        }

        internal Material Own(Material material)
        {
            materials.Add(item: material);
            return material;
        }

        private void OnDestroy() => Release();

        internal void Release()
        {
            foreach (var mesh in meshes.Values)
                if (mesh)
                    Destroy(obj: mesh);
            foreach (var material in materials)
                if (material)
                    Destroy(obj: material);
            if (canvas)
                Destroy(obj: canvas);
            if (reef)
                Destroy(obj: reef);
            meshes.Clear();
            materials.Clear();
        }
    }
}
