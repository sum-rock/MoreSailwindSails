// Groups Staysail patches for native Sailwind behavior.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using MoreSailwindSails.Sails.FishermansStaysail.MkA;
using MoreSailwindSails.Sails.FishermansStaysail.MkB;
using MoreSailwindSails.Sails.FishermansStaysail.MkC;
using MoreSailwindSails.Stays;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail.Patches
{
    // Supplies force direction from the custom sail aerodynamic frame.
    [HarmonyPatch(typeof(Sail), "GetSailForceDirection")]
    internal static class FishermansStaysailForceDirectionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref Vector3 __result)
        {
            var rig = __instance.GetComponent<FishermansStaysailRig>();
            if (!rig || !__instance.windcenter)
                return true;
            __result = FishermansStaysailAerodynamics.ForceDirection(
                __instance.apparentWind,
                __instance.windcenter.up
            );
            return false;
        }
    }

    // Aligns the native installation collision sweep with the custom sail frame.
    [HarmonyPatch(typeof(ShipyardSailColChecker), "UpdateRotation")]
    internal static class FishermansStaysailCollisionPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(
            ShipyardSailColChecker __instance,
            Sail ___sail,
            int ___checkDelay,
            ref UnityEngine.Quaternion ___initialRot
        )
        {
            var rig = ___sail ? ___sail.GetComponent<FishermansStaysailRig>() : null;
            if (!rig || !rig.RefreshFrame())
                return true;
            // The native checker first waits above the ship for contacts to
            // clear. After that, sweep around the same mast axis as the sail.
            if (___checkDelay <= 2)
            {
                // The final step ends the sweep. Return both position and
                // rotation to neutral before native code publishes the result.
                float angle =
                    __instance.currentAngle > __instance.startMaxAngle
                        ? 0
                        : __instance.currentAngle;
                if (!rig.PositionCollisionChecker(__instance.transform, angle, out var neutral))
                    return true;
                // FixedUpdate restores initialRot after the final sweep. Preserve
                // our aligned neutral panel instead of the donor's old axes.
                ___initialRot = neutral;
            }
            return false;
        }
    }

    // Exempts the shared luff mast on the square sail's side of native sail contact checks.
    [HarmonyPatch(typeof(ShipyardSailColChecker), "OnTriggerEnter")]
    internal static class FishermansStaysailSquareCollisionPatch
    {
        private static readonly AccessTools.FieldRef<ShipyardSailColChecker, Sail> CheckerSail =
            AccessTools.FieldRefAccess<ShipyardSailColChecker, Sail>(fieldName: "sail");

        [HarmonyPrefix]
        private static bool Prefix(Sail ___sail, Collider other)
        {
            // Native staysails already ignore sail contacts. Square sails do not,
            // so their checker can block adding a staysail at the same luff mast.
            if (!___sail || ___sail.category != SailCategory.square || !other)
                return true;
            if (!other.CompareTag("SailColChecker") && !other.CompareTag("SailColCheckerSub"))
                return true;
            var checker = other.GetComponentInParent<ShipyardSailColChecker>();
            var staysail = checker ? CheckerSail(checker) : null;
            if (!staysail || !staysail.GetComponent<FishermansStaysailRig>())
                return true;

            var stayMount = staysail.transform.parent
                ? staysail.transform.parent.GetComponent<Mast>()
                : null;
            var squareMast = ___sail.transform.parent
                ? ___sail.transform.parent.GetComponent<Mast>()
                : null;
            if (
                !squareMast
                || !InterMastStay.TryResolve(mount: stayMount, pair: out var pair)
                || squareMast.GetComponentInParent<BoatRefs>() != pair.Boat
            )
                return true;

            return !pair.SharesLuffMast(squareMast);
        }
    }

    // Spars may pass through staysail cloth when their luffs are separated on the same mast.
    [HarmonyPatch(typeof(ShipyardSailColChecker), "OnTriggerEnter")]
    internal static class FishermansStaysailLuffCollisionPatch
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
            return !checker
                || !FishermansStaysailLuffCompatibility.TryOverlap(
                    first: ___sail,
                    second: CheckerSail(checker),
                    overlap: out bool overlap
                )
                || overlap;
        }
    }

    // Checks custom support geometry for the native mast-height fitting test.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "MastNotTallEnough")]
    internal static class FishermansStaysailFitPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Mast mast, Sail sail, ref bool __result)
        {
            if (!sail.GetComponent<FishermansStaysailRig>())
                return true;
            __result = FishermansStaysailRigging.InstallError(sail, mast) != null;
            return false;
        }
    }

    // Constrains native sail movement to the available staysail support span.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "MoveHeldSail")]
    internal static class FishermansStaysailMovePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ShipyardSailInstaller __instance, float distance)
        {
            var sail = __instance.GetCurrentSail();
            var rig = sail ? sail.GetComponent<FishermansStaysailRig>() : null;
            if (!rig)
                return true;
            if (sail.IsInstalled() || !rig.RefreshFrame())
                return false;
            var binding = FishermansStaysailRigging.For(sail);
            var mount = __instance.GetCurrentMast();
            float room =
                Vector3.Dot(binding.ForePoint - binding.SupportBottom, binding.ForeAxis)
                - FishermansStaysailInstallationGeometry.HeadClearance;
            float maxDrop = Mathf.Max(0, room - sail.GetScaledHeight());
            float height = Mathf.Clamp(
                sail.GetCurrentInstallHeight() + distance,
                mount.mastHeight - maxDrop,
                mount.mastHeight
            );
            sail.ChangeInstallHeight(height - sail.GetCurrentInstallHeight());
            AccessTools
                .Method(typeof(ShipyardSailInstaller), "ApplySailPosition")
                .Invoke(__instance, null);
            return false;
        }
    }

    // Prevents native refresh from restarting Cloth or the unused donor animation.
    [HarmonyPatch(typeof(ReefEffectAnimUniversal), "RefreshCloth")]
    internal static class FishermansStaysailClothRefreshPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(ReefEffectAnimUniversal __instance)
        {
            // Authored playback owns the mesh; the disabled donor animator never starts.
            return !__instance.GetComponent<FishermansStaysailRig>();
        }
    }

    // Limits native mast selection to valid custom sail supports.
    [HarmonyPatch(typeof(ShipyardUI), "SailMastCompatible")]
    internal static class FishermansStaysailMastCompatiblePatch
    {
        [HarmonyPostfix]
        private static void Postfix(GameObject sailPrefab, ref bool __result)
        {
            if (__result && sailPrefab.GetComponent<FishermansStaysailRig>())
                __result = InterMastStay.TryResolve(
                    GameState.currentShipyard.sailInstaller.GetCurrentMast(),
                    out _
                );
        }
    }

    // Reports support-geometry errors through native installation validation.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "GetInstallError")]
    internal static class FishermansStaysailInstallErrorPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail sail, Mast mast, ref bool error, ref string __result)
        {
            if (!sail.GetComponent<FishermansStaysailRig>())
                return true;
            string reason = FishermansStaysailRigging.InstallError(sail, mast);
            if (reason == null)
                return true;
            error = true;
            __result = reason;
            return false;
        }
    }

    // Validate across stay/physical-mast lists even when no collision triggers touch.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "GetInstallError")]
    internal static class FishermansStaysailLuffOverlapPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Sail sail, Mast mast, ref bool error, ref string __result)
        {
            if (
                !string.IsNullOrEmpty(__result)
                || !FishermansStaysailLuffCompatibility.HasOverlap(sail: sail, mast: mast)
            )
                return;
            error = true;
            __result = "(SAILS OVERLAP)";
        }
    }

    // Reports custom sail height from its posed geometry and scale.
    [HarmonyPatch(typeof(Sail), "GetScaledHeight")]
    internal static class FishermansStaysailMastHeightPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Sail __instance, ref float __result)
        {
            var rig = __instance.GetComponent<FishermansStaysailRig>();
            if (!rig || rig.Corners == null)
                return true;
            __result = -rig.Corners[2].x * __instance.cloth.transform.parent.localScale.x;
            return false;
        }
    }

    // The sail supplies its own upper guides, even when the mount has no native halyard guide.
    [HarmonyPatch(typeof(Mast), nameof(Mast.UpdateControllerAttachments))]
    internal static class FishermansStaysailGuidePatch
    {
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> Transpiler(
            IEnumerable<CodeInstruction> instructions
        )
        {
            var code = instructions.ToList();
            var guide = typeof(SailConnections).GetField(
                nameof(SailConnections.mastReefAttachment)
            );
            int index = code.FindIndex(i => i.opcode == OpCodes.Ldfld && Equals(i.operand, guide));
            if (
                index < 0
                || index + 1 >= code.Count
                || !Equals(
                    code[index + 1].operand,
                    typeof(UnityEngine.Object).GetMethod("op_Implicit")
                )
            )
                throw new InvalidOperationException("Native mast reef guide check changed.");
            code[index].opcode = OpCodes.Call;
            code[index].operand = typeof(FishermansStaysailGuidePatch).GetMethod(
                nameof(NativeGuide),
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic
            );
            return code;
        }

        private static Transform NativeGuide(SailConnections connections) =>
            connections.GetComponent<FishermansStaysailRig>()
                ? null
                : connections.mastReefAttachment;
    }

    // Rejects removal of parts supporting installed custom sails.
    [HarmonyPatch(typeof(BoatCustomParts), "CanUninstall")]
    internal static class FishermansStaysailSupportRemovalPatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            BoatCustomParts __instance,
            int partIndex,
            int optionIndex,
            ref bool __result,
            ref string dependentOptionNames
        )
        {
            var option = __instance.availableParts[partIndex].partOptions[optionIndex];
            if (
                !__instance
                    .GetComponentsInChildren<FishermansStaysailRigging>(true)
                    .Any(r => r.DependsOn(option))
            )
                return;
            __result = false;
            dependentOptionNames = ": supports a Fisherman's Staysail; remove the sail first.";
        }
    }

    // Keeps occupied support parts active during native option previews.
    [HarmonyPatch(typeof(BoatPart), "SetOptionEnabled")]
    internal static class FishermansStaysailSupportPreviewPatch
    {
        [HarmonyPrefix]
        private static void Prefix(BoatPart __instance, int i, ref bool state)
        {
            if (state)
                return;
            var option = __instance.partOptions[i];
            var boat = option.GetComponentInParent<BoatRefs>();
            if (
                boat
                && boat.GetComponentsInChildren<FishermansStaysailRigging>(true)
                    .Any(r => r.DependsOn(option))
            )
                state = true;
        }
    }

    // Invalidates custom rigging when native boat parts refresh.
    [HarmonyPatch(typeof(BoatCustomParts), "RefreshParts")]
    internal static class FishermansStaysailPartsRefreshPatch
    {
        [HarmonyPostfix]
        internal static void Postfix(BoatCustomParts __instance)
        {
            foreach (var rig in __instance.GetComponentsInChildren<FishermansStaysailRigging>(true))
                rig.Invalidate();
        }
    }

    // Refreshes feature state when native shipyard order previews change.
    [HarmonyPatch(typeof(BoatCustomParts), "RefreshPartsWithOrder")]
    internal static class FishermansStaysailOrderRefreshPatch
    {
        [HarmonyPostfix]
        private static void Postfix(BoatCustomParts __instance) =>
            FishermansStaysailPartsRefreshPatch.Postfix(__instance);
    }

    // Adds registered custom sails to native shipyard selections.
    [HarmonyPatch(typeof(Shipyard), "Awake")]
    internal static class FishermansStaysailShipyardPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Shipyard __instance)
        {
            FishermansStaysailMkA.AddToShipyard(__instance);
            FishermansStaysailMkB.AddToShipyard(__instance);
            FishermansStaysailMkC.AddToShipyard(__instance);
        }
    }

    // Adds custom sails when documents open after an early shipyard awakening.
    [HarmonyPatch(typeof(Shipyard), "ActivateDocuments")]
    internal static class FishermansStaysailShipyardFallbackPatch
    {
        // Covers shipyards that awakened before PrefabsDirectory.Start.
        [HarmonyPrefix]
        private static void Prefix(Shipyard __instance)
        {
            FishermansStaysailMkA.AddToShipyard(__instance);
            FishermansStaysailMkB.AddToShipyard(__instance);
            FishermansStaysailMkC.AddToShipyard(__instance);
        }
    }

    // Keeps native sway within fitted travel without imposing a fixed trim cap.
    [HarmonyPatch(typeof(JibAngleMaster), "Update")]
    internal static class FishermansStaysailTravelPatch
    {
        [HarmonyPostfix]
        private static void Postfix(JibAngleMaster __instance, Sail ___sail)
        {
            if (!___sail || !___sail.GetComponent<FishermansStaysailRig>())
                return;
            var hinge = __instance.sailHinge;
            var limits = hinge.limits;
            float min = limits.min,
                max = limits.max;
            // ApplySway runs inside native Update after the sheet limits are
            // assigned. Bound its final result, including stale sheet values,
            // without changing the sail pose or resetting Cloth.
            FishermansStaysailTravel.ConstrainHinge(
                ref min,
                ref max,
                ___sail.minAngle,
                ___sail.maxAngle
            );
            limits.min = min;
            limits.max = max;
            hinge.limits = limits;
        }
    }

    // Applies initial custom sail size and placement after native and optional SE initialization.
    [HarmonyPatch(typeof(ShipyardSailInstaller), "AddNewSail")]
    internal static class FishermansStaysailNewSailPatch
    {
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        private static void Postfix(ShipyardSailInstaller __instance, GameObject sailObject)
        {
            var rig = sailObject.GetComponent<FishermansStaysailRig>();
            if (!rig)
                return;
            var mast = __instance.GetCurrentMast();
            var sail = rig.Sail;
            // Native AddNewSail chooses the shipyard's first palette entry.
            // Use the existing white swatch for this sail's initial selection.
            sail.ChangeSailColor(FishermansStaysailAppearance.WhiteColorIndex);
            // Only new shipyard selections get the smaller initial size.
            // Loaded sails continue to restore their saved SE dimensions.
            sail.LoadScale(y: 0.5f, z: 0.5f);
            sail.ChangeInstallHeight(mast.mastHeight - sail.GetCurrentInstallHeight());
            sail.UpdateInstallPosition();
            sail.currentUnroll = 1f;
            rig.RefreshFrame();
            mast.UpdateControllerAttachments();
            ShipyardUI.instance.UpdateDescriptionText();
            GameState.currentShipyard.UpdateOrder();
        }
    }

    // Registers custom prefabs from the native donor after optional SE initialization.
    [HarmonyPatch(typeof(PrefabsDirectory), "Start")]
    internal static class FishermansStaysailRegistrationPatch
    {
        // When installed, let SE initialize donors first. Register before
        // All Sails captures the prefab array for its cached menu pages.
        [HarmonyPostfix]
        [HarmonyAfter("com.nandbrew.shipyardexpansion")]
        [HarmonyBefore("NatoriusG.AllSailsAllShipyards")]
        private static void Postfix(PrefabsDirectory __instance)
        {
            FishermansStaysailMkA.Register(__instance);
            FishermansStaysailMkB.Register(__instance);
            FishermansStaysailMkC.Register(__instance);
        }
    }
}
