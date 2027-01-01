using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.FishermansStaysail;

internal static class RegistrationChecks
{
    internal static void Run(Assembly assembly)
    {
        const string family = "MoreSailwindSails.Sails.FishermansStaysail.";
        const BindingFlags all =
            BindingFlags.Public
            | BindingFlags.NonPublic
            | BindingFlags.Static
            | BindingFlags.Instance;
        Type Type(string name) => assembly.GetType(family + name, true);
        var prefab = Type("FishermansStaysailPrefab");
        var register = prefab.GetMethod("Register", all);
        var parameters = register.GetParameters();
        if (
            parameters.Length != 4
            || parameters[3].ParameterType != typeof(Sails.Utils.SailMeshes.Registration)
            || parameters[0].ParameterType.Name != "PrefabsDirectory"
            || parameters[1].ParameterType.GetGenericArguments().Single()
                != Type("FishermansStaysailMeshData")
            || parameters[2].ParameterType.FullName != "UnityEngine.GameObject"
            || (int)prefab.GetField("SourceIndex", all).GetRawConstantValue() != 110
            || (float)prefab.GetField("TemplateHeadSlope", all).GetRawConstantValue() != 20f
        )
            throw new Exception(
                "Staysail registration must use the family definition, donor and template slope."
            );
        var construction = Instructions(register).Where(i => i.Code != OpCodes.Nop).ToArray();
        int Call(Type type, string name) =>
            Array.FindIndex(
                construction,
                i => i.Operand is MethodBase m && m.DeclaringType == type && m.Name == name
            );
        int inactive = Array.FindIndex(
            construction,
            i =>
                i.Operand is MethodBase m
                && m.DeclaringType.FullName == "UnityEngine.GameObject"
                && m.Name == "SetActive"
        );
        int clone = Array.FindIndex(
            construction,
            i =>
                i.Operand is MethodBase m
                && m.DeclaringType.FullName == "UnityEngine.Object"
                && m.Name == "Instantiate"
        );
        int create = Call(Type("FishermansStaysailMeshFitting"), "Fit");
        int configure = Call(Type("FishermansStaysailRig"), "Configure");
        int appearance = Call(Type("FishermansStaysailAppearance"), "Configure");
        if (
            inactive < 1
            || construction[inactive - 1].Code != OpCodes.Ldc_I4_0
            || clone <= inactive
            || create <= clone
            || configure <= create
            || appearance <= configure
        )
            throw new Exception(
                "Staysail templates must fit the cut under an inactive parent before configuring the rig and appearance."
            );
        Console.WriteLine(
            "PASS: configured staysails share donor 110 and inactive template construction."
        );
    }
}
