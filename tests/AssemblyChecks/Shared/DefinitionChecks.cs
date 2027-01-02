// Exercises the deployed resources and verifies the hooks that consume the registry.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.TopsailGaff;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using MoreSailwindSails.Sails.Utils.Resources;
using MoreSailwindSails.Sails.Utils.Ropes;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Shared;

internal static class DefinitionChecks
{
    internal static void Run()
    {
        CheckResourceLifetime();
        CheckCuts(
            family: SailRegistry.Gaffs,
            first: 408,
            marks: new[] { "A", "AR", "B", "BR", "C", "CR", "D", "DR" },
            label: "Topsail Gaff",
            prefix: "TopsailGaff"
        );
        CheckCuts(
            family: SailRegistry.Spritsails,
            first: 404,
            marks: new[] { "A", "B", "C", "D" },
            label: "Loose Footed Spritsail",
            prefix: "Spritsail"
        );
        CheckCuts(
            family: SailRegistry.Spencers,
            first: 416,
            marks: new[] { "A" },
            label: "Spencer",
            prefix: "Spencer"
        );
        var shared = SailRegistry.Gaffs.Cuts[0].CreateAsset().Struck;
        if (SailRegistry.Gaffs.Cuts.Any(c => !ReferenceEquals(shared, c.CreateAsset().Struck)))
            throw new Exception("Gaff cuts must share the family's struck assembly.");
        var bundle = SailRegistry.Spritsails.Cuts[0].CreateAsset().Struck;
        if (SailRegistry.Spritsails.Cuts.Any(c => !ReferenceEquals(bundle, c.CreateAsset().Struck)))
            throw new Exception("Spritsail cuts must share the family's struck assembly.");
        var spencer = LooseFootedLayout.Spencer;
        if (
            !spencer.UsesGuide
            || spencer.Hardware.ReefAttachment.Parent != "Gaff"
            || spencer.Halyard.Name != "Spencer halyard"
            || !spencer.Halyard.Anchors.SequenceEqual(
                new[] { "ReefController", "MastGuide", "ReefAttachment", "SheetAttachment" }
            )
        )
            throw new Exception("Invalid Spencer rig");
        CheckCuts(
            family: SailRegistry.FlyingSails,
            first: 400,
            marks: new[] { "" },
            label: "Fisherman's Flying Sail",
            prefix: "FishermansFlyingSail"
        );
        CheckCuts(
            family: SailRegistry.Staysails,
            first: 401,
            marks: new[] { "A", "B", "C" },
            label: "Fisherman's Staysail",
            prefix: "FishermansStaysail"
        );
        var resources = typeof(SailRegistry).Assembly.GetManifestResourceNames();
        if (
            typeof(SailRegistry).Assembly.GetReferencedAssemblies().Any(a => a.Name == "YamlDotNet")
            || !resources.Contains("YamlDotNet.LICENSE.txt")
            || resources.Any(n => n.EndsWith(".sail.json") || n.EndsWith(".family.json"))
        )
            throw new Exception(
                "Expected a standalone plugin with YAML definitions and parser license."
            );
        if (resources.Any(n => n.EndsWith(".rig.yaml", StringComparison.Ordinal)))
            throw new Exception("Standalone rig resource still embedded.");
        var embedded = resources.Count(n => n.EndsWith(".sail.yaml", StringComparison.Ordinal));
        if (
            SailRegistry.Gaffs.Cuts.Count
                + SailRegistry.Spritsails.Cuts.Count
                + SailRegistry.Spencers.Cuts.Count
                + SailRegistry.FlyingSails.Cuts.Count
                + SailRegistry.Staysails.Cuts.Count
            != embedded
        )
            throw new Exception("An embedded cut failed registration.");
        FamilyBalanceChecks.Run();
        CheckValidation();
        CheckRigging();
        CheckSpritsailRigging();
        Console.WriteLine(
            "PASS: embedded sail identities, binary readers, shipyard hooks, validation and rig layouts."
        );
    }

