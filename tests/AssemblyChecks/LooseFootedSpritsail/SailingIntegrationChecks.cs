// Verifies native physics contracts, control lifecycle and save-compatible sailing integration.
using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.LooseFootedSpritsail;

internal static class SailingIntegrationChecks
{
    private const BindingFlags All =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    internal static void Run(Assembly assembly)
    {
        Type Find(string name) =>
            assembly.GetType(name: "MoreSailwindSails." + name, throwOnError: true);
        Type Family(string name) => Find(name: "Sails.LooseFootedSpritsail." + name);
        var fractionPatch = Family(name: "Patches.SpritsailCapturedForcePatch");
        var finiteFraction = fractionPatch.GetMethod(name: "FiniteFraction", bindingAttr: All);
        foreach (bool spritsail in new[] { false, true })
        foreach (
            float value in new[]
            {
                float.NaN,
                float.PositiveInfinity,
                float.NegativeInfinity,
                0f,
                0.5f,
                1f,
            }
        )
        {
            float actual = (float)
                finiteFraction.Invoke(obj: null, parameters: new object[] { spritsail, value });
            float expected =
                spritsail && (float.IsNaN(value) || float.IsInfinity(value)) ? 0 : value;
            Check(
                actual.Equals(expected),
                "Force fractions must sanitize only undefined spritsail readings."
            );
        }
        var fractionTarget = Family(name: "LooseFootedSpritsailRig")
            .GetField(name: "Sail", bindingAttr: All)
            .FieldType.GetMethod(name: "GetCapturedForceFraction", bindingAttr: All);
        Check(
            fractionTarget != null
                && fractionTarget.ReturnType == typeof(float)
                && fractionTarget.GetParameters().Length == 0,
            "Installed captured-force query must retain its patchable signature."
        );
        var rig = Family(name: "LooseFootedSpritsailRig");
        var geometry = Family(name: "LooseFootedSpritsailClothGeometry");
        var sailing = Family(name: "LooseFootedSpritsailSailingGeometry");
        Check(
            rig.GetMethod(name: "RefreshAerodynamics", bindingAttr: All) == null
                && sailing.GetMethod(name: "TryWindFrame", bindingAttr: All) == null
                && geometry.GetProperty(name: "AreaCenter", bindingAttr: All) == null,
            "Dynamic spritsail windframe and centroid calculations must be removed."
        );
        var sensorUpdate = rig.GetMethod(name: "UpdateWindCenter", bindingAttr: All);
        var sensorCalls = CalledMethods(method: sensorUpdate).ToArray();
        var sensorFields = Instructions(method: sensorUpdate)
            .Select(i => i.Operand)
            .OfType<FieldInfo>()
            .ToArray();
        Check(
            sensorCalls.Any(m => m.Name == "get_TopsailVisible")
                && sensorCalls.Any(m => m.Name == "set_localPosition")
                && sensorCalls.Any(m => m.Name == "set_localRotation")
                && sensorFields.Any(f => f.Name == "mainWindCenterActive")
                && sensorFields.Any(f => f.Name == "mainWindCenter")
                && sensorFields.Any(f => f.Name == "windCenter")
                && !sensorCalls.Any(m =>
                    m.Name
                        is "FitWindCenter"
                            or "LookRotation"
                            or "TransformPoint"
                            or "SetPositionAndRotation"
                ),
            "Sensor switching must use cached local poses and the existing topsail state."
        );
        var sensorInstructions = Instructions(method: sensorUpdate).ToArray();
        int setter = Array.FindIndex(
            sensorInstructions,
            i => i.Operand is MethodInfo m && m.Name == "set_localPosition"
        );
        Check(
            sensorInstructions.Take(setter).Any(i => i.Code.FlowControl == FlowControl.Cond_Branch)
                && sensorInstructions.Take(setter).Any(i => i.Code == OpCodes.Ret),
            "Unchanged topsail state must return without rewriting the sensor transform."
        );
        foreach (var method in rig.GetMethods(bindingAttr: All | BindingFlags.DeclaredOnly))
            if (method.Name != "Refresh")
                Check(
                    !CalledMethods(method: method).Any(m => m.Name == "FitWindCenter"),
                    "Sensor poses must be fitted only when the fitting changes."
                );
        Check(
            Calls(type: rig, method: "get_ReefPowerMultiplier", called: "get_AreaFraction")
                && Calls(type: geometry, method: "Pose", called: "ProjectedArea"),
            "Fixed windcenters must preserve the existing projected-area reefing reduction."
        );

        var powerPatch = Family(name: "Patches.SpritsailPowerPatch");
        Check(
            CalledMethods(method: powerPatch.GetMethod(name: "Postfix", bindingAttr: All))
                .Any(m =>
                    m.Name == "GetComponent"
                    && m.IsGenericMethod
                    && m.GetGenericArguments().Contains(rig)
                )
                && Calls(type: powerPatch, method: "Postfix", called: "get_TackPowerMultiplier")
                && Calls(type: rig, method: "get_TackPowerMultiplier", called: "TransformVector")
                && Calls(
                    type: rig,
                    method: "get_TackPowerMultiplier",
                    called: "TackPowerMultiplier"
                )
                && Calls(type: powerPatch, method: "Postfix", called: "get_ReefPowerMultiplier"),
            "Spritsail power must combine reefing with the mirrored frame's tack penalty."
        );
        var rigging = Family(name: "LooseFootedSpritsailRigging");
        var physics = Family(name: "LooseFootedSpritsailPhysics");
        var prefab = Family(name: "LooseFootedSpritsailPrefab");
        var contract = Find(name: "Controls.ISailControlRig");
        Check(
            contract.IsAssignableFrom(c: rigging),
            "Spritsail sheets must use shared reservations."
        );
        var request = rigging.GetMethod(name: "TryGetControlRequest", bindingAttr: All);
        Check(
            !CalledMethods(method: request).Any(m => m.Name == "IsInstalled")
                && CalledMethods(method: request).Any(m => m.Name == "get_isActiveAndEnabled")
                && CalledMethods(method: request).Any(m => m.Name == "get_activeInHierarchy"),
            "Active mast-bound previews must be eligible for shared controls before installation."
        );
        var requestFields = Instructions(method: request)
            .Where(i => i.Code == OpCodes.Stfld)
            .Select(i => i.Operand)
            .OfType<FieldInfo>()
            .Select(f => f.Name)
            .ToArray();
        Check(
            requestFields.Contains("Left")
                && requestFields.Contains("Right")
                && requestFields.Contains("SourceMast")
                && requestFields.Contains("FittedSheetSpan")
                && requestFields.Contains("Reef"),
            "Spritsails must request paired sheets and an independent halyard."
        );
        Check(
            Calls(type: rig, method: "PrepareSailing", called: "get_SheetsReady")
                && Calls(type: rig, method: "PrepareSailing", called: "IsInstalled")
                && Calls(type: rig, method: "PrepareSailing", called: "Clear")
                && Calls(type: rig, method: "PrepareSailing", called: "UpdateBodyMotion")
                && !Calls(type: rig, method: "PrepareSailing", called: "ResetToNeutral"),
            "Unavailable sheets and previews must clear force without parking a body joined to the boat."
        );
        Check(
            Instructions(method: rig.GetMethod(name: "PrepareSailing", bindingAttr: All))
                .Any(i => i.Operand is FieldInfo f && f.Name == "currentShipyard"),
            "Shipyard previews must not apply sail force."
        );
        var gate = Family(name: "Patches.SpritsailPhysicsPatch")
            .GetMethod(name: "Prefix", bindingAttr: All);
        var gateCalls = CalledMethods(method: gate).ToArray();
        Check(
            Array.FindIndex(array: gateCalls, match: m => m.Name == "PrepareSailing")
                < Array.FindIndex(
                    array: gateCalls,
                    match: m => m.DeclaringType == physics && m.Name == "Refresh"
                ),
            "Every admitted physics step must refresh force after checking readiness."
        );
        Check(
            Calls(type: rig, method: "Refresh", called: "set_anchor")
                && Calls(type: rig, method: "Refresh", called: "set_axis")
                && Calls(type: rig, method: "Refresh", called: "set_connectedAnchor")
                && Calls(type: rig, method: "Refresh", called: "InverseTransformPoint"),
            "Hinge pivots must use the measured mast and the boat's connected-body coordinates."
        );
        Check(
            Instructions(method: rig.GetMethod(name: "UpdatePlate", bindingAttr: All))
                .Any(i => i.Operand is FieldInfo f && f.Name == "neutralWorld")
                && !Calls(type: rig, method: "UpdatePlate", called: "get_localToWorldMatrix"),
            "The plate must use the neutral mast frame, not the rotating sail frame."
        );
        Check(
            Calls(type: rig, method: "Refresh", called: "FitWindCenter")
                && Calls(
                    type: Find("Sails.Utils.Fitting.MastSailFitting"),
                    method: "PositionCollisionChecker",
                    called: "PivotRotation"
                ),
            "Aerodynamics and collision travel must use the custom fitted geometry."
        );

        foreach (string update in new[] { "Refresh", "LateUpdate", "PrepareSailing" })
        {
            var calls = CalledMethods(method: rig.GetMethod(name: update, bindingAttr: All))
                .ToArray();
            int pose = Array.FindLastIndex(
                array: calls,
                match: m =>
                    m.DeclaringType == Family(name: "LooseFootedSpritsailCloth")
                    && m.Name == "Refresh"
            );
            int center = Array.FindLastIndex(
                array: calls,
                match: m => m.Name == "UpdateWindCenter"
            );
            Check(
                pose >= 0 && center > pose,
                "Fitting, visuals and physics must select the fixed sensor after topsail visibility updates."
            );
        }

        foreach (string lifecycle in new[] { "OnDisable", "OnDestroy" })
        {
            var calls = CalledMethods(method: rigging.GetMethod(name: lifecycle, bindingAttr: All))
                .ToArray();
            Check(
                calls.Any(m => m.Name == "HideControls")
                    && !calls.Any(m => m.Name is "ReleaseControls" or "Retire" or "Unregister"),
                "Spritsail " + lifecycle + " must not reparent controllers during teardown."
            );
        }
        var hidden = CalledMethods(
                method: rigging.GetMethod(name: "HideControls", bindingAttr: All)
            )
            .ToArray();
        Check(
            hidden.Any(m => m.Name == "SetSheetsActive")
                && hidden.Any(m => m.Name == "SetActive")
                && hidden.Any(m => m.Name == "Hide")
                && !hidden.Any(m =>
                    m.Name
                        is "ReleaseControls"
                            or "Unregister"
                            or "Retire"
                            or "Dispose"
                            or "SetParent"
                ),
            "Disabling must hide ropes while retaining controls for the allocator's next update."
        );
        Check(
            Calls(type: rigging, method: "ReleaseControls", called: "Unregister")
                && Calls(type: rigging, method: "OnDestroy", called: "Destroy")
                && CalledMethods(method: rigging.GetMethod(name: "OnDestroy", bindingAttr: All))
                    .Count(m => m.DeclaringType.Name == "OwnedWinch" && m.Name == "Dispose") == 3
                && Calls(type: rigging, method: "ReleaseControls", called: "Retire"),
            "Live release must preserve controllers; destruction must dispose all three winches and destroy external controllers."
        );
        Check(
            rigging
                .GetMethod(name: "Refresh", bindingAttr: All)
                .GetMethodBody()
                .ExceptionHandlingClauses.Count > 0
                && Instructions(method: rigging.GetMethod(name: "Refresh", bindingAttr: All))
                    .Any(i =>
                        i.Code == OpCodes.Stfld
                        && i.Operand is FieldInfo f
                        && f.Name == "retryAfter"
                    ),
            "Missing donor controls need a retry path rather than a failed installation."
        );
        foreach (var method in rigging.GetMethods(bindingAttr: All | BindingFlags.DeclaredOnly))
        foreach (var instruction in Instructions(method: method))
        {
            Check(
                !(
                    instruction.Code == OpCodes.Stfld
                    && instruction.Operand is FieldInfo f
                    && (f.DeclaringType.Name == "Mast" || f.Name == "currentLength")
                ),
                "Allocation and replacement must preserve native arrays and current sheet lengths."
            );
            Check(
                !(
                    instruction.Operand is FieldInfo field
                    && field.Name is "leftAngleWinch" or "rightAngleWinch"
                ),
                "Short or missing native arrays must be handled by discovery, not indexed by the spritsail."
            );
        }
        var configure = prefab.GetMethod(name: "ConfigureSheet", bindingAttr: All);
        Check(
            Instructions(method: configure)
                .Any(i => i.Operand is FieldInfo f && f.Name == "SheetLineAttachment")
                && Instructions(method: configure)
                    .Any(i => i.Operand is FieldInfo f && f.Name == "jibAngleMaster"),
            "Native sheets must terminate at the custom clew and reference the installed hinge master."
        );
        CheckNativeForceBindings(physics: physics);
        ReefingIntegrationChecks.Run(assembly: assembly);
        Check(
            Calls(type: rig, method: "MeasureMast", called: "Measure")
                && Calls(
                    type: Find("Sails.Utils.Fitting.MastMeasurement"),
                    method: "Measure",
                    called: "RelativeMatrix"
                )
                && !Calls(
                    type: Find("Sails.Utils.Fitting.MastMeasurement"),
                    method: "Measure",
                    called: "get_worldToLocalMatrix"
                ),
            "Mast fitting must not depend on cancelling moving world transforms."
        );
        Check(
            Calls(type: rigging, method: "SetSheetsActive", called: "HideClothRope"),
            "Unavailable controls must hide native 3D ropes outside the controller hierarchy."
        );
        Console.WriteLine(
            "PASS (structural): spritsail native force bindings, sheet ownership, retries, lifecycle, stable mast geometry and physics admission."
        );
    }

