// Registers the topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff.MkA
{
    internal static class TopsailGaffMkA
    {
        internal const int PrefabIndex = 408;
        internal static readonly GaffDefinition Definition = new GaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "MSS Topsail Gaff Mk.A",
            createAsset: TopsailGaffMkABakedAsset.Create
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
