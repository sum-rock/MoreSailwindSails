// Registers the ringtail-equipped topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff.Bakes
{
    internal static class GaffMkCR
    {
        internal const int PrefabIndex = 413;
        internal static readonly GaffDefinition Definition = new GaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "Topsail Gaff Mk.CR",
            createAsset: GaffMkCRBakedAsset.Create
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
