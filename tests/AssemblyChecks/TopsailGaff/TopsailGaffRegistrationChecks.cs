// Verifies gaff canvas uploads and shared reef hardware.
using System;
using System.Linq;
using System.Reflection;
using MoreSailwindSails.Sails.Utils;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.TopsailGaff;

internal static class TopsailGaffRegistrationChecks
{
    internal static void Run(Assembly assembly)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        Type TopsailGaff(string name) =>
            assembly.GetType("MoreSailwindSails.Sails.TopsailGaff." + name, true);
        var builder = TopsailGaff("TopsailGaffPrefab").GetMethod("Register", flags);
        var cloth = TopsailGaff("TopsailGaffCloth");
        const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
        var canvas = typeof(Sails.Utils.Resources.SailResources).GetMethod("LoadCanvas", instance);
        var load = typeof(SailTexture).GetMethod("Load", flags);
        if (
            !CalledMethods(builder).Contains(canvas)
            || !CalledMethods(canvas).Contains(load)
            || !CalledMethods(load).Any(m => m.Name == "LoadImage")
        )
            throw new Exception("Gaff prefabs must load their embedded canvas PNG.");
        Console.WriteLine("PASS: gaff canvas uses the shared PNG loader.");
        var update = cloth.GetMethod("UpdateReefGear", instance);
        var reefCalls = CalledMethods(update).ToArray();
        var setup = Instructions(builder).ToArray();
        int setting = Array.FindIndex(
            setup,
            i => i.Operand is MethodInfo m && m.Name == "get_ShowReefingRopes"
        );
        int build = Array.FindIndex(setup, i => i.Operand is MethodInfo m && m.Name == "ReefMesh");
        if (
            setting < 0
            || build <= setting
            || setup[setting + 1].Code.FlowControl != System.Reflection.Emit.FlowControl.Cond_Branch
        )
            throw new Exception("The reefing rope setting must gate gaff reef mesh creation.");
        if (
            CalledMethods(builder).Count(m => m.Name == "ReefMesh") != 1
            || !CalledMethods(cloth.GetMethod("Render", instance)).Contains(update)
            || !reefCalls.Any(m => m.Name == "set_localPosition")
            || !reefCalls.Any(m => m.Name == "Equals")
            || reefCalls.Any(m =>
                m.Name is "get_bones" or "ReefMesh" or "Pose" or "set_vertices" or "set_sharedMesh"
            )
        )
            throw new Exception(
                "Gaff reef hardware must share prefab geometry and move only changed cloth anchors."
            );
        Console.WriteLine("PASS: gaff cringles reuse the prefab mesh and cached bone references.");
    }
}
