// Registers the ringtail-equipped topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff.Bakes
{
    internal static class TopsailGaffMkDR
    {
        internal const int PrefabIndex = 415;
        internal static readonly TopsailGaffDefinition Definition = new TopsailGaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "Topsail Gaff Mk.DR",
            createAsset: TopsailGaffMkDRBakedAsset.Create
        );
        private static GameObject prefab;

        internal static void Register(PrefabsDirectory directory) =>
            prefab = TopsailGaffPrefab.Register(
                directory: directory,
                definition: Definition,
                existing: prefab
            );

        internal static void AddToShipyard(Shipyard shipyard) =>
            TopsailGaffPrefab.AddToShipyard(shipyard: shipyard, prefab: prefab);
    }
}
