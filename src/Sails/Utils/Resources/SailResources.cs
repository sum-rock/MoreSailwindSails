// Gives each builder one resource scope and publishes its meshes only on success.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Sails.Utils.Definitions;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Resources
{
    internal sealed class SailResources : IDisposable
    {
        internal delegate GameObject Builder<T>(
            PrefabsDirectory directory,
            SailDefinition<T> definition,
            GameObject existing,
            SailResources resources
        );

        private readonly SailResourceOwner owner;
        private GameObject container;
        private SailCanvas canvas;
        private readonly MeshSet<Mesh> pending = new MeshSet<Mesh>(
            destroy: SailResourceOwner.DestroyMesh
        );
        private readonly List<(SailMeshPart Part, MeshUsage Usage)> parts =
            new List<(SailMeshPart, MeshUsage)>();

        private SailResources(SailResourceOwner owner) => this.owner = owner;

        internal static void Register<T>(
            PrefabsDirectory directory,
            List<SailDefinition<T>> cuts,
            BakedMeshResource struck,
            Builder<T> build
        )
        {
            if (cuts.Count == 0)
                return;
            var owner = directory.GetComponent<SailResourceOwner>();
            if (!owner)
                owner = directory.gameObject.AddComponent<SailResourceOwner>();

            var materials = new HashSet<SailMeshPart>();
            try
            {
                foreach (var cut in cuts)
                {
                    using (var resources = new SailResources(owner: owner))
                    {
                        var previous = cut.Prefab;
                        var prefab = build(
                            directory: directory,
                            definition: cut,
                            existing: previous,
                            resources: resources
                        );
                        cut.Prefab = prefab;
                        if (!prefab)
                            cut.Runtime = default;
                        else if (prefab != previous)
                            resources.Commit(cut: cut, materials: materials);
                    }
                }
            }
            finally
            {
                // Later cuts still need the shared hardware's material assignments.
                foreach (var part in materials)
                    part.ReleaseMaterials();
                foreach (var cut in cuts)
                    cut.Resource.ClearShared();
                struck?.ClearShared();
            }
        }

        private void Commit<T>(SailDefinition<T> cut, ISet<SailMeshPart> materials)
        {
            pending.TransferTo(directory: owner.Templates);
            if (cut.Runtime is ISailBake bake)
                bake.Finish();
            foreach (var entry in parts)
            {
                entry.Part.Finish(usage: entry.Usage);
                if (entry.Usage != MeshUsage.Readable)
                    materials.Add(entry.Part);
            }

            // The directory now owns the template hierarchy as well as its meshes.
            container = null;
            var prefab = cut.Prefab;
            owner.Released += () =>
            {
                if (ReferenceEquals(cut.Prefab, prefab))
                {
                    cut.Runtime = default;
                    cut.Prefab = null;
                }
            };
        }

        public void Dispose()
        {
            pending.Dispose();
            if (container)
                UnityEngine.Object.Destroy(obj: container);
            container = null;
        }

        internal GameObject CreateContainer(string name)
        {
            container = new GameObject(name: name);
            // Attach while active so Unity sends OnDestroy even for an inactive template.
            canvas = container.AddComponent<SailCanvas>();
            container.SetActive(value: false);
            container.transform.SetParent(parent: owner.transform, worldPositionStays: false);
            return container;
        }

        internal Texture2D LoadCanvas(string resource)
        {
            if (!canvas.Texture)
                canvas.Texture = SailTexture.Load(resource: resource);
            return canvas.Texture;
        }

        internal Material Own(Material material)
        {
            canvas.Materials.Add(item: material);
            return material;
        }

        // Generated meshes stay readable unless they explicitly opt into static rendering.
        internal Mesh CreateMesh(string name)
        {
            var mesh = new Mesh();
            pending.Own(mesh: mesh);
            mesh.name = name;
            return mesh;
        }

        internal void OwnStaticMesh(Mesh mesh)
        {
            pending.Own(mesh: mesh);
            Upload(mesh: mesh);
        }

        private static Mesh Upload(Mesh mesh)
        {
            mesh.UploadMeshData(markNoLongerReadable: true);
            return mesh;
        }

        internal Mesh GetStaticMesh((BakedMeshResource, string) key, Func<Mesh> build) =>
            pending.GetOrCreate(
                key: key,
                directory: owner.Templates,
                create: () => Upload(mesh: build())
            );

        internal Mesh GetMesh(
            string name,
            SailMeshPart part,
            MeshUsage usage = MeshUsage.Readable,
            Vector2[] canvasUV = null
        )
        {
            parts.Add((part, usage));
            if (usage == MeshUsage.RenderOnly || usage == MeshUsage.RenderWithFittingVertices)
                return GetStaticMesh(key: part.Key, build: Build);
            return Build();

            Mesh Build()
            {
                var mesh = CreateMesh(name: name);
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
    }
}
