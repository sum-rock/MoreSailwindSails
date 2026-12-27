// Registers the ringtail-equipped topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff.Bakes
{
    internal static class TopsailGaffMkBR
    {
        internal const int PrefabIndex = 411;
        internal static readonly TopsailGaffDefinition Definition = new TopsailGaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "Topsail Gaff Mk.BR",
            createAsset: TopsailGaffMkBRBakedAsset.Create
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
