// Resolves a validated cut to the factory for its family, without loading any mesh arrays.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal sealed class SailDefinition<T>
    {
        internal readonly int PrefabIndex;
        internal readonly string DisplayName;
        internal readonly Func<T> CreateAsset;
        internal GameObject Prefab;

        internal SailDefinition(SailRecord record, Func<T> factory)
        {
            PrefabIndex = record.PrefabIndex;
            DisplayName = record.DisplayName;
            CreateAsset = factory;
        }
    }
}
