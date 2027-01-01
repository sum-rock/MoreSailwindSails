// Holds the resource and registered runtime data. Readers live only for one build.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal sealed class SailDefinition<T>
    {
        internal readonly string Asset;
        internal readonly string Texture;
        internal readonly int PrefabIndex;
        internal readonly string DisplayName;
        internal readonly BakedMeshResource Resource;
        private readonly Func<BakedMeshResource, T> factory;

        internal T CreateAsset() => factory(Resource);

        internal GameObject Prefab;
        internal T Runtime;

        internal SailDefinition(SailRecord record, Func<BakedMeshResource, T> factory)
        {
            Asset = record.Asset;
            Texture = record.Texture;
            PrefabIndex = record.PrefabIndex;
            DisplayName = record.DisplayName;
            Resource = SailRegistry.Resource(cut: record);
            this.factory = factory;
        }
    }
}