    private static void CheckResourceLifetime()
    {
        const BindingFlags flags =
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var resources = typeof(SailResources);
        var setup = Instructions(resources.GetMethod("CreateContainer", flags)).ToArray();
        int attach = Array.FindIndex(
            setup,
            i => i.Operand is MethodBase m && m.Name == "AddComponent"
        );
        int inactive = Array.FindIndex(
            setup,
            i => i.Operand is MethodBase m && m.Name == "SetActive"
        );
        int parent = Array.FindIndex(
            setup,
            i => i.Operand is MethodBase m && m.Name == "SetParent"
        );
        if (
            attach < 0
            || inactive <= attach
            || setup[inactive - 1].Code != OpCodes.Ldc_I4_0
            || parent <= inactive
        )
            throw new Exception(
                "Attach the canvas owner before deactivating and parenting the template."
            );

        var rollback = CalledMethods(resources.GetMethod("Dispose", flags)).ToArray();
        var teardown = CalledMethods(typeof(SailCanvas).GetMethod("OnDestroy", flags)).ToArray();
        if (
            !rollback.Any(m => m.Name == "Destroy")
            || !rollback.Any(m => m.Name == "Dispose")
            || !teardown.Any(m => m.Name == "Destroy")
            || !teardown.Any(m => m.Name == "Clear")
        )
            throw new Exception(
                "Failed builds must release pending meshes, container, canvas and materials."
            );
    }

    private static void CheckCuts<T>(
        SailFamily<T> family,
        int first,
        string[] marks,
        string label,
        string prefix
    )
    {
        string name = label.Replace(" ", "").Replace("'", "");
        const BindingFlags flags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var builder = typeof(T).Assembly.GetType($"{typeof(T).Namespace}.{name}Prefab", true);
        var register = builder.GetMethod("Register", flags | BindingFlags.Static);
        var buildCalls = CalledMethods(register).ToArray();
        var container = Array.FindIndex(
            buildCalls,
            m => m.DeclaringType == typeof(SailResources) && m.Name == "CreateContainer"
        );
        var create = Array.FindIndex(
            buildCalls,
            m => m.DeclaringType == typeof(Sails.Utils.Prefabs.SailPrefab) && m.Name == "Create"
        );
        if (
            container < 0
            || create <= container
            || register.GetMethodBody().ExceptionHandlingClauses.Count == 0
        )
            throw new Exception(
                $"{name} must create its container before building the sail and handle build failure."
            );
        var resourceCalls = buildCalls
            .Where(m => m.DeclaringType == typeof(SailResources))
            .ToArray();
        if (!resourceCalls.Any(m => m.Name == "LoadCanvas"))
            throw new Exception($"{name} must use the shared canvas owner.");
        if (
            family.Definition == null
                ? resourceCalls.Count(m => m.Name == "CreateMesh") != 2
                : !resourceCalls.Any(m => m.Name == "GetMesh")
        )
            throw new Exception($"{name} must register template meshes with the shared owner.");

        var rig = typeof(T).Assembly.GetType($"{typeof(T).Namespace}.{name}Rig", true);
        var instructions = rig.GetMethods(flags | BindingFlags.Instance | BindingFlags.Static)
            .SelectMany(Instructions);
        if (instructions.Any(i => i.Operand is MemberInfo member && member.Name == "CreateAsset"))
            throw new Exception($"{name} decodes the bake during rig initialization.");

        var ids = family.Cuts.Select(c => c.PrefabIndex).ToArray();
        if (!ids.SequenceEqual(ids.OrderBy(i => i)))
            throw new Exception($"Unexpected {name} ordering.");
        foreach (var cut in family.Cuts)
        {
            if (cut.CreateAsset() == null)
                throw new Exception($"Could not decode {cut.Asset}.");
            Console.WriteLine($"Decoded {cut.PrefabIndex} {cut.DisplayName} from {cut.Asset}");
        }
        for (int i = 0; i < marks.Length; i++)
        {
            var cut = family.Cuts.Single(c => c.PrefabIndex == first + i);
            string mark = marks[i];
            string stem = mark.Length == 0 ? name : $"{name}Mk{mark}";
            string displayName = mark.Length == 0 ? label : $"{label} Mk.{mark}";
            if (
                cut.DisplayName != displayName
                || cut.Texture != stem + ".png"
                || cut.Asset != stem + (family.Definition == null ? "BakedMesh" : "BakedAsset")
            )
                throw new Exception($"Incorrect identity or resource for {name} {marks[i]}.");
        }
        foreach (
            var (patch, hook, method) in new[]
            {
                ("RegistrationPatch", "Postfix", "Register"),
                ("ShipyardPatch", "Postfix", "AddToShipyard"),
                ("ShipyardFallbackPatch", "Prefix", "AddToShipyard"),
            }
        )
        {
            var type = typeof(T).Assembly.GetType(
                $"MoreSailwindSails.Sails.{name}.Patches.{prefix}{patch}",
                true
            );
            var handler = type.GetMethod(hook, BindingFlags.NonPublic | BindingFlags.Static);
            if (patch == "RegistrationPatch")
            {
                var before = handler.GetCustomAttribute<HarmonyBefore>()?.info.before;
                if (
                    before == null
                    || !before.Contains("com.nandbrew.shipyardexpansion")
                    || !before.Contains("NatoriusG.AllSailsAllShipyards")
                )
                    throw new Exception(
                        $"{name} must register before Shipyard Expansion and All Sails."
                    );
            }
            var calls = CalledMethods(handler);
            if (!calls.Any(m => m.DeclaringType == typeof(SailFamily<T>) && m.Name == method))
                throw new Exception($"Missing {name} {patch} hook.");
        }
    }

