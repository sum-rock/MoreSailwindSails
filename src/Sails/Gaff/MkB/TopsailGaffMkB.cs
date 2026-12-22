// Registers the ringtail-equipped topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff.MkB
{
    internal static class TopsailGaffMkB
    {
        internal const int PrefabIndex = 409;
        internal static readonly GaffDefinition Definition = new GaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "MSS Topsail Gaff Mk.B",
            createAsset: TopsailGaffMkBBakedAsset.Create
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
