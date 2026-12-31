// Checks the luff-only rule is shared by collision filtering and independent fitting validation.
using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Fitting;

internal static class LuffCompatibilityChecks
{
    private const BindingFlags All =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    internal static void Run(Assembly assembly)
    {
        Type Find(string name) =>
            assembly.GetType("MoreSailwindSails.Sails.Utils.Fitting." + name, throwOnError: true);
        var binding = assembly.GetType(
            "MoreSailwindSails.Sails.FishermansStaysail.FishermansStaysailRigging",
            true
        );
        var room = binding.GetMethod("LuffRoom", All);
        var install = binding.GetMethod("InstallError", All);
        var move = assembly
            .GetType(
                "MoreSailwindSails.Sails.FishermansStaysail.Patches.FishermansStaysailMovePatch",
                true
            )
            .GetMethod("Prefix", All);
        Require(
            CalledMethods(install).Contains(room)
                && CalledMethods(move).Contains(room)
                && CalledMethods(room).Any(m => m.Name == "get_SupportBottom")
                && Instructions(move)
                    .Any(i => i.Operand is FieldInfo f && f.Name == "ApplySailPosition")
                && move.GetParameters()[0]
                    .ParameterType.GetMethod("ApplySailPosition", All, null, Type.EmptyTypes, null)
                    ?.ReturnType == typeof(void),
            "Installation and movement must share connected mast support limits."
        );
        Require(
            CalledMethods(
                    assembly
                        .GetType("MoreSailwindSails.Boats.Rigging.FittedMasts", true)
                        .GetMethod("ReadShafts", All)
                )
                .Any(m => m.Name == "get_activeInHierarchy"),
            "Connected support must ignore inactive parent masts."
        );
        var compatibility = Find("MastLuffCompatibility");
        var pair = compatibility.GetMethod("TryStaysailOverlap", All);
        var scan = compatibility.GetMethod("HasOverlap", All);
        var edge = compatibility.GetMethod("Resolve", All);
        var rise = compatibility.GetMethod("TopsailRise", All);
        Require(
            CalledMethods(pair).Contains(edge)
                && CalledMethods(pair).Contains(rise)
                && CalledMethods(scan).Count(m => m == edge) == 2
                && CalledMethods(scan).Count(m => m == rise) == 2
                && CalledMethods(scan).Any(m => m.Name == "SharesMast")
                && CalledMethods(scan).Any(m => m.Name == "Overlaps"),
            "Both physical and stay-mounted pairs must include topsail space on connected sections."
        );
        foreach (string rig in new[] { "TopsailGaffRig", "LooseFootedRig" })
            Require(
                CalledMethods(rise)
                    .Any(m => m.DeclaringType?.Name == rig && m.Name == "get_TopsailRise"),
                $"Missing deployed topsail rise for {rig}."
            );
        var contact = Find("MastSailContactPatch").GetMethod("Prefix", All);
        var validation = Find("MastLuffInstallErrorPatch").GetMethod("Postfix", All);
        Require(
            CalledMethods(contact).Contains(pair) && CalledMethods(scan).Contains(pair),
            "Collision filtering and validation must share the same pair and luff rule."
        );
        Require(
            CalledMethods(validation).Contains(scan)
                && CalledMethods(validation).Any(m => m.Name == "IsNullOrEmpty"),
            "Independent luff validation must preserve existing installation errors."
        );
        foreach (
            string call in new[]
            {
                "SharesLuffMast",
                "StaysailLuff",
                "LuffSailFrame",
                "Overlaps",
                "FromMast",
                "GetCurrentInstallHeight",
            }
        )
            Require(
                CalledMethods(pair).Concat(CalledMethods(edge)).Any(m => m.Name == call),
                "Missing physical luff frame calculation: " + call
            );
        var stay = compatibility.GetMethod("StaysailLuff", All);
        Require(
            CalledMethods(stay).Any(m => m.Name == "ForeSailFrame")
                && CalledMethods(stay).Any(m => m.Name == "GetScaledHeight")
                && CalledMethods(edge).Contains(stay)
                && CalledMethods(edge).Any(m => m.Name == "GetScaledHeight")
                && CalledMethods(pair).Contains(stay),
            "Use deployed fitted luff lengths for both sails."
        );
        foreach (string field in new[] { "masts", "sails" })
            Require(
                Instructions(scan).Any(i => i.Operand is FieldInfo f && f.Name == field),
                "Check registered fittings across stay and physical mast lists: " + field
            );
        Require(
            CalledMethods(scan).Any(m => m.Name == "get_activeInHierarchy"),
            "Ignore inactive mast alternatives."
        );
        var patch = validation.DeclaringType.GetCustomAttribute<HarmonyPatch>().info;
        Require(
            patch.declaringType.Name == "ShipyardSailInstaller"
                && patch.methodName == "GetInstallError",
            "Luff validation must run independently of contact triggers and same-mast overlap exemptions."
        );
        CheckSquareExceptions(assembly, compatibility);
        Console.WriteLine(
            "PASS: staysail/gaff/spritsail shared luff rule, sail-only contact filtering, cross-mount validation and preserved native errors."
        );
    }

