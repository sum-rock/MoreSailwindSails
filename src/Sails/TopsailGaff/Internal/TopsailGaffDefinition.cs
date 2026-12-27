// Supplies each gaff cut's stable save identity and baked asset factory to the shared builder.
using System;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffDefinition
    {
        internal readonly int PrefabIndex;
        internal readonly string DisplayName;
        internal readonly Func<TopsailGaffAssetData> CreateAsset;

        internal TopsailGaffDefinition(
            int prefabIndex,
            string displayName,
            Func<TopsailGaffAssetData> createAsset
        )
        {
            PrefabIndex = prefabIndex;
            DisplayName = displayName;
            CreateAsset = createAsset;
        }
    }
}
