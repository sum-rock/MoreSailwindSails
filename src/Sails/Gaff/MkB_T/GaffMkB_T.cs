// Registers the topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff.MkB_T
{
    internal static class GaffMkB_T
    {
        internal const int PrefabIndex = 410;
        internal static readonly GaffDefinition Definition = new GaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "MSS Gaff Mk.B-T",
            createAsset: GaffMkB_TBakedAsset.Create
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
