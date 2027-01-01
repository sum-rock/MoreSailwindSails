// Tracks ownership separately from the keys used to reuse immutable meshes.
// A cut transfers its new meshes to the directory only after successful registration.
using System;
using System.Collections.Generic;

namespace MoreSailwindSails.Sails.Utils.Resources
{
    internal sealed class MeshSet<T> : IDisposable
        where T : class
    {
        private readonly List<T> owned = new List<T>();
        private readonly Dictionary<(BakedMeshResource, string), T> shared =
            new Dictionary<(BakedMeshResource, string), T>();
        private readonly Action<T> destroy;

        internal MeshSet(Action<T> destroy) => this.destroy = destroy;

        internal void Own(T mesh) => owned.Add(mesh);

        internal T GetOrCreate(
            (BakedMeshResource, string) key,
            MeshSet<T> directory,
            Func<T> create
        )
        {
            if (
                directory.shared.TryGetValue(key, out var mesh) || shared.TryGetValue(key, out mesh)
            )
                return mesh;
            mesh = create();
            shared.Add(key, mesh);
            return mesh;
        }

        internal void TransferTo(MeshSet<T> directory)
        {
            foreach (var entry in shared)
                directory.shared.Add(entry.Key, entry.Value);
            directory.owned.AddRange(owned);
            shared.Clear();
            owned.Clear();
        }

        public void Dispose()
        {
            shared.Clear();
            foreach (var mesh in owned)
                destroy(mesh);
            owned.Clear();
        }
    }
}
