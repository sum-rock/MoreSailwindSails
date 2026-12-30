// Integrates spritsail fitting, paired sheets and native sailing physics with Sailwind.
using HarmonyLib;
using MoreSailwindSails.Sails.Utils.Definitions;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail.Patches
{
    [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
    internal static class SpritsailRegistrationPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        [HarmonyBefore("NatoriusG.AllSailsAllShipyards")]
        private static void Postfix(PrefabsDirectory __instance)
        {
            SailRegistry.Spritsails.Register(directory: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "Awake")]
    internal static class SpritsailShipyardPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Shipyard __instance)
        {
            SailRegistry.Spritsails.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "ActivateDocuments")]
    internal static class SpritsailShipyardFallbackPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Shipyard __instance)
        {
            SailRegistry.Spritsails.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(Sail), "GetRealSailPower")]
    internal static class SpritsailPowerPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<LooseFootedSpritsailRig>();
            if (rig)
                __result *=
                    LooseFootedSpritsailSailingGeometry.PowerMultiplier
                    * rig.ReefPowerMultiplier
                    * rig.TackPowerMultiplier;
        }
    }
}
