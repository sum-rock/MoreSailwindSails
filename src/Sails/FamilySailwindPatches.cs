// Bind pricing, fitted dimensions and installed mass to the rig that owns the sail.
using HarmonyLib;
using MoreSailwindSails.Sails.Utils.Definitions;
using UnityEngine;

namespace MoreSailwindSails.Sails
{
    [HarmonyPatch(typeof(Sail), "GetSailPrice")]
    internal static class SailPricePatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<FamilySailRig>();
            if (rig)
                __result *= rig.Family.PriceFactor;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetScaledHeight")]
    internal static class FamilySailHeightPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<FamilySailRig>();
            if (!rig)
                return true;
            __result = __instance.installHeight * rig.ScaleRoot.localScale.y;
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailArea")]
    internal static class FamilySailAreaPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<FamilySailRig>();
            if (!rig)
                return true;
            __result = rig.FittedArea;
            return false;
        }
    }

    [HarmonyPatch(typeof(BoatMass), "GetSailMass")]
    internal static class FamilySailMassPatch
    {
        // Sailwind normally derives this from live power, which changes as the sail reefs.
        [HarmonyPrefix]
        private static bool Prefix(Sail sail, ref float __result)
        {
            var rig = sail.GetComponent<FamilySailRig>();
            if (!rig)
                return true;
            __result = rig.Family.InstalledMass(fittedArea: rig.FittedArea);
            return false;
        }
    }

    [HarmonyPatch(typeof(Mast), "AttachSailToMast")]
    internal static class FamilySheetTravelPatch
    {
        // LoadSail restores previous shipyard clearance before attachment. Never widen it.
        [HarmonyPrefix]
        private static void Prefix(GameObject sailObject)
        {
            var rig = sailObject.GetComponent<FamilySailRig>();
            if (!rig)
                return;
            var checker = sailObject.GetComponent<SailConnections>().colChecker;
            checker.colAngleMin = Mathf.Max(a: checker.colAngleMin, b: checker.startMinAngle);
            checker.colAngleMax = Mathf.Min(a: checker.colAngleMax, b: checker.startMaxAngle);
        }
    }
}
