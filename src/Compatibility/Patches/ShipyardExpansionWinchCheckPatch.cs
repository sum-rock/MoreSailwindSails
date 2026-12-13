// Preserves shipyard eligibility for sails that allocate their own sheet controls.
using System.Linq;
using HarmonyLib;
using MoreSailwindSails.Controls;
using UnityEngine;

namespace MoreSailwindSails.Compatibility.Patches
{
    internal static class ShipyardExpansionWinchCheckPatch
    {
        internal const string HarmonyId = Plugin.PluginGuid + ".shipyardwinchcheck";
        private const string ShipyardExpansionId = "com.nandbrew.shipyardexpansion";

        internal static void Install()
        {
            var target = AccessTools.Method(type: typeof(ShipyardUI), name: "SailMastCompatible");
            if (
                target == null
                || Harmony
                    .GetPatchInfo(target)
                    ?.Postfixes.Any(patch =>
                        patch.owner == ShipyardExpansionId
                        && patch.PatchMethod.Name == "SailCompat"
                        && patch.PatchMethod.DeclaringType?.FullName
                            == "ShipyardExpansion.Patches.ShipyardUIPatches"
                    ) != true
            )
                return;

            var harmony = new Harmony(HarmonyId);
            harmony.Patch(
                original: target,
                postfix: new HarmonyMethod(
                    typeof(ShipyardExpansionWinchCheckPatch),
                    nameof(Capture)
                )
                {
                    before = new[] { ShipyardExpansionId },
                }
            );
            harmony.Patch(
                original: target,
                postfix: new HarmonyMethod(
                    typeof(ShipyardExpansionWinchCheckPatch),
                    nameof(Restore)
                )
                {
                    after = new[] { ShipyardExpansionId },
                }
            );
        }

        private static void Capture(bool __result, out bool __state) => __state = __result;

        private static void Restore(GameObject sailPrefab, bool __state, ref bool __result)
        {
            if (__result || !__state || !NativeSailControls.Managed(sail: sailPrefab.transform))
                return;

            // SE disables these options on masts without a middle sheet winch.
            // Managed sails use left/right sheet pairs and reef controls.
            var mast = GameState.currentShipyard.sailInstaller.GetCurrentMast();
            if (mast.midAngleWinch?.Length == 0)
                __result = true;
        }
    }
}
