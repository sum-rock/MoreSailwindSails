// Registers the topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff.MkD_T
{
    internal static class GaffMkD_T
    {
        internal const int PrefabIndex = 414;
        internal static readonly GaffDefinition Definition = new GaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "MSS Gaff Mk.D-T",
            createAsset: GaffMkD_TBakedAsset.Create
        );
        private static GameObject prefab;

        internal static void Register(PrefabsDirectory directory) =>
            prefab = GaffPrefab.Register(
                directory: directory,
                definition: Definition,
                existing: prefab
            );

        internal static void AddToShipyard(Shipyard shipyard) =>
            GaffPrefab.AddToShipyard(shipyard: shipyard, prefab: prefab);
    }
}
