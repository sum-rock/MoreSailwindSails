// Applies shared mast fitting rules to shipyard height, contact and installation checks.
using HarmonyLib;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    // Only the additional topsail ceiling needs intervention. Sailwind owns movement and refresh.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "MoveHeldSail")]
    internal static class TopsailMovementPatch
    {
        [HarmonyPrefix]
        private static void Prefix(ShipyardSailInstaller __instance, ref float distance)
        {
            var sail = __instance.GetCurrentSail();
            if (!sail || sail.IsInstalled())
                return;
            float rise = MastLuffCompatibility.TopsailRise(sail: sail);
            if (rise <= 0)
                return;
            var mast = __instance.GetCurrentMast();
            if (!mast)
                return;
            float maximum = MastSupport.MaximumHeight(mast: mast, rise: rise);
            distance = MastFittingGeometry.TopsailDistance(
                currentHeight: sail.GetCurrentInstallHeight(),
                distance: distance,
                luff: sail.GetScaledHeight(),
                maximumHeight: maximum
            );
        }
    }

    [HarmonyPatch(typeof(ShipyardSailInstaller), "MastNotTallEnough")]
    internal static class TopsailHeightPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Mast mast, Sail sail, ref bool __result)
        {
            if (__result || !sail || !mast)
                return;
            float rise = MastLuffCompatibility.TopsailRise(sail: sail);
            if (rise > 0)
                __result = !MastFittingGeometry.FitsTopsail(
                    luff: sail.GetScaledHeight(),
                    installHeight: sail.GetCurrentInstallHeight(),
                    maximumHeight: MastSupport.MaximumHeight(mast: mast, rise: rise)
                );
        }
    }

    // Applies the native gaff/square height exception without changing the menu category.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "CheckSailOverlap")]
    internal static class MastOverlapPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Mast mast, Sail sailToCheck, ref bool __result)
        {
            if (!__result)
                return;
            bool hasSharedSquare = false;
            foreach (var item in mast.sails)
                if (
                    item
                    && MastLuffCompatibility.SharesSquareMast(
                        first: sailToCheck,
                        second: item.GetComponent<Sail>()
                    )
                )
                    hasSharedSquare = true;
            if (!hasSharedSquare)
                return;

            // Recheck every remaining pair: a permitted square must not hide
            // an overlapping incompatible sail.
            foreach (var item in mast.sails)
            {
                var other = item ? item.GetComponent<Sail>() : null;
                if (
                    !other
                    || other == sailToCheck
                    || MastLuffCompatibility.SharesSquareMast(first: sailToCheck, second: other)
                )
                    continue;
                if (
                    (
                        sailToCheck.category == SailCategory.gaff
                        && other.category == SailCategory.square
                    )
                    || (
                        sailToCheck.category == SailCategory.square
                        && other.category == SailCategory.gaff
                    )
                )
                    continue;
                float top = sailToCheck.GetCurrentInstallHeight();
                float otherTop = other.GetCurrentInstallHeight();
                if (
                    Mathf.Max(
                        a: top - sailToCheck.GetScaledHeight(),
                        b: otherTop - other.GetScaledHeight()
                    ) <= Mathf.Min(a: top, b: otherTop)
                )
                    return;
            }
            __result = false;
        }
    }

    // The shared-mast exception must apply to both checkers, including child contacts.
    [HarmonyPatch(typeof(ShipyardSailColChecker), "OnTriggerEnter")]
    internal static class MastSailContactPatch
    {
        private static readonly AccessTools.FieldRef<ShipyardSailColChecker, Sail> CheckerSail =
            AccessTools.FieldRefAccess<ShipyardSailColChecker, Sail>(fieldName: "sail");

        [HarmonyPrefix]
        private static bool Prefix(Sail ___sail, Collider other)
        {
            if (!___sail || !other)
                return true;
            if (!other.CompareTag("SailColChecker") && !other.CompareTag("SailColCheckerSub"))
                return true;
            var checker = other.GetComponentInParent<ShipyardSailColChecker>();
            if (!checker)
                return true;
            var second = CheckerSail(checker);
            if (MastLuffCompatibility.SharesSquareMast(first: ___sail, second: second))
                return false;
            // Spars may cross staysail cloth if the luffs are separated on the same mast.
            return !MastLuffCompatibility.TryStaysailOverlap(
                    first: ___sail,
                    second: second,
                    overlap: out bool overlap
                ) || overlap;
        }
    }

    // Validate across stay/physical-mast lists even when no collision triggers touch.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "GetInstallError")]
    internal static class MastLuffInstallErrorPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail sail, Mast mast, ref bool error, ref string __result)
        {
            if (
                !string.IsNullOrEmpty(__result)
                || !MastLuffCompatibility.HasOverlap(sail: sail, mast: mast)
            )
                return;
            error = true;
            __result = "(SAILS OVERLAP)";
        }
    }
}
