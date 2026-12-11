// Supplies each gaff cut's stable save identity and baked asset factory to the shared builder.
using System;

namespace MoreSailwindSails.Sails.Gaff
{
    internal sealed class GaffDefinition
    {
        internal readonly int PrefabIndex;
        internal readonly string DisplayName;
        internal readonly Func<GaffAssetData> CreateAsset;

        internal GaffDefinition(
            int prefabIndex,
            string displayName,
            Func<GaffAssetData> createAsset
        )
        {
            PrefabIndex = prefabIndex;
            DisplayName = displayName;
            CreateAsset = createAsset;
        }
    }
}
