// Guard Spencer's gaff pricing, paired jib controls and single projected-area correction.
using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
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
        var instructions = Instructions(register).ToArray();
        int category = Array.FindIndex(
            instructions,
            i => i.Code == OpCodes.Stfld && i.Operand is FieldInfo field && field.Name == "category"
        );
        if (
            category <= 0
            || !new CodeInstruction(instructions[category - 1].Code).LoadsConstant(
                Convert.ToInt64(
                    Enum.Parse(((FieldInfo)instructions[category].Operand).FieldType, "gaff")
                )
            )
        )
            throw new Exception("Spencer must retain the native Gaff category.");
        var calls = CalledMethods(register).ToArray();
        if (
            calls.Count(m => m.Name == "ConfigureSheet") != 2
            || !calls.Any(m => m.Name == "ConfigureControls")
            || !calls.Any(m => m.Name == "BindCloth")
        )
            throw new Exception(
                "Spencer requires both shared sheet controllers and the fitted cloth skin."
            );
        var power = CalledMethods(Spencer("Patches.SpencerPowerPatch").GetMethod("Postfix", flags))
            .ToArray();
        if (
            power.Count(m => m.Name == "get_ReefPowerMultiplier") != 1
            || power.Any(m => m.Name == "get_TackPowerMultiplier")
        )
            throw new Exception("Spencer power must follow reefing on either tack.");
        var pose = CalledMethods(Spencer("SpencerRig").GetMethod("RefreshPose", flags)).ToArray();
        if (
            !pose.Any(m => m.Name == "get_WindCenter")
            || !pose.Any(m => m.Name == "Pose")
            || !pose.Any(m => m.Name == "SetActive")
        )
            throw new Exception(
                "Spencer reefing must update the wind sensor, sail pose and securing ties."
            );
        Console.WriteLine("PASS: Spencer category, paired controls, reefing and power hooks.");
    }
}
