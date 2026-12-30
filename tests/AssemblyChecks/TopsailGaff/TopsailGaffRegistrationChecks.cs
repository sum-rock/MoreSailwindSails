// Verifies each gaff's save identity, baked mesh and shipyard registration.
using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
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
        var canvas = Instructions(TopsailGaff("TopsailGaffAssets").GetMethod("Canvas", instance))
            .ToArray();
        int Call(string name) =>
            Array.FindIndex(canvas, i => i.Operand is MethodInfo m && m.Name == name);
        int upload = Call("SetPixels32");
        int apply = Call("Apply");
        if (
            Call("LoadRawTextureData") >= 0
            || upload < 2
            || canvas[upload - 1].Code != OpCodes.Ldc_I4_0
            || apply <= upload
            || canvas[apply - 2].Code != OpCodes.Ldc_I4_1
        )
            throw new Exception(
                "Gaff canvas must upload only mip level zero and generate mipmaps on Apply."
            );
        Console.WriteLine("PASS: gaff canvas uploads the base image before generating mipmaps.");
        var update = cloth.GetMethod("UpdateReefGear", instance);
        var reefCalls = CalledMethods(update).ToArray();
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
        foreach (
            var (mark, index) in new[]
            {
                ("MkA", 408),
                ("MkAR", 409),
                ("MkB", 410),
                ("MkBR", 411),
                ("MkC", 412),
                ("MkCR", 413),
                ("MkD", 414),
                ("MkDR", 415),
            }
        )
        {
            var type = TopsailGaff("Bakes.TopsailGaff" + mark);
            if ((int)type.GetField("PrefabIndex", flags).GetRawConstantValue() != index)
                throw new Exception($"Changed {mark} gaff save identity.");
            string displayName = "Topsail Gaff Mk." + mark.Substring(2);
            if (!Instructions(type.TypeInitializer).Any(i => Equals(i.Operand, displayName)))
                throw new Exception($"Expected shipyard name {displayName}.");
            var factory = TopsailGaff("Bakes.TopsailGaff" + mark + "BakedAsset")
                .GetMethod("Create", flags);
            if (!CalledMethods(type.TypeInitializer).Contains(factory))
                throw new Exception($"Wrong baked asset for {mark} gaff.");
            foreach (
                var (patch, hook, method) in new[]
                {
                    ("TopsailGaffRegistrationPatch", "Postfix", "Register"),
                    ("TopsailGaffShipyardPatch", "Postfix", "AddToShipyard"),
                    ("TopsailGaffShipyardFallbackPatch", "Prefix", "AddToShipyard"),
                }
            )
            {
                var calls = CalledMethods(TopsailGaff("Patches." + patch).GetMethod(hook, flags));
                if (!calls.Any(m => m.DeclaringType == type && m.Name == method))
                    throw new Exception($"Missing {mark} gaff in {patch}.");
            }
        }
        Console.WriteLine(
            "PASS: gaff prefab indices, baked assets and both shipyard registration paths."
        );
    }
}
