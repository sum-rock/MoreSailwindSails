// Exercises the deployed resources and verifies the hooks that consume the registry.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using MoreSailwindSails.Sails.TopsailGaff;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Ropes;
using static MoreSailwindSails.Tests.AssemblyChecks.Shared.IlReader;

namespace MoreSailwindSails.Tests.AssemblyChecks.Shared;

internal static class DefinitionChecks
{
    internal static void Run()
    {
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
        var embedded = typeof(SailRegistry)
            .Assembly.GetManifestResourceNames()
            .Count(n => n.EndsWith(".sail.json", StringComparison.Ordinal));
        if (SailRegistry.Gaffs.Cuts.Count + SailRegistry.Spritsails.Cuts.Count != embedded)
            throw new Exception("An embedded cut failed registration.");
        CheckValidation();
        CheckRigging();
        Console.WriteLine(
            "PASS: embedded sail identities, typed factories, shipyard hooks, validation and gaff rigging."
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
        string name = label.Replace(" ", "");
        var ids = family.Cuts.Select(c => c.PrefabIndex).ToArray();
        if (!ids.SequenceEqual(ids.OrderBy(i => i)))
            throw new Exception($"Unexpected {name} ordering.");
        var referenced = family
            .Cuts.Select(c => c.CreateAsset.Method.DeclaringType.Name)
            .ToHashSet();
        if (!referenced.SetEquals(family.Factories.Keys))
            throw new Exception($"A baked {name} cut is missing its JSON definition.");
        for (int i = 0; i < marks.Length; i++)
        {
            var cut = family.Cuts.Single(c => c.PrefabIndex == first + i);
            if (
                cut.DisplayName != $"{label} Mk.{marks[i]}"
                || cut.CreateAsset.Method.DeclaringType.Name != $"{name}Mk{marks[i]}BakedAsset"
                || cut.CreateAsset.Method.Name != "Create"
            )
                throw new Exception($"Incorrect identity or factory for {name} {marks[i]}.");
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
            var calls = CalledMethods(
                type.GetMethod(hook, BindingFlags.NonPublic | BindingFlags.Static)
            );
            if (!calls.Any(m => m.DeclaringType == typeof(SailFamily<T>) && m.Name == method))
                throw new Exception($"Missing {name} {patch} hook.");
        }
    }

    private static void CheckValidation()
    {
        var sample = DefinitionReader.Read<SailRecord>(resource: "TopsailGaffMkA.sail.json");
        sample.PrefabIndex = 416;
        sample.DisplayName = "Example cut";
        var records = new Dictionary<string, SailRecord> { { "extra", sample } };
        var resources = typeof(SailRegistry).Assembly.GetManifestResourceNames();
        var errors = new List<string>();
        SailRecord[] Check() =>
            SailRegistry
                .Validate(records: records, resources: resources, report: errors.Add)
                .ToArray();
        if (Check().Single().PrefabIndex != 416 || errors.Count != 0)
            throw new Exception("Compatible additional cut rejected.");
        void Reject(SailRecord bad, string field)
        {
            errors.Clear();
            records["bad"] = bad;
            var valid = Check();
            if (
                valid.Length != (bad.PrefabIndex == 416 ? 0 : 1)
                || !errors.Single().Contains(field)
                || !errors.Single().Contains("bad")
            )
                throw new Exception($"Expected isolated {field} error.");
        }
        Reject(sample, "Duplicate");
        sample.PrefabIndex = 417;
        Reject(sample with { Version = 2 }, "version");
        Reject(sample with { PrefabIndex = 400 }, "reserved");
        Reject(sample with { Family = "unknown" }, "family");
        Reject(sample with { Family = "LooseFootedSpritsail" }, "asset");
        Reject(sample with { Asset = "absent" }, "absent");
        resources = resources.Where(r => r != sample.Asset + ".g.mesh").ToArray();
        records.Remove("extra");
        errors.Clear();
        records["bad"] = sample;
        if (Check().Length != 0 || !errors.Single().Contains(sample.Asset + ".g.mesh"))
            throw new Exception("Missing binary was accepted.");
        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes("{\"version\":1}"));
            DefinitionReader.Parse<SailRecord>(stream: stream);
            throw new Exception("Incomplete definition accepted.");
        }
        catch (SerializationException) { }
    }

    private static void CheckRigging()
    {
        var rig = TopsailGaffRigging.Layout;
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
        void Reject(Action<TopsailGaffRigging> change, string field)
        {
            var bad = DefinitionReader.Read<TopsailGaffRigging>(
                resource: TopsailGaffRigging.Resource
            );
            change(bad);
            try
            {
                bad.Validate(sheetPoints: 8);
            }
            catch (InvalidDataException e) when (e.Message.Contains(field))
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
