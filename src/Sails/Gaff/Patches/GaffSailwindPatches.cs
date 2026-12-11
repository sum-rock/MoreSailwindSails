// Integrates gaff fitting, paired sheets and native sailing physics with Sailwind.
using HarmonyLib;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.Gaff.MkA;
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff.Patches
{
    [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
    internal static class GaffRegistrationPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        [HarmonyBefore("NatoriusG.AllSailsAllShipyards")]
        private static void Postfix(PrefabsDirectory __instance)
        {
            TopsailGaffMkA.Register(directory: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "Awake")]
    internal static class GaffShipyardPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Shipyard __instance)
        {
            TopsailGaffMkA.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "ActivateDocuments")]
    internal static class GaffShipyardFallbackPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Shipyard __instance)
        {
            TopsailGaffMkA.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(ShipyardSailInstaller), "AddNewSail")]
    internal static class GaffNewSailPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(ShipyardSailInstaller __instance, GameObject sailObject)
        {
            var rig = sailObject.GetComponent<GaffRig>();
            if (!rig)
                return;
            var sail = rig.Sail;
            var mast = __instance.GetCurrentMast();
            // Start new previews open; subsequent shipyard furl actions own deployment.
            sail.currentUnroll = 1;
            sail.ChangeSailColor(newColor: 11);
            sail.LoadScale(y: 1, z: 1);
            sail.ChangeInstallHeight(
                changeValue: Mathf.Min(
                    a: mast.mastHeight,
                    b: GaffMastSupport.Height(mast: mast) - rig.TopsailRise
                ) - sail.GetCurrentInstallHeight()
            );
            sail.UpdateInstallPosition();
            mast.UpdateControllerAttachments();
            __instance.RecheckAllSailsCols();
            ShipyardUI.instance.UpdateDescriptionText();
            GameState.currentShipyard.UpdateOrder();
        }
    }

    // Preserve native errors while rejecting unsupported topsails at any fitted position.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "MastNotTallEnough")]
    internal static class GaffMastHeightPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Mast mast, Sail sail, ref bool __result)
        {
            var rig = sail.GetComponent<GaffRig>();
            if (!rig || rig.Data == null || !rig.Data.HasTopsail)
                return;
            __result |= !GaffFittingGeometry.FitsMast(
                luff: sail.GetScaledHeight(),
                rise: rig.TopsailRise,
                installHeight: sail.GetCurrentInstallHeight(),
                mastHeight: mast.mastHeight,
                supportHeight: GaffMastSupport.Height(mast: mast)
            );
        }
    }

    [HarmonyPatch(typeof(Sail), "UpdateInstallPosition")]
    internal static class GaffPositionPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(Sail __instance) =>
            __instance.GetComponent<GaffRig>()?.Refresh();
    }

    [HarmonyPatch(typeof(Sail), "GetScaledHeight")]
    internal static class GaffHeightPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<GaffRig>();
            if (!rig)
                return true;
            __result = rig.BaseLuff * rig.ScaleRoot.localScale.y;
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "ChangeScale")]
    internal static class GaffScalePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, float changeY, float changeZ)
        {
            var rig = __instance.GetComponent<GaffRig>();
            if (!rig)
                return true;
            rig.ChangeScale(height: changeY, width: changeZ);
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailArea")]
    internal static class GaffAreaPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<GaffRig>();
            if (!rig)
                return true;
            __result = rig.BaseArea * rig.ScaleRoot.localScale.y * rig.ScaleRoot.localScale.z;
            return false;
        }
    }

    [HarmonyPatch(typeof(ShipyardSailColChecker), "UpdateRotation")]
    internal static class GaffCollisionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            ShipyardSailColChecker __instance,
            Sail ___sail,
            int ___checkDelay,
            ref Quaternion ___initialRot
        )
        {
            var rig = ___sail ? ___sail.GetComponent<GaffRig>() : null;
            if (!rig)
                return true;
            if (___checkDelay <= 2)
            {
                float angle =
                    __instance.currentAngle > __instance.startMaxAngle
                        ? 0
                        : __instance.currentAngle;
                rig.PositionCollisionChecker(target: __instance, angle: angle);
                ___initialRot = Quaternion.identity;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "ChangeSailColor")]
    internal static class GaffColorPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(Sail __instance) =>
            __instance.GetComponent<GaffRig>()?.SyncColor();
    }

    [HarmonyPatch(typeof(ReefEffectAnimUniversal), "RefreshCloth")]
    internal static class GaffClothRefreshPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ReefEffectAnimUniversal __instance) =>
            !__instance.GetComponent<GaffRig>();
    }

    [HarmonyPatch(typeof(Sail), "Update")]
    internal static class GaffUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance)
        {
            var rig = __instance.GetComponent<GaffRig>();
            return !rig || rig.PrepareSailing();
        }
    }

    [HarmonyPatch(typeof(Sail), "FixedUpdate")]
    internal static class GaffPhysicsPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance)
        {
            var rig = __instance.GetComponent<GaffRig>();
            if (!rig)
                return true;
            if (!rig.PrepareSailing())
                return false;
            // FixedUpdate may precede Update after placement recovery or loading.
            // Recompute native force before applying it, never reuse a stale trim.
            GaffPhysics.Refresh(sail: __instance);
            return true;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailForceDirection")]
    internal static class GaffForceDirectionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref Vector3 __result)
        {
            if (!__instance.GetComponent<GaffRig>())
                return true;
            __result = GaffSailingGeometry.ForceDirection(
                wind: __instance.apparentWind,
                normal: __instance.windcenter.up
            );
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetCapturedForceFraction")]
    internal static class GaffCapturedForcePatch
    {
        // Clearing a closed sail's force caches makes the native fraction 0/0.
        // Keep propulsion at zero while exposing a finite reading to HUD consumers.
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result) =>
            __result = FiniteFraction(gaff: __instance.GetComponent<GaffRig>(), fraction: __result);

        internal static float FiniteFraction(bool gaff, float fraction) =>
            gaff && (float.IsNaN(fraction) || float.IsInfinity(fraction)) ? 0 : fraction;
    }

    [HarmonyPatch(typeof(Sail), "GetRealSailPower")]
    internal static class GaffPowerPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<GaffRig>();
            if (rig)
                __result *= rig.ReefPowerMultiplier;
        }
    }

    [HarmonyPatch(typeof(JibAngleMaster), "ResetHingeRestingRot")]
    internal static class GaffHingeResetPatch
    {
        // Mast schedules this native reset after attachment. The rig has already set
        // its own neutral pivot; toggling it again would retire freshly placed sheets.
        // The delayed callback can outlive its component, so check Unity lifetime first.
        [HarmonyPrefix]
        private static bool Prefix(JibAngleMaster __instance) =>
            __instance && !__instance.GetComponent<GaffRig>();
    }

    [HarmonyPatch(typeof(JibAngleMaster), "Update")]
    internal static class GaffSheetLimitsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(JibAngleMaster __instance)
        {
            var rig = __instance.GetComponent<GaffRig>();
            if (!rig || rig.Sail.minAngle >= rig.Sail.maxAngle)
                return;
            // Native jib sway extends its limits. Gaff hardware must remain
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

    [HarmonyPatch(typeof(ShipyardSailInstaller), "MoveHeldSail")]
    internal static class GaffMovementPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ShipyardSailInstaller __instance, float distance)
        {
            var sail = __instance.GetCurrentSail();
            var rig = sail ? sail.GetComponent<GaffRig>() : null;
            var mast = __instance.GetCurrentMast();
            if (!rig || !mast)
                return true;
            if (sail.IsInstalled())
                return false;
            float maximum = Mathf.Min(
                a: mast.mastHeight,
                b: GaffMastSupport.Height(mast: mast) - rig.TopsailRise
            );
            float minimum = Mathf.Min(a: sail.GetScaledHeight(), b: maximum);
            float next = Mathf.Clamp(
                value: sail.GetCurrentInstallHeight() + distance,
                min: minimum,
                max: maximum
            );
            sail.ChangeInstallHeight(changeValue: next - sail.GetCurrentInstallHeight());
            sail.UpdateInstallPosition();
            mast.UpdateSailOrder();
            mast.UpdateControllerAttachments();
            ShipyardUI.instance.UpdateMastSailsList();
            ShipyardUI.instance.UpdateButtonSelections();
            __instance.RecheckAllSailsCols();
            GameState.currentShipyard.UpdateOrder();
            return false;
        }
    }
}