    private static void CheckSquareExceptions(Assembly assembly, Type compatibility)
    {
        Type Find(string name) =>
            assembly.GetType("MoreSailwindSails.Sails.Utils.Fitting." + name, true);
        var overlap = Find(name: "MastOverlapPatch");
        var contact = Find(name: "MastSailContactPatch");
        var pair = compatibility.GetMethod(name: "SharesSquareMast", bindingAttr: All);
        var overlapPatch = overlap.GetMethod(name: "Postfix", bindingAttr: All);
        var contactPatch = contact.GetMethod(name: "Prefix", bindingAttr: All);
        foreach (var patch in new[] { overlapPatch, contactPatch })
            Require(
                CalledMethods(method: patch).Contains(pair),
                "Height and trigger exceptions must use the same shared-mast rule."
            );

        var pairCalls = CalledMethods(method: pair).OfType<MethodInfo>().ToArray();
        Require(
            pairCalls.Any(m =>
                m.IsGenericMethod
                && m.GetGenericArguments().Single().Name == "LooseFootedSpritsailRig"
            )
                && pairCalls.Any(m =>
                    m.IsGenericMethod
                    && m.GetGenericArguments().Single().Name == "FishermansFlyingSailRig"
                )
                && pairCalls.Any(m =>
                    m.IsGenericMethod && m.GetGenericArguments().Single().Name == "TopsailGaffRig"
                )
                && pairCalls.Any(m =>
                    m.IsGenericMethod && m.GetGenericArguments().Single().Name == "SpencerRig"
                )
                && pairCalls.Any(m => m.Name == "SharesLuffMast")
                && pairCalls.Any(m =>
                    m.DeclaringType?.Namespace == "MoreSailwindSails.Boats.Rigging"
                    && m.Name == "AreConnected"
                ),
            "Exempt square pairs on the spritsail mount or the physical mast of a gaff or flying sail."
        );
        var contactInstructions = Instructions(method: contactPatch).ToArray();
        foreach (string tag in new[] { "SailColChecker", "SailColCheckerSub" })
            Require(
                contactInstructions.Any(i => i.Operand as string == tag),
                "Missing root/child sail-contact classification: " + tag
            );
        Require(
            CalledMethods(method: contactPatch).Any(m => m.Name == "GetComponentInParent"),
            "Child colliders must resolve their owning checker."
        );
        Require(
            !contactInstructions.Any(i => i.Code == OpCodes.Stfld),
            "The pair exemption must not reset obstruction counters or travel limits."
        );

        var target = overlap.GetCustomAttribute<HarmonyPatch>().info;
        var nativeOverlap = target.declaringType.GetMethod(
            name: target.methodName,
            bindingAttr: All
        );
        Require(
            CalledMethods(method: nativeOverlap).Any(m => m.Name == "IsOverlapping"),
            "Installed native overlap algorithm changed; review the square exception."
        );
        var nativeInterval = target.declaringType.GetMethod(
            name: "IsOverlapping",
            bindingAttr: All
        );
        foreach (string method in new[] { "Max", "Min" })
            Require(
                CalledMethods(method: nativeInterval).Any(m => m.Name == method)
                    && CalledMethods(method: overlapPatch).Any(m => m.Name == method),
                "Remaining sail pairs must retain native inclusive height-overlap checking."
            );
        foreach (string method in new[] { "GetCurrentInstallHeight", "GetScaledHeight" })
            Require(
                CalledMethods(method: overlapPatch).Count(m => m.Name == method) == 2,
                "Remaining overlap checks must account for both sails' fitted extents."
            );

        var contactTarget = contact.GetCustomAttribute<HarmonyPatch>().info;
        var nativeContact = contactTarget.declaringType.GetMethod(
            name: contactTarget.methodName,
            bindingAttr: All
        );
        foreach (
            string field in new[]
            {
                "currentAngle",
                "colAngleMin",
                "colAngleMax",
                "collisionsWithOther",
            }
        )
            Require(
                Instructions(method: nativeContact)
                    .Any(i => i.Operand is FieldInfo f && f.Name == field),
                "Installed native rotation/obstruction handling changed: " + field
            );
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