    private static void CheckNativeForceBindings(Type physics)
    {
        var clear = physics.GetMethod(name: "Clear", bindingAttr: All);
        var sailType = clear.GetParameters()[0].ParameterType;
        // Installed Harmony targets Unity's Mono runtime; inspect its bindings without
        // initializing AccessTools in this .NET host or manufacturing Unity objects.
        var initializer = Instructions(method: physics.TypeInitializer).ToArray();
        var resets = Instructions(method: clear).ToArray();
        string[] fields =
        {
            "unamplifiedForwardForce",
            "unamplifiedSidewayForce",
            "totalWindForce",
            "outFinalForwardForce",
        };
        foreach (string field in fields)
            Check(
                sailType.GetField(name: field, bindingAttr: All)?.FieldType == typeof(float)
                    && initializer.Any(i => i.Operand as string == field),
                "Missing installed native force binding: " + field
            );
        foreach (
            string cache in new[]
            {
                "forwardForce",
                "sideForce",
                "totalForce",
                "finalForce",
                "backwards",
            }
        )
            Check(
                resets.Any(i => i.Operand is FieldInfo f && f.Name == cache),
                "Clearing force omits " + cache
            );
        Check(
            resets.Count(i => i.Code == OpCodes.Stind_R4) == 4
                && resets.Any(i => i.Code == OpCodes.Stind_I1)
                && resets.Any(i =>
                    i.Code == OpCodes.Stfld
                    && i.Operand is FieldInfo f
                    && f.Name == "appliedWindForce"
                ),
            "Clearing force must write all native force accumulators and backwinding state."
        );
        Check(
            sailType.GetField(name: "pushingBoatBackwards", bindingAttr: All)?.FieldType
                == typeof(bool)
                && sailType.GetMethod(name: "UpdateWindForceOnSail", bindingAttr: All)?.ReturnType
                    == typeof(void),
            "Installed native wind calculation contract changed."
        );
    }

    private static bool Calls(Type type, string method, string called) =>
        CalledMethods(method: type.GetMethod(name: method, bindingAttr: All))
            .Any(m => m.Name == called);

    private static void Check(bool valid, string message)
    {
        if (!valid)
            throw new Exception(message);
    }
}
