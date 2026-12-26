// Checks shipyard bindings against installed native obstruction and overlap contracts.
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.LooseFootedSpritsail;

internal static class CollisionIntegrationChecks
{
    private const BindingFlags All =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    internal static void Run(Assembly assembly)
    {
        Type Find(string name) =>
            assembly.GetType(
                name: "MoreSailwindSails.Sails.LooseFootedSpritsail." + name,
                throwOnError: true
            );
        var heightPatch = Find(name: "Patches.SpritsailMastHeightPatch");
        var heightTarget = heightPatch.GetCustomAttribute<HarmonyPatch>().info;
        var nativeHeight = heightTarget.declaringType.GetMethod(
            name: heightTarget.methodName,
            bindingAttr: All
        );
        Require(
            nativeHeight != null
                && nativeHeight.ReturnType == typeof(bool)
                && nativeHeight
                    .GetParameters()
                    .Select(p => p.ParameterType.Name)
                    .SequenceEqual(new[] { "Mast", "Sail" }),
            "Installed mast-height validation signature changed."
        );
        var installError = heightTarget.declaringType.GetMethod(
            name: "GetInstallError",
            bindingAttr: All
        );
        Require(
            CalledMethods(method: installError).Contains(nativeHeight),
            "Installation must use the patched mast-height validation."
        );
        Type Shared(string name) =>
            assembly.GetType("MoreSailwindSails.Sails.Utils.Fitting." + name, throwOnError: true);
        var fitting = Shared("MastSailFitting");
        foreach (
            var (family, prefix) in new[]
            {
                ("Gaff", "Gaff"),
                ("LooseFootedSpritsail", "Spritsail"),
            }
        )
        {
            Type Family(string name) =>
                assembly.GetType($"MoreSailwindSails.Sails.{family}.{name}", throwOnError: true);
            foreach (string operation in new[] { "NewSail", "Movement", "MastHeight" })
            {
                var patch = Family($"Patches.{prefix}{operation}Patch");
                var method = patch.GetMethod(operation == "Movement" ? "Prefix" : "Postfix", All);
                var calls = CalledMethods(method: method).ToArray();
                string target = operation == "MastHeight" ? "FitsMast" : "PlacePreview";
                Require(
                    calls.Any(m => m.Name == "get_TopsailRise")
                        && calls.Any(m => m.Name == "get_MinimumHeight")
                        && calls.Any(m => m.DeclaringType == fitting && m.Name == target)
                        && (
                            operation == "MastHeight"
                            || calls.Contains(Shared("MastSupport").GetMethod("MaximumHeight", All))
                        ),
                    $"{patch.Name} must use both deployed attachment limits."
                );
            }
            var sweep = Family($"Patches.{prefix}CollisionPatch").GetMethod("Prefix", All);
            Require(
                CalledMethods(method: sweep)
                    .Any(m => m.DeclaringType == fitting && m.Name == "TrySweep")
                    && CalledMethods(method: sweep).Any(m => m.Name == "PositionCollisionChecker"),
                $"{family} collision sweep must use shared timing and position its spar."
            );
            var rig = Family(family + "Rig");
            foreach (string operation in new[] { "PositionCollisionChecker", "ChangeScale" })
                Require(
                    CalledMethods(method: rig.GetMethod(operation, All))
                        .Any(m => m.DeclaringType == fitting && m.Name == operation),
                    $"{family} must use shared {operation}."
                );
        }
        foreach (
            var operation in new[]
            {
                Shared("MastSupport").GetMethod("MaximumHeight", All),
                fitting.GetMethod("FitsMast", All),
            }
        )
            Require(
                CalledMethods(method: operation)
                    .Any(m => m.DeclaringType == Shared("MastSupport") && m.Name == "Height"),
                $"{operation} must measure connected support."
            );
        Require(
            Instructions(method: fitting.GetMethod("TrySweep", All))
                .Any(i => i.Operand is FieldInfo f && f.Name == "startMaxAngle"),
            "The custom sweep must preserve its completion-to-neutral handling."
        );
        Require(
            Find(name: "LooseFootedSpritsailRig")
                .GetField(name: "CollisionBox", bindingAttr: All)
                ?.FieldType.Name == "BoxCollider"
                && Find(name: "LooseFootedSpritsailClothGeometry")
                    .GetMethod(name: "Clearance", bindingAttr: All)
                    ?.ReturnType == Find(name: "LooseFootedSpritsailClearance"),
            "Spritsail installation must use a single spar box, without cloth panels."
        );
        var refresh = Find(name: "LooseFootedSpritsailRig")
            .GetMethod(name: "RefreshCollision", bindingAttr: All);
        Require(
            Instructions(method: refresh)
                .Any(i =>
                    i.Operand is FieldInfo f
                    && f.DeclaringType.Name == "LooseFootedSpritsailClearance"
                    && f.Name == "Rotation"
                ),
            "The sprit collider must apply its fitted orientation."
        );
        Console.WriteLine(
            "PASS (structural): gaff and spritsail height and collision sweep contracts."
        );
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
