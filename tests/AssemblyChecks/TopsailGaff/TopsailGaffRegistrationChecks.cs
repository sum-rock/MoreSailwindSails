// Verifies each gaff's save identity, baked mesh and shipyard registration.
using System;
using System.Linq;
using System.Reflection;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.TopsailGaff;

internal static class TopsailGaffRegistrationChecks
{
    internal static void Run(Assembly assembly)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        Type TopsailGaff(string name) =>
            assembly.GetType("MoreSailwindSails.Sails.TopsailGaff." + name, true);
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
