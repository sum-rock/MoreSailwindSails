// Verify that embedded family totals include the native price and propulsion factors exactly once.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MoreSailwindSails.Sails.Utils.Definitions;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Shared;

internal static class FamilyBalanceChecks
{
    internal static void Run()
    {
        var assembly = typeof(SailRegistry).Assembly;
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var baseRig = assembly.GetType(
            "MoreSailwindSails.Sails.Utils.Definitions.FamilySailRig",
            true
        );
        foreach (
            string patchName in new[]
            {
                "SailPricePatch",
                "FamilySailAreaPatch",
                "FamilySailHeightPatch",
                "FamilySailMassPatch",
                "FamilySheetTravelPatch",
            }
        )
        {
            var patch = assembly
                .GetType("MoreSailwindSails.Sails." + patchName, true)
                .GetMethod(patchName == "SailPricePatch" ? "Postfix" : "Prefix", flags);
            var calls = CalledMethods(patch).OfType<MethodInfo>().ToArray();
            if (
                !calls.Any(m =>
                    m.Name == "GetComponent" && m.GetGenericArguments().Contains(baseRig)
                )
            )
                throw new Exception($"Missing rig scope for {patchName}.");
            if (
                patchName == "FamilySailMassPatch"
                && (
                    !calls.Any(m => m.Name == "get_FittedArea")
                    || !calls.Any(m => m.Name == "InstalledMass")
                    || calls.Any(m => m.Name == "GetRealSailPower")
                )
            )
                throw new Exception("Installed mass must use fitted area independently of power.");
        }
        foreach (
            var (family, name, prefix, category, pricePerMetre, power, badTack) in new[]
            {
                (
                    SailRegistry.Gaffs.Definition,
                    "TopsailGaff",
                    "TopsailGaff",
                    "gaff",
                    11.25f,
                    .85f,
                    1f
                ),
                (SailRegistry.Spencers.Definition, "Spencer", "Spencer", "gaff", 11.25f, .85f, 1f),
                (
                    SailRegistry.Spritsails.Definition,
                    "LooseFootedSpritsail",
                    "Spritsail",
                    "other",
                    9f,
                    .8f,
                    .9f
                ),
            }
        )
        {
            if (
                family == null
                || family.Family != name
                || family.StruckTexture != name + "Struck.png"
                || family.Category != category
                || family.InstalledMass(fittedArea: 10)
                    != (name == "LooseFootedSpritsail" ? 240 : 400)
                || family.BaseHeight(donorHeight: 8.8f) != 8.8f
                || family.Fitting.MaximumSheetAngle != (name == "Spencer" ? 70 : 85)
                || family.InitialSheetLength(donorLength: .35f)
                    != (name == "TopsailGaff" ? .35f : .8f)
                || family.Balance.UpwindEfficiencyMultiplier != 1
                || family.BadTackMultiplier != badTack
            )
                throw new Exception($"Unexpected defaults for {name}.");
            float nativePrice = category == "gaff" ? 11.25f : 9f;
            float nativePower = category == "gaff" ? .85f : 1;
            if (
                nativePrice * family.PriceFactor != pricePerMetre
                || nativePower * family.PowerFactor != power
            )
                throw new Exception($"Price or power changed for {name}.");

            Type Find(string suffix) =>
                assembly.GetType($"MoreSailwindSails.Sails.{name}.{suffix}", true);
            var register = Find(name + "Prefab").GetMethod("Register", flags);
            var sync = Find(name + "Rig")
                .GetMethod("SyncColor", BindingFlags.Instance | BindingFlags.NonPublic);
            if (
                !CalledMethods(register).Any(m => m.Name == "CreateStruckTemplate")
                || !CalledMethods(sync).Any(m => m.Name == "RecolorStruck")
            )
                throw new Exception($"Missing independent struck canvas for {name}.");
            var patch = Find($"Patches.{prefix}PowerPatch").GetMethod("Postfix", flags);
            if (
                !CalledMethods(register)
                    .Any(m => m.DeclaringType == typeof(FamilyDefinition) && m.Name == "Apply")
                || !CalledMethods(patch).Any(m => m.Name == "get_PowerFactor")
                || !baseRig.IsAssignableFrom(Find(name + "Rig"))
                || !CalledMethods(Find(name + "Prefab").GetMethod("ConfigureCollision", flags))
                    .Any(m => m.Name == "ConfigureTravel")
            )
                throw new Exception($"Missing family balance wiring for {name}.");
        }

        var sample = FamilyDefinition.Load(family: "Spencer");
        sample.Balance.PriceMultiplier = 1;
        sample.Balance.PowerMultiplier = .7f;
        sample.Validate(family: "Spencer");
        if (
            Math.Abs(sample.PriceFactor * 1.25f - 1) > .0001f
            || Math.Abs(sample.PowerFactor * .85f - .7f) > .0001f
        )
            throw new Exception("Custom gaff balance must compensate for native factors.");
        sample.Fitting.BaseHeightMultiplier = 1.25f;
        sample.Controls = null;
        sample.Category = "other";
        sample.Validate(family: "Spencer");
        if (
            sample.InstalledMass(fittedArea: 10) != 400
            || sample.BaseHeight(donorHeight: 8.8f) != 11
            || sample.InitialSheetLength(donorLength: .35f) != .35f
        )
            throw new Exception("Unexpected custom mass, height or donor trim.");
        if (sample.PriceFactor != 1 || sample.PowerFactor != .7f)
            throw new Exception("Changing category must preserve the configured totals.");

        void Reject(Action<FamilyDefinition> change)
        {
            var bad = FamilyDefinition.Load(family: "LooseFootedSpritsail");
            change(bad);
            try
            {
                bad.Validate(family: "LooseFootedSpritsail");
            }
            catch (InvalidDataException)
            {
                return;
            }
            throw new Exception("Invalid family accepted.");
        }
        Reject(d => d.Version = 2);
        Reject(d => d.Family = "Spencer");
        Reject(d => d.StruckTexture = null);
        Reject(d => d.StruckTexture = "absent.png");
        Reject(d => d.StruckTexture = d.StruckAsset + ".g.mesh");
        Reject(d => d.StruckAsset = null);
        Reject(d => d.StruckAsset = " ");
        Reject(d => d.StruckAsset = "absent");
        Reject(d => d.StruckAsset = "LooseFootedSpritsailMkABakedAsset");
        Reject(d => d.StruckAsset = "SpencerStruckBakedAsset");
        Reject(d => d.Category = "invalid");
        Reject(d => d.Balance.PriceMultiplier = -1);
        Reject(d => d.Balance.PowerMultiplier = float.NaN);
        Reject(d => d.Balance.UpwindEfficiencyMultiplier = float.PositiveInfinity);
        Reject(d => d.Balance.BadTackMultiplier = 1.2f);
        Reject(d => d.Balance.MassPerSquareMeter = 0);
        Reject(d => d.Fitting.BaseHeightMultiplier = float.NaN);
        Reject(d => d.Fitting.MaximumSheetAngle = 0);
        Reject(d => d.Fitting.MaximumSheetAngle = 91);
        Reject(d => d.Controls = new FamilyControls { InitialSheetTrim = 1.1f });
        Console.WriteLine(
            "PASS: family pricing, power, mass, fitting, trim, tack penalties and validation."
        );
    }
}
