// Resolves a validated cut to its embedded resource, without loading any mesh arrays.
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
        internal readonly Func<T> CreateAsset;
        internal GameObject Prefab;

        internal SailDefinition(SailRecord record, Func<T> factory)
        {
            Asset = record.Asset;
            Texture = record.Texture;
            PrefabIndex = record.PrefabIndex;
            DisplayName = record.DisplayName;
            CreateAsset = factory;
        }
    }
}
