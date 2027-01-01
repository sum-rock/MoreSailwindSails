// Guards registry mesh sharing, native materials and cleanup without running Unity objects.
using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.FishermansStay;

internal static class CollarChecks
{
    internal static void Run(Assembly assembly)
    {
        const string prefix = "MoreSailwindSails.FishermansStay.";
        const BindingFlags flags =
            BindingFlags.NonPublic
            | BindingFlags.Public
            | BindingFlags.Instance
            | BindingFlags.Static;
        var visual = assembly.GetType(prefix + "FishermansStayVisual", throwOnError: true);
        var registry = assembly.GetType(prefix + "FishermansStayRegistry", throwOnError: true);
        var donor = assembly.GetType(prefix + "FishermansStayDonor", throwOnError: true);
        var calls = CalledMethods(donor.GetConstructors(flags).Single()).ToArray();
        if (!calls.Any(m => m.Name == "get_sharedMesh") || !calls.Any(m => m.Name == "Partition"))
            throw new Exception("Stay must use the donor mesh and recognize combined rigging.");
        calls = CalledMethods(visual.GetMethod("CreatePart", flags)).ToArray();
        if (
            !calls.Any(m => m.Name == "set_sharedMaterials")
            || !calls.Any(m => m.Name == "set_sharedMesh")
            || calls.Any(m => m.Name is "set_material" or "get_mesh" or "set_mesh")
        )
            throw new Exception(
                "Stay visuals must preserve native material slots and share meshes."
            );
        var stay = assembly.GetType(prefix + "FishermansStay", throwOnError: true);
        foreach (var method in visual.GetMethods(flags).Concat(stay.GetMethods(flags)))
            if (
                method.GetMethodBody() != null
                && CalledMethods(method)
                    .Any(m =>
                        m.Name == "AddComponent"
                        && m.IsGenericMethod
                        && m.GetGenericArguments()
                            .Any(t => t.Name.EndsWith("Collider", StringComparison.Ordinal))
                    )
            )
                throw new Exception("Decorative stays must not create colliders.");
        if (
            !Instructions(stay.GetMethod("Create", flags))
                .Any(i => i.Operand is FieldInfo f && f.Name == "walkColMast")
        )
            throw new Exception("Native sail fitting still requires the stay's walking frame.");
        var place = stay.GetMethod("Place", flags);
        if (
            !Instructions(place).Any(i => i.Operand is FieldInfo f && f.Name == "boatModel")
            || !CalledMethods(place).Any(m => m.DeclaringType == visual && m.Name == "Place")
        )
            throw new Exception(
                "The sail checker's walking frame must mirror the boat model frame."
            );
        var collar = visual.GetMethod("PlaceCollar", flags);
        if (
            !CalledMethods(collar).Any(m => m.Name == "MultiplyPoint3x4")
            || CalledMethods(collar)
                .Any(m => m.Name is "get_vertices" or "get_triangles" or "get_radius")
        )
            throw new Exception(
                "Collars must use authored seating measurements, not capsule radii or mesh surface scans."
            );
        var visualPlace = visual.GetMethod("Place", flags);
        foreach (
            string field in new[]
            {
                "ForeCollarRadius",
                "AftCollarRadius",
                "ForeCollarOffset",
                "AftCollarOffset",
            }
        )
            if (!Instructions(visualPlace).Any(i => i.Operand is FieldInfo f && f.Name == field))
                throw new Exception("Collar placement lost its authored " + field);
        foreach (string path in new[] { "Register", "OnDestroy" })
        {
            var method = registry.GetMethod(path, flags);
            if (!CalledMethods(method).Any(m => m.DeclaringType == stay && m.Name == "Destroy"))
                throw new Exception("Stay object cleanup is missing from rollback or teardown.");
            var instructions = Instructions(method).ToArray();
            int cleanup = Array.FindIndex(
                instructions,
                i =>
                    i.Operand is MethodInfo m
                    && m.DeclaringType == registry
                    && m.Name == "DestroyMeshes"
            );
            if (
                cleanup < 0
                || !method
                    .GetMethodBody()
                    .ExceptionHandlingClauses.Any(c =>
                        c.Flags == ExceptionHandlingClauseOptions.Finally
                    )
                || instructions.Skip(cleanup + 1).First(i => i.Code != OpCodes.Nop).Code
                    != OpCodes.Endfinally
            )
                throw new Exception("Shared mesh cleanup must finish a finally handler in " + path);
        }
        Console.WriteLine(
            "PASS (structural): donor mesh and materials, collar seating, walking frame and registry cleanup."
        );
    }
}
