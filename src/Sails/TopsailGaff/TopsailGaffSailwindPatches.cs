// Integrates gaff fitting, native rigging and sailing physics with Sailwind.
using HarmonyLib;
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.TopsailGaff.Bakes;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff.Patches
{
    [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
    internal static class TopsailGaffRegistrationPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        [HarmonyBefore("NatoriusG.AllSailsAllShipyards")]
        private static void Postfix(PrefabsDirectory __instance)
        {
            TopsailGaffMkA.Register(directory: __instance);
            TopsailGaffMkAR.Register(directory: __instance);
            TopsailGaffMkB.Register(directory: __instance);
            TopsailGaffMkBR.Register(directory: __instance);
            TopsailGaffMkC.Register(directory: __instance);
            TopsailGaffMkCR.Register(directory: __instance);
            TopsailGaffMkD.Register(directory: __instance);
            TopsailGaffMkDR.Register(directory: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "Awake")]
    internal static class TopsailGaffShipyardPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Shipyard __instance)
        {
            TopsailGaffMkA.AddToShipyard(shipyard: __instance);
            TopsailGaffMkAR.AddToShipyard(shipyard: __instance);
            TopsailGaffMkB.AddToShipyard(shipyard: __instance);
            TopsailGaffMkBR.AddToShipyard(shipyard: __instance);
            TopsailGaffMkC.AddToShipyard(shipyard: __instance);
            TopsailGaffMkCR.AddToShipyard(shipyard: __instance);
            TopsailGaffMkD.AddToShipyard(shipyard: __instance);
            TopsailGaffMkDR.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(Shipyard), "ActivateDocuments")]
    internal static class TopsailGaffShipyardFallbackPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Shipyard __instance)
        {
            TopsailGaffMkA.AddToShipyard(shipyard: __instance);
            TopsailGaffMkAR.AddToShipyard(shipyard: __instance);
            TopsailGaffMkB.AddToShipyard(shipyard: __instance);
            TopsailGaffMkBR.AddToShipyard(shipyard: __instance);
            TopsailGaffMkC.AddToShipyard(shipyard: __instance);
            TopsailGaffMkCR.AddToShipyard(shipyard: __instance);
            TopsailGaffMkD.AddToShipyard(shipyard: __instance);
            TopsailGaffMkDR.AddToShipyard(shipyard: __instance);
        }
    }

    [HarmonyPatch(typeof(ShipyardSailInstaller), "AddNewSail")]
    internal static class TopsailGaffNewSailPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(ShipyardSailInstaller __instance, GameObject sailObject)
        {
            var rig = sailObject.GetComponent<TopsailGaffRig>();
            if (!rig)
                return;
            var sail = rig.Sail;
            MastSailFitting.InitializePreview(sail: sail);
            MastSailFitting.PlaceNewSail(installer: __instance, sail: sail, rise: rig.TopsailRise);
        }
    }

    [HarmonyPatch(typeof(Sail), "UpdateInstallPosition")]
    internal static class TopsailGaffPositionPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(Sail __instance) =>
            __instance.GetComponent<TopsailGaffRig>()?.Refresh();
    }

    [HarmonyPatch(typeof(Sail), "GetScaledHeight")]
    internal static class TopsailGaffHeightPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<TopsailGaffRig>();
            if (!rig)
                return true;
            __result = TopsailGaffFittingGeometry.BaseLuff * rig.ScaleRoot.localScale.y;
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "ChangeScale")]
    internal static class TopsailGaffScalePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, float changeY, float changeZ)
        {
            var rig = __instance.GetComponent<TopsailGaffRig>();
            if (!rig)
                return true;
            rig.ChangeScale(height: changeY, width: changeZ);
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailArea")]
    internal static class TopsailGaffAreaPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<TopsailGaffRig>();
            if (!rig)
                return true;
            __result = rig.BaseArea * rig.ScaleRoot.localScale.y * rig.ScaleRoot.localScale.z;
            return false;
        }
    }

    [HarmonyPatch(typeof(ShipyardSailColChecker), "UpdateRotation")]
    internal static class TopsailGaffCollisionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            ShipyardSailColChecker __instance,
            Sail ___sail,
            int ___checkDelay,
            ref Quaternion ___initialRot
        )
        {
            var rig = ___sail ? ___sail.GetComponent<TopsailGaffRig>() : null;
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
    internal static class TopsailGaffColorPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(Sail __instance) =>
            __instance.GetComponent<TopsailGaffRig>()?.SyncColor();
    }

    [HarmonyPatch(typeof(ReefEffectAnimUniversal), "RefreshCloth")]
    internal static class TopsailGaffClothRefreshPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ReefEffectAnimUniversal __instance) =>
            !__instance.GetComponent<TopsailGaffRig>();
    }

    [HarmonyPatch(typeof(Sail), "Update")]
    internal static class TopsailGaffUpdatePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance)
        {
            var rig = __instance.GetComponent<TopsailGaffRig>();
            return !rig || rig.PrepareSailing();
        }
    }

    [HarmonyPatch(typeof(Sail), "FixedUpdate")]
    internal static class TopsailGaffPhysicsPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance)
        {
            var rig = __instance.GetComponent<TopsailGaffRig>();
            if (!rig)
                return true;
            if (!rig.PrepareSailing())
                return false;
            // FixedUpdate may precede Update after placement recovery or loading.
            // Recompute native force before applying it, never reuse a stale trim.
            TopsailGaffPhysics.Refresh(sail: __instance);
            return true;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetSailForceDirection")]
    internal static class TopsailGaffForceDirectionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref Vector3 __result)
        {
            if (!__instance.GetComponent<TopsailGaffRig>())
                return true;
            __result = TopsailGaffSailingGeometry.ForceDirection(
                wind: __instance.apparentWind,
                normal: __instance.windcenter.up
            );
            return false;
        }
    }

    [HarmonyPatch(typeof(Sail), "GetCapturedForceFraction")]
    internal static class TopsailGaffCapturedForcePatch
    {
        // Clearing a closed sail's force caches makes the native fraction 0/0.
        // Keep propulsion at zero while exposing a finite reading to HUD consumers.
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result) =>
            __result = FiniteFraction(
                gaff: __instance.GetComponent<TopsailGaffRig>(),
                fraction: __result
            );

        internal static float FiniteFraction(bool gaff, float fraction) =>
            gaff && (float.IsNaN(fraction) || float.IsInfinity(fraction)) ? 0 : fraction;
    }

    [HarmonyPatch(typeof(Sail), "GetRealSailPower")]
    internal static class TopsailGaffPowerPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<TopsailGaffRig>();
            if (rig)
                __result *= rig.ReefPowerMultiplier;
        }
    }
}
