// Checks construction order and external controller bindings without starting Unity.
using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using MoreSailwindSails.Sails.Utils.Prefabs;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Shared;

internal static class SailPrefabChecks
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;

    internal static void Run(Assembly assembly)
    {
        var controllers = typeof(SailControllers);
        var createSail = typeof(SailPrefab).GetMethod("Create", Static);
        var components = CalledMethods(createSail)
            .Where(m => m.Name == "AddComponent")
            .Select(m => m.GetGenericArguments().Single().Name)
            .ToArray();
        foreach (
            string component in new[]
            {
                "Sail",
                "SailConnections",
                "Rigidbody",
                "HingeJoint",
                "JibAngleMaster",
            }
        )
            if (!components.Contains(component))
                throw new Exception($"Missing fresh {component} on the sail template.");
        if (
            CalledMethods(createSail).Any(m => m.Name == "Instantiate")
            || !Writes(createSail, "sail")
        )
            throw new Exception("Build and link a fresh Sail and SailConnections.");

        foreach (
            string family in new[]
            {
                "Spencer",
                "LooseFootedSpritsail",
                "TopsailGaff",
                "FishermansStaysail",
                "FishermansFlyingSail",
            }
        )
        {
            var prefix = $"MoreSailwindSails.Sails.{family}.{family}";
            var register = assembly.GetType(prefix + "Prefab", true).GetMethod("Register", Static);
            var calls = CalledMethods(register).ToList();
            int create = calls.IndexOf(createSail);
            int physics = calls.IndexOf(typeof(SailPhysics).GetMethod("Configure", Static));
            int sheets = calls.IndexOf(
                controllers.GetMethod(family == "TopsailGaff" ? "Center" : "Paired", Static)
            );
            int validate = calls.IndexOf(controllers.GetMethod("Validate", Static));
            int activate = calls.FindLastIndex(m => m.Name == "SetActive");
            if (
                create < 0
                || physics <= create
                || sheets <= physics
                || validate <= sheets
                || activate <= validate
            )
                throw new Exception(
                    $"{family} must construct and verify the rig before activation."
                );
            // Spencer duplicates its own hardware transforms.
            if (
                calls.Any(m =>
                    m.Name == "Instantiate"
                    && (
                        family != "Spencer"
                        || !m.IsGenericMethod
                        || m.GetGenericArguments().Single().Name != "Transform"
                    )
                )
            )
                throw new Exception($"{family} cannot clone a donor sail.");
            if (family.StartsWith("Fishermans"))
            {
                var configure = assembly
                    .GetType(prefix + "Rig", true)
                    .GetMethod("Configure", Static);
                if (!CalledMethods(configure).Contains(controllers.GetMethod("BindJib", Static)))
                    throw new Exception($"{family} must bind its own clew and halyard.");
            }
            else if (
                family != "TopsailGaff"
                && (
                    calls.Count(m => m.Name == "ConfigureSheet") != 2
                    || !Writes(register, "attachment")
                )
            )
                throw new Exception($"{family} must bind both sheets and its own reef endpoint.");
        }

        var paired = controllers.GetMethod("Paired", Static);
        var center = controllers.GetMethod("Center", Static);
        var reef = controllers.GetMethod("Reef", Static);
        var validateRig = controllers.GetMethod("Validate", Static);
        if (
            !CalledMethods(paired).Contains(reef)
            || !CalledMethods(center).Contains(reef)
            || !Writes(reef, "sail")
            || !Writes(reef, "reefController")
            || !Writes(paired, "angleControllerLeft")
            || !Writes(paired, "angleControllerRight")
            || !Writes(center, "angleControllerMid")
            || !Writes(typeof(SailPhysics).GetMethod("Configure", Static), "sailHinge")
        )
            throw new Exception("Missing native sail, hinge or winch binding.");
        foreach (
            var (method, field) in new[]
            {
                (paired, "jibAngleMaster"),
                (center, "sailHinge"),
                (center, "linkedLengthRope"),
                (center, "extraRopes"),
                (reef, "sail"),
                (controllers.GetMethod("Guide", Static), "attachment"),
            }
        )
        {
            if (
                !Writes(method, field)
                || !Instructions(validateRig)
                    .Any(i =>
                        i.Code == OpCodes.Ldfld && i.Operand is FieldInfo f && f.Name == field
                    )
            )
                throw new Exception($"Rebind and validate {field} before activation.");
        }
        // A new serialized Unity reference on a native script would survive an
        // individual controller clone until the builder explicitly replaces it.
        var game = reef.GetParameters()[0].ParameterType.Assembly;
        var unityObject = typeof(SailPrefab)
            .GetMethod("NewNode", Static)
            .ReturnType.Assembly.GetType("UnityEngine.Object", true);
        foreach (
            var (script, expected) in new[]
            {
                ("RopeControllerSailReef", new[] { "sail" }),
                ("RopeControllerSailAngleJib", new[] { "jibAngleMaster" }),
                (
                    "RopeControllerSailAngle",
                    new[] { "extraRopes", "linkedLengthRope", "sailHinge" }
                ),
                ("RopeEffect", new[] { "attachment" }),
            }
        )
        {
            var references = game.GetType(script, true)
                .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(f =>
                    f.IsPublic
                    || f.CustomAttributes.Any(a => a.AttributeType.Name == "SerializeField")
                )
                .Where(f =>
                    unityObject.IsAssignableFrom(f.FieldType.GetElementType() ?? f.FieldType)
                )
                .Select(f => f.Name)
                .OrderBy(name => name);
            if (!references.SequenceEqual(expected))
                throw new Exception(
                    $"Review native {script} references before cloning: {string.Join(", ", references)}"
                );
        }
        var clone = controllers.GetMethod("Clone", Static);
        var cloneCalls = CalledMethods(clone).ToList();
        if (
            !cloneCalls.Any(m => m.Name == "GetComponents")
            || !cloneCalls.Any(m => m.Name == "GetChild")
            || !cloneCalls.Any(m => m.Name == "LogWarning")
            || !Writes(clone, "attachment")
        )
            throw new Exception("Audit cloned controllers and discard donor endpoints.");
        Console.WriteLine(
            "PASS: All five families build fresh sails and validate controller references."
        );
    }

    private static bool Writes(MethodInfo method, string field) =>
        Instructions(method)
            .Any(i => i.Code == OpCodes.Stfld && i.Operand is FieldInfo f && f.Name == field);
}
