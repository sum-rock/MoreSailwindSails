// Registers the topsail gaff with the shared mast-mounted sail builder.
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff.Bakes
{
    internal static class TopsailGaffMkD
    {
        internal const int PrefabIndex = 414;
        internal static readonly TopsailGaffDefinition Definition = new TopsailGaffDefinition(
            prefabIndex: PrefabIndex,
            displayName: "Topsail Gaff Mk.D",
            createAsset: TopsailGaffMkDBakedAsset.Create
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
