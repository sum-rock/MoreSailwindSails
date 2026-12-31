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
        var heightPatch = Shared(name: "TopsailHeightPatch");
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
                ("TopsailGaff", "TopsailGaff"),
                ("LooseFootedSpritsail", "LooseFooted"),
                ("Spencer", "LooseFooted"),
            }
        )
        {
            Type Family(string name) =>
                assembly.GetType(
                    $"MoreSailwindSails.Sails.{(name.StartsWith("Patches.LooseFooted") ? "Utils.LooseFooted" : family)}.{name}",
                    throwOnError: true
                );
            var create = Family($"Patches.{prefix}NewSailPatch").GetMethod("Postfix", All);
            Require(
                CalledMethods(create).Any(m => m.Name == "get_TopsailRise")
                    && CalledMethods(create).Contains(fitting.GetMethod("PlaceNewSail", All)),
                $"{family} must reserve space for a deployed topsail on creation."
            );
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
        var movement = Shared("TopsailMovementPatch").GetMethod("Prefix", All);
        var nativeMove = heightTarget.declaringType.GetMethod("MoveHeldSail", All);
        Require(
            movement.ReturnType == typeof(void)
                && movement.GetParameters().Last().ParameterType == typeof(float).MakeByRefType()
                && CalledMethods(movement).Any(m => m.Name == "TopsailDistance")
                && CalledMethods(nativeMove).Any(m => m.Name == "ApplySailPosition")
                && CalledMethods(nativeMove).Any(m => m.Name == "GetScaledHeight"),
            "The topsail patch may adjust distance but must leave movement and refresh to Sailwind."
        );
        foreach (
            var method in new[]
            {
                movement,
                heightPatch.GetMethod("Postfix", All),
                fitting.GetMethod("PlaceNewSail", All),
            }
        )
            Require(
                CalledMethods(method)
                    .Contains(Shared("MastSupport").GetMethod("MaximumHeight", All)),
                $"{method.Name} must use the connected support ceiling."
            );
        Require(
            CalledMethods(heightPatch.GetMethod("Postfix", All)).Any(m => m.Name == "FitsTopsail"),
            "The shipyard must reject unsupported topsails after native validation."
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
