// Removes invalid local inventory entries before the shipyard builds its sail buttons.
// The Crystal Isles Sail Pack's Jackyard and Topsail patchers grow Aestrin's sailPrefabs
// array by one, then write to Length - 2. This leaves the new last slot empty.
// ShowNewSailButtons throws when it reaches that slot, hiding any sails appended after it.
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace MoreSailwindSails.Sails
{
    [HarmonyPatch(typeof(ShipyardUI), "ShowNewSailButtons")]
    internal static class ShipyardSailMenuPatch
    {
        [HarmonyPrefix]
        private static void Prefix()
        {
            var shipyard = GameState.currentShipyard;
            if (!shipyard || shipyard.sailPrefabs == null)
                return;

            var inventory = shipyard.sailPrefabs;
            List<GameObject> valid = null;
            // Walk backwards so removals preserve both the original slot numbers and sail order.
            for (int index = inventory.Length - 1; index >= 0; index--)
            {
                var prefab = inventory[index];
                if (prefab && prefab.GetComponent<Sail>())
                    continue;

                if (valid == null)
                    valid = new List<GameObject>(inventory);
                valid.RemoveAt(index);

                string reason = prefab ? $"{prefab.name} has no Sail component" : "missing prefab";
                Plugin.Log.LogWarning(
                    $"Skipping {shipyard.name} sail inventory slot {index}: {reason}."
                );
            }

            if (valid != null)
                shipyard.sailPrefabs = valid.ToArray();
        }
    }
}
