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
            meshes.Clear();
            materials.Clear();
        }
    }
}
