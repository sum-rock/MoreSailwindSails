// Directory lifetime for template meshes. Installed rigs own only their private copies.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils
{
    internal sealed class SailMeshes : MonoBehaviour
    {
        private readonly MeshSet<Mesh> templates = new MeshSet<Mesh>(destroy: DestroyMesh);
        private event Action Released;

        internal static Registration Begin(PrefabsDirectory directory)
        {
            var owner = directory.GetComponent<SailMeshes>();
            if (!owner)
                owner = directory.gameObject.AddComponent<SailMeshes>();
            return new Registration(owner: owner);
        }

        private static void DestroyMesh(Mesh mesh)
        {
            if (mesh)
                Destroy(obj: mesh);
        }

        private void OnDestroy()
        {
            Released?.Invoke();
            Released = null;
            templates.Dispose();
        }

        internal sealed class Registration : IDisposable
        {
            private readonly SailMeshes owner;
            private readonly MeshSet<Mesh> pending = new MeshSet<Mesh>(destroy: DestroyMesh);
            private readonly List<(SailMeshPart Part, MeshUsage Usage)> parts =
                new List<(SailMeshPart, MeshUsage)>();

            internal Registration(SailMeshes owner) => this.owner = owner;

            // Generated meshes stay readable unless they explicitly opt into static rendering.
            internal Mesh Create(string name)
            {
                var mesh = new Mesh();
                pending.Own(mesh: mesh);
                mesh.name = name;
                return mesh;
            }

            internal void OwnStatic(Mesh mesh)
            {
                pending.Own(mesh: mesh);
                Upload(mesh: mesh);
            }

            private static Mesh Upload(Mesh mesh)
            {
                mesh.UploadMeshData(markNoLongerReadable: true);
                return mesh;
            }

            internal Mesh Static((BakedMeshResource, string) key, Func<Mesh> build) =>
                pending.GetOrCreate(
                    key: key,
                    directory: owner.templates,
                    create: () => Upload(mesh: build())
                );

            internal Mesh Get(
                string name,
                SailMeshPart part,
                MeshUsage usage = MeshUsage.Readable,
                Vector2[] canvasUV = null
            )
            {
                parts.Add((part, usage));
                if (usage == MeshUsage.RenderOnly || usage == MeshUsage.RenderWithFittingVertices)
                    return Static(key: part.Key, build: Build);
                return Build();

                Mesh Build()
                {
                    var mesh = Create(name: name);
                    mesh.vertices = part.Vertices;
                    mesh.normals = part.Normals;
                    var uv = canvasUV ?? part.UV;
                    if (uv != null)
                        mesh.uv = uv;
                    mesh.subMeshCount = part.SubmeshTriangles.Length;
                    for (int i = 0; i < part.SubmeshTriangles.Length; i++)
                        mesh.SetTriangles(triangles: part.SubmeshTriangles[i], submesh: i);
                    if (uv != null)
                        mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    return mesh;
                }
            }

            internal void Commit(ISet<SailMeshPart> materials, Action release)
            {
                pending.TransferTo(directory: owner.templates);
                foreach (var entry in parts)
                {
                    entry.Part.Finish(usage: entry.Usage);
                    if (entry.Usage != MeshUsage.Readable)
                        materials.Add(entry.Part);
                }
                owner.Released += release;
            }

            public void Dispose() => pending.Dispose();
        }
    }
}