    private static void CheckValidation()
    {
        var sample = DefinitionReader.Read<SailRecord>(resource: "TopsailGaffMkA.sail.yaml");
        sample.PrefabIndex = 417;
        sample.DisplayName = "Example cut";
        var records = new Dictionary<string, SailRecord> { { "extra", sample } };
        var resources = typeof(SailRegistry).Assembly.GetManifestResourceNames();
        var errors = new List<string>();
        SailRecord[] Check() =>
            SailRegistry
                .Validate(records: records, resources: resources, report: errors.Add)
                .ToArray();
        if (Check().Single().PrefabIndex != 417 || errors.Count != 0)
            throw new Exception("Compatible additional cut rejected.");
        void Reject(SailRecord bad, string field)
        {
            errors.Clear();
            records["bad"] = bad;
            var valid = Check();
            if (
                valid.Length != (bad.PrefabIndex == 417 ? 0 : 1)
                || !errors.Single().Contains(field)
                || !errors.Single().Contains("bad")
            )
                throw new Exception($"Expected isolated {field} error.");
        }
        Reject(sample, "Duplicate");
        sample.PrefabIndex = 418;
        Reject(sample with { Version = 2 }, "version");
        Reject(sample with { PrefabIndex = 0 }, "prefabIndex");
        Reject(sample with { Family = "unknown" }, "family");
        Reject(sample with { Family = "LooseFootedSpritsail" }, "asset");
        Reject(sample with { Texture = null }, "texture");
        Reject(sample with { Texture = "absent.png" }, "absent.png");
        Reject(sample with { Asset = "absent" }, "absent");
        resources = resources.Where(r => r != sample.Asset + ".g.mesh").ToArray();
        records.Remove("extra");
        errors.Clear();
        records["bad"] = sample;
        if (Check().Length != 0 || !errors.Single().Contains(sample.Asset + ".g.mesh"))
            throw new Exception("Missing binary was accepted.");
        void RejectYaml<T>(string yaml, string message)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(yaml));
            try
            {
                DefinitionReader.Parse<T>(stream: stream);
                throw new Exception($"Invalid definition accepted: {yaml}");
            }
            catch (InvalidDataException error) when (error.Message.Contains(message)) { }
        }
        const string cut =
            "version: 1\nfamily: Spencer\nprefabIndex: 416\ndisplayName: Example\nasset: A\ntexture: A.png\n";
        RejectYaml<SailRecord>("version: 1", "family");
        RejectYaml<SailRecord>("version: [", "Invalid YAML");
        RejectYaml<SailRecord>(cut + "version: 2", "duplicate key");
        RejectYaml<SailRecord>("version: invalid", "Invalid YAML");
        RejectYaml<SailRecord>(cut + "---\n" + cut, "Invalid YAML");
        RejectYaml<SailRecord>(cut + "textrue: A.png", "textrue");
        RejectYaml<FamilyControls>("{}", "initialSheetTrim");
        RejectYaml<FamilyControls>("initialSheetTrim: null", "Invalid YAML");
        RejectYaml<SailRecord>("", "Empty definition");
        RejectYaml<SailBalance>(
            "priceMultiplier: 1\npowerMultiplier: 1\nupwindEfficiencyMultiplier: 1\nmassPerSquareMeter: 1\nbadTackMultipler: 0.9",
            "badTackMultipler"
        );

        const string struckOnly = "FishermansStaysail.family.yaml";
        try
        {
            DefinitionReader.ReadRig<LooseFootedLayout>(resource: struckOnly);
            throw new Exception("Family without a rig accepted as a mast sail layout.");
        }
        catch (InvalidDataException error)
            when (error.Message.Contains(struckOnly) && error.Message.Contains("rig")) { }
    }

    private static void CheckSpritsailRigging()
    {
        const string resource = LooseFootedLayout.Resource;
        var layout = LooseFootedLayout.Spritsail;
        if (
            layout.Hardware.SheetAttachment.Name != "SheetLineAttachment"
            || layout.Hardware.SheetAttachment.Parent != "ClothBone"
            || layout.Hardware.ReefAttachment.Name != "ReefLineAttachment"
            || layout.Hardware.ReefAttachment.Parent != "Sprit"
            || layout.Sheet.Name != "clew tie"
            || layout.Sheet.Parent != "SheetAttachment"
            || layout.Halyard.Name != "Spritsail halyard"
            || layout.Halyard.Material != "Reef"
            || layout.Halyard.Visibility != "ReefBound"
            || !layout.UsesGuide
            || !layout.Halyard.Anchors.SequenceEqual(
                new[] { "ReefController", "MastGuide", "ReefAttachment" }
            )
        )
            throw new Exception("Spritsail control layout changed.");

        void Reject(Action<LooseFootedLayout> change, string field)
        {
            var bad = DefinitionReader.ReadRig<LooseFootedLayout>(resource: resource);
            change(bad);
            try
            {
                bad.Validate();
            }
            catch (InvalidDataException error)
                when (error.Message.Contains(resource) && error.Message.Contains("rig." + field))
            {
                return;
            }
            throw new Exception($"Invalid spritsail {field} accepted.");
        }
        Reject(r => r.Hardware.ReefAttachment.Parent = "ClothBone", "hardware.reefAttachment");
        Reject(r => r.Hardware.SheetAttachment.Name = " ", "hardware.sheetAttachment");
        Reject(r => r.Sheet.Parent = "Sprit", "sheet");
        Reject(r => r.Halyard.Material = "missing", "halyard.material");
        Reject(r => r.Halyard.Visibility = "AngleBound", "halyard.visibility");
        Reject(r => r.Halyard.Anchors = null, "halyard.anchors");
        Reject(r => r.Halyard.Anchors[1] = "missing", "halyard.anchors");
        Reject(r => r.Halyard.Anchors[2] = "MastGuide", "halyard.anchors");
        var direct = DefinitionReader.ReadRig<LooseFootedLayout>(resource: resource);
        direct.Halyard.Anchors = new[] { "ReefController", "ReefAttachment" };
        direct.Validate();
        if (direct.UsesGuide)
            throw new Exception("Direct halyard unexpectedly requires a mast guide.");
    }

    private static void CheckRigging()
    {
        var rig = TopsailGaffLayout.Shared;
        rig.Validate(sheetPoints: 8);
        var hardware = rig.Hardware;
        if (
            hardware.SheetBlock.Parent != "Frame"
            || hardware.SheetAttachment.Parent != "Boom"
            || hardware.HalyardRoute.Parent != "Boom"
            || hardware.HalyardTie.Parent != "Boom"
            || rig.Sheet.Material != "Angle"
            || rig.Sheet.Visibility != "AngleBound"
            || rig.Halyard.Material != "Reef"
            || rig.Halyard.Visibility != "ReefBound"
            || !rig.Sheet.Anchors.SequenceEqual(
                new[]
                {
                    "SheetBlock",
                    "Boom",
                    "Boom",
                    "Boom",
                    "SheetBlock",
                    "SheetBlock",
                    "SheetBlock",
                    "SheetBlock",
                    "AngleController",
                }
            )
            || !rig.Halyard.Anchors.SequenceEqual(
                new[] { "ReefController", "MastGuide", "HalyardRoute", "HalyardTie" }
            )
        )
            throw new Exception("Gaff control layout changed.");
        void Reject(Action<TopsailGaffLayout> change, string field)
        {
            var bad = DefinitionReader.ReadRig<TopsailGaffLayout>(
                resource: TopsailGaffLayout.Resource
            );
            change(bad);
            try
            {
                bad.Validate(sheetPoints: 8);
            }
            catch (InvalidDataException e)
                when (e.Message.Contains(TopsailGaffLayout.Resource)
                    && e.Message.Contains("rig.")
                    && e.Message.Contains(field)
                )
            {
                return;
            }
            throw new Exception($"Invalid {field} accepted.");
        }
        Reject(r => r.Hardware.SheetBlock.Parent = "missing", "parent");
        Reject(r => r.Sheet.Anchors[1] = "missing", "anchors");
        Reject(r => r.Halyard.Anchors[2] = "missing", "anchors");
        Reject(r => r.Sheet.Visibility = "missing", "visibility");
        Reject(r => r.Halyard.Material = "missing", "material");
        const BindingFlags flags =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        var guide = typeof(TopsailGaffRopes).GetMethod("Guide", flags);
        var draw = typeof(TopsailGaffRopes).GetMethod("Draw", flags);
        if (
            !CalledMethods(guide).Any(m => m.Name == "Lerp")
            || !Instructions(guide).Any(i => Equals(i.Operand, 0.5f))
            || CalledMethods(draw)
                .Count(m => m.DeclaringType == typeof(BoundRope) && m.Name == "Draw") != 2
        )
            throw new Exception(
                "Gaff controls require two bound routes and midpoint guide fallback."
            );
    }
}
