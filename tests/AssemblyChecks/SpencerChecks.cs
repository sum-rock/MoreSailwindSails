// Guard Spencer's gaff pricing, paired jib controls and single projected-area correction.
using System;
using System.Linq;
using System.Reflection;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks;

internal static class SpencerChecks
{
    internal static void Run(Assembly assembly)
    {
        const BindingFlags flags =
            BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        Type Spencer(string name) =>
            assembly.GetType("MoreSailwindSails.Sails.Spencer." + name, true);
        var register = Spencer("SpencerPrefab").GetMethod("Register", flags);
        var calls = CalledMethods(register).ToArray();
        if (
            calls.Count(m => m.Name == "ConfigureSheet") != 2
            || !calls.Any(m => m.Name == "ConfigureControls")
            || !calls.Any(m => m.Name == "LoadCanvas")
            || !calls.Any(m => m.Name == "BindCloth")
            || !calls.Any(m => m.Name == "Finishes")
        )
            throw new Exception(
                "Spencer requires both shared sheet controllers and the fitted cloth skin."
            );
        var fit = CalledMethods(Spencer("SpencerRig").GetMethod("Refresh", flags)).ToArray();
        if (
            !fit.Any(m => m.DeclaringType.Name == "MastSurface" && m.Name == "Measure")
            || !fit.Any(m => m.DeclaringType.Name == "MastMeasurement" && m.Name == "Rotation")
        )
            throw new Exception("Spencer must use the shared shaft surface and neutral frame.");
        var masts = assembly.GetType("MoreSailwindSails.Boats.Rigging.FittedMasts", true);
        if (
            !CalledMethods(masts.GetMethod("BasePoint", flags)).Any(m => m.Name == "BaseOf")
            || !CalledMethods(masts.GetMethod("DeckPoint", flags)).Any(m => m.Name == "Raycast")
            || !CalledMethods(Spencer("SpencerRig").GetMethod("FitJackstay", flags))
                .Any(m => m.Name == "get_DeckPoint")
        )
            throw new Exception("Spencer must use the connected mast base and walking deck.");
        var draw = CalledMethods(
                Spencer("SpencerHalyard").GetMethod("Draw", flags | BindingFlags.Public)
            )
            .ToArray();
        if (
            !draw.Any(m => m.DeclaringType.Name == "SpencerSheave" && m.Name == "Route")
            || draw.Count(m => m.Name == "Place") != 2
            || !draw.Any(m => m.Name == "SetPositions")
            || !draw.Any(m => m.Name == "Hide")
        )
            throw new Exception(
                "Spencer needs both live blocks and a halyard that hides with its controls."
            );
        var power = CalledMethods(Spencer("Patches.SpencerPowerPatch").GetMethod("Postfix", flags))
            .ToArray();
        if (
            power.Count(m => m.Name == "get_ReefPowerMultiplier") != 1
            || power.Any(m => m.Name == "get_TackPowerMultiplier")
        )
            throw new Exception("Spencer power must follow reefing on either tack.");
        var refresh = Spencer("SpencerRig").GetMethod("RefreshPose", flags);
        var pose = CalledMethods(refresh).ToArray();
        if (
            !pose.Any(m => m.Name == "get_WindCenter")
            || !pose.Any(m => m.Name == "Pose")
            || !pose.Any(m => m.Name == "set_enabled")
            || !pose.Any(m => m.Name == "SetActive")
            || !Instructions(refresh).Any(i => i.Operand is FieldInfo { Name: "Struck" })
        )
            throw new Exception(
                "Spencer reefing must update the wind sensor, sail pose and struck visibility."
            );
        var color = Spencer("SpencerRig").GetMethod("SyncColor", flags);
        if (
            !Instructions(color).Any(i => i.Operand is FieldInfo { Name: "StruckRenderer" })
            || !CalledMethods(color).Any(m => m.Name == "RestoreCanvas")
        )
            throw new Exception("Spencer struck cloth must follow the deployed canvas color.");
        Console.WriteLine(
            "PASS: Spencer category, paired controls, reefing, struck assembly and power hooks."
        );
    }
}
