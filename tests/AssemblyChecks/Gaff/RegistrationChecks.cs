// Verifies both saved identities reach the prefab directory and shipyard hooks.
using System;
using System.Linq;
using System.Reflection;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Gaff;

internal static class RegistrationChecks
{
    internal static void Run(Assembly assembly)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        Type Gaff(string name) => assembly.GetType("MoreSailwindSails.Sails.Gaff." + name, true);
        foreach (var (mark, index) in new[] { ("MkA", 408), ("MkB", 409) })
        {
            var type = Gaff(mark + ".TopsailGaff" + mark);
            if ((int)type.GetField("PrefabIndex", flags).GetRawConstantValue() != index)
                throw new Exception($"Changed {mark} gaff save identity.");
            foreach (
                var (patch, hook, method) in new[]
                {
                    ("GaffRegistrationPatch", "Postfix", "Register"),
                    ("GaffShipyardPatch", "Postfix", "AddToShipyard"),
                    ("GaffShipyardFallbackPatch", "Prefix", "AddToShipyard"),
                }
            )
            {
                var calls = CalledMethods(Gaff("Patches." + patch).GetMethod(hook, flags));
                if (!calls.Any(m => m.DeclaringType == type && m.Name == method))
                    throw new Exception($"Missing {mark} gaff in {patch}.");
            }
        }
        Console.WriteLine("PASS: gaff prefab indices and both shipyard registration paths.");
    }
}
