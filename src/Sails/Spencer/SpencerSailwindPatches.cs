// Integrates Spencer fitting, paired sheets and native sailing physics with Sailwind.
using HarmonyLib;
using MoreSailwindSails.Sails.Utils.Definitions;

namespace MoreSailwindSails.Sails.Spencer.Patches
{
    [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
    internal static class SpencerRegistrationPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        [HarmonyBefore("NatoriusG.AllSailsAllShipyards")]
        private static void Postfix(PrefabsDirectory __instance)
        {
            SailRegistry.Spencers.Register(directory: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "Awake")]
    internal static class SpencerShipyardPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Shipyard __instance)
        {
            SailRegistry.Spencers.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "ActivateDocuments")]
    internal static class SpencerShipyardFallbackPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Shipyard __instance)
        {
            SailRegistry.Spencers.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(Sail), "GetRealSailPower")]
    internal static class SpencerPowerPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<SpencerRig>();
            if (rig)
                __result *= rig.Family.PowerFactor * rig.ReefPowerMultiplier;
        }
    }
}
