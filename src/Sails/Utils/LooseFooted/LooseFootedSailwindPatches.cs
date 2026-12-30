// Applies the same hinge, sheet, fitting and force gates to both loose-footed families.
using HarmonyLib;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.LooseFooted.Patches
{
    [HarmonyPatch(typeof(ShipyardSailInstaller), "AddNewSail")]
    internal static class LooseFootedNewSailPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(ShipyardSailInstaller __instance, GameObject sailObject)
        {
            var rig = sailObject.GetComponent<LooseFootedRig>();
            if (!rig)
                return;
            var sail = rig.Sail;
            MastSailFitting.InitializePreview(sail: sail);
            MastSailFitting.PlaceNewSail(installer: __instance, sail: sail, rise: rig.TopsailRise);
        }
    }

    [HarmonyPatch(typeof(Sail), "UpdateInstallPosition")]
    internal static class LooseFootedPositionPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(Sail __instance) =>
            __instance.GetComponent<LooseFootedRig>()?.Refresh();
    }

    [HarmonyPatch(typeof(Sail), "GetScaledHeight")]
    internal static class LooseFootedHeightPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<LooseFootedRig>();
            if (!rig)
                return true;
            __result = rig.BaseLuff * rig.ScaleRoot.localScale.y;
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "ChangeScale")]
    internal static class LooseFootedScalePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, float changeY, float changeZ)
        {
            var rig = __instance.GetComponent<LooseFootedRig>();
            if (!rig)
                return true;
            rig.ChangeScale(height: changeY, width: changeZ);
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailArea")]
    internal static class LooseFootedAreaPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<LooseFootedRig>();
            if (!rig)
                return true;
            __result = rig.BaseArea * rig.ScaleRoot.localScale.y * rig.ScaleRoot.localScale.z;
            return false;
        }
    }

    [HarmonyPatch(typeof(ShipyardSailColChecker), "UpdateRotation")]
    internal static class LooseFootedCollisionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            ShipyardSailColChecker __instance,
            Sail ___sail,
            int ___checkDelay,
            ref Quaternion ___initialRot
        )
        {
            var rig = ___sail ? ___sail.GetComponent<LooseFootedRig>() : null;
            if (!rig)
                return true;
            if (
                MastSailFitting.TrySweep(
                    checker: __instance,
                    delay: ___checkDelay,
                    angle: out float angle
                )
            )
            {
                rig.PositionCollisionChecker(target: __instance, angle: angle);
                ___initialRot = Quaternion.identity;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "ChangeSailColor")]
    internal static class LooseFootedColorPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(Sail __instance) =>
            __instance.GetComponent<LooseFootedRig>()?.SyncColor();
    }

    [HarmonyPatch(typeof(ReefEffectAnimUniversal), "RefreshCloth")]
    internal static class LooseFootedClothRefreshPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ReefEffectAnimUniversal __instance) =>
            !__instance.GetComponent<LooseFootedRig>();
    }

    [HarmonyPatch(typeof(Sail), "Update")]
    internal static class LooseFootedUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance)
        {
            var rig = __instance.GetComponent<LooseFootedRig>();
            return !rig || rig.PrepareSailing();
        }
    }

    [HarmonyPatch(typeof(Sail), "FixedUpdate")]
    internal static class LooseFootedPhysicsPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance)
        {
            var rig = __instance.GetComponent<LooseFootedRig>();
            if (!rig)
                return true;
            if (!rig.PrepareSailing())
                return false;
            // FixedUpdate may precede Update after placement recovery or loading.
            // Recompute native force before applying it, never reuse a stale trim.
            LooseFootedPhysics.Refresh(sail: __instance);
            return true;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailForceDirection")]
    internal static class LooseFootedForceDirectionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref Vector3 __result)
        {
            if (!__instance.GetComponent<LooseFootedRig>())
                return true;
            __result = SailBillow.ForceDirection(
                wind: __instance.apparentWind,
                normal: __instance.windcenter.up
            );
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetCapturedForceFraction")]
    internal static class LooseFootedCapturedForcePatch
    {
        // Clearing a closed sail's force caches makes the native fraction 0/0.
        // Keep propulsion at zero while exposing a finite reading to HUD consumers.
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result) =>
            __result = FiniteFraction(
                looseFooted: __instance.GetComponent<LooseFootedRig>(),
                fraction: __result
            );

        internal static float FiniteFraction(bool looseFooted, float fraction) =>
            looseFooted && (float.IsNaN(fraction) || float.IsInfinity(fraction)) ? 0 : fraction;
    }

    [HarmonyPatch(typeof(JibAngleMaster), "ResetHingeRestingRot")]
    internal static class LooseFootedHingeResetPatch
    {
        // Mast schedules this native reset after attachment. The rig has already set
        // its own neutral pivot; toggling it again would retire freshly placed sheets.
        // The delayed callback can outlive its component, so check Unity lifetime first.
        [HarmonyPrefix]
        private static bool Prefix(JibAngleMaster __instance) =>
            __instance && !__instance.GetComponent<LooseFootedRig>();
    }

    [HarmonyPatch(typeof(JibAngleMaster), "Update")]
    internal static class LooseFootedSheetLimitsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(JibAngleMaster __instance)
        {
            var rig = __instance.GetComponent<LooseFootedRig>();
            if (!rig || rig.Sail.minAngle >= rig.Sail.maxAngle)
                return;
            // Native jib sway extends its limits. LooseFooted hardware must remain
            // inside the clearance angles established by the shipyard sweep.
            var hinge = __instance.sailHinge;
            var limits = hinge.limits;
            limits.min = Mathf.Clamp(
                value: limits.min,
                min: rig.Sail.minAngle,
                max: rig.Sail.maxAngle
            );
            limits.max = Mathf.Clamp(value: limits.max, min: limits.min, max: rig.Sail.maxAngle);
            hinge.limits = limits;
        }
    }
}
