using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MoreSailwindSails.BoatConfiguration;
using MoreSailwindSails.Controls.Configuration;
using MoreSailwindSails.Controls.Configuration.Boats;
using MoreSailwindSails.Stays.FishermansStay.Configuration;
using MoreSailwindSails.Stays.FishermansStay.Configuration.Boats;

namespace MoreSailwindSails.Tests.GeometryChecks.FishermansStay;

internal static class ProfileChecks
{
    internal static void Run()
    {
        foreach (var boat in BoatCatalog.All.Select(b => b.StayProfile).Where(s => s != null))
        {
            CheckCopies(boat);
            foreach (var group in boat.Stays)
            {
                CheckCopies(group);
                foreach (var variant in group.Variants)
                    CheckCopies(variant);
            }
        }
        foreach (var boat in BoatCatalog.All.Select(b => b.Controls).Where(c => c != null))
        {
            CheckCopies(boat);
            CheckCopies(boat.Ancestry);
            foreach (var group in boat.HalyardFallbacks)
            {
                CheckCopies(group);
                if (group.Fallback != null)
                    CheckCopies(group.Fallback);
            }
            foreach (var category in boat.SheetFallbacks)
            {
                CheckCopies(category);
                if (category.Fallback != null)
                {
                    CheckCopies(category.Fallback.Port);
                    CheckCopies(category.Fallback.Starboard);
                }
            }
        }
        CheckCatalog();
        ChronianChecks.Run();
        CaelanorChecks.Run();
        DhowChecks.Run();
        ShBaChecks.Run();
        foreach (string suffix in new[] { "", "(Clone)", "(Clone)(Clone)" })
        {
            string name = "BOAT Shroud Small (160)" + suffix;
            if (
                !ReferenceEquals(
                    BoatCatalog.Find(boatName: name)?.StayProfile,
                    ShBaStays.Definition
                )
                || !ReferenceEquals(
                    BoatCatalog.Find(boatName: name)?.Controls,
                    ShBaControls.Definition
                )
            )
                throw new Exception(
                    "Sh'ba must resolve to its authored stay and control profiles."
                );
        }
        if (!ReferenceEquals(BoatCatalog.All, BoatCatalog.All))
            throw new Exception("Catalog is rebuilt on access.");
        foreach (string suffix in new[] { "", "(Clone)", "(Clone)(Clone)" })
            if (BoatCatalog.Find(boatName: "BOAT LEOPARD (207)" + suffix) != null)
                throw new Exception("Leopard must remain unsupported pending compatibility work.");

        if (
            !ReferenceEquals(
                BoatCatalog
                    .Find(boatName: "BOAT medi medium (50)(Clone)(Clone)")
                    ?.Controls.Ancestry,
                BrigControls.Definition.Ancestry
            )
            || !BrigControls.Definition.Ancestry.Sections(56).SequenceEqual(new[] { 56, 5 })
            || BrigControls.Definition.Ancestry.Base(section: 56) != 5
            || BrigControls.Definition.Ancestry.Sections(-1).Length != 0
        )
            throw new Exception("Profile lookup or ordered mast ancestry changed.");

        foreach (
            var (boatName, boat) in new[]
            {
                ("BOAT junk small singleroof(90)", KakamStays.Definition),
                ("BOAT dhow small (10)", DhowStays.Definition),
            }
        )
        {
            foreach (string suffix in new[] { "", "(Clone)", "(Clone)(Clone)" })
                if (
                    !ReferenceEquals(
                        BoatCatalog.Find(boatName: boatName + suffix)?.StayProfile,
                        boat
                    )
                )
                    throw new Exception("Small boat compatibility lookup failed.");
            var variants = boat.Stays.Single().Variants;
            int aft = variants[0].Aft;
            foreach (int fore in variants.Select(v => v.Fore))
            foreach (bool hasMain in new[] { false, true })
            foreach (bool hasMizzen in new[] { false, true })
            {
                var active = new HashSet<int>();
                if (hasMain)
                    active.Add(fore);
                if (hasMizzen)
                    active.Add(aft);
                int count = variants.Count(v =>
                    v.Required.All(active.Contains) && !v.Forbidden.Any(active.Contains)
                );
                if (count != (hasMain && hasMizzen ? 1 : 0))
                    throw new Exception("Small boat stay requires its exact physical mast pair.");
            }
            if (variants.Any(v => v.Fore >= 55 || v.Aft >= 55))
                throw new Exception("Small boat support included a Bermuda rig or lost controls.");
        }

        var largeDhow = LargeDhowControls.Definition.Ancestry;
        if (
            !ReferenceEquals(
                BoatCatalog.Find("BOAT dhow large (30)(Clone)")?.Controls.Ancestry,
                largeDhow
            )
            || !largeDhow.Sections(3).SequenceEqual(new[] { 3, 2 })
            || !largeDhow.Sections(5).SequenceEqual(new[] { 5, 4 })
        )
            throw new Exception("Large dhow topmasts lost their matching lower sections.");
        // A topmast adds an upper forward stay choice while retaining the lower stay.
        foreach (int fore in new[] { 0, 1 })
        foreach (int main in new[] { 2, 4 })
        foreach (bool topmast in new[] { false, true })
        foreach (int mizzen in new[] { 6, 7, 8 })
        {
            var active = new HashSet<int> { fore, main, mizzen };
            if (topmast)
                active.Add(main + 1);
            foreach (var group in LargeDhowStays.Definition.Stays)
                if (
                    group.Variants.Count(s =>
                        s.Required.All(active.Contains) && !s.Forbidden.Any(active.Contains)
                    ) != (topmast && group == LargeDhowStays.Definition.Stays[0] ? 2 : 1)
                )
                    throw new Exception(
                        "Large dhow mast combination has missing or ambiguous stays."
                    );
        }

        var gloriana = GlorianaControls.Definition.Ancestry;
        if (
            !ReferenceEquals(
                BoatCatalog.Find(boatName: "BOAT GLORIANA (182)(Clone)")?.Controls.Ancestry,
                gloriana
            ) || !gloriana.Sections(section: 4).SequenceEqual(new[] { 4, 3 })
        )
            throw new Exception("Gloriana lost its connected mizzen or mast-specific controls.");
        // Native stays supply assets only: either custom group remains available
        // with both native stays removed. Topmast presence adds an upper stay choice.
        foreach (bool fore in new[] { false, true })
        foreach (bool main in new[] { false, true })
        foreach (bool mizzen in new[] { false, true })
        foreach (bool top in new[] { false, true })
        {
            var active = new HashSet<int>();
            if (fore)
                active.Add(1);
            if (main)
                active.Add(2);
            if (mizzen)
                active.Add(3);
            if (top)
                active.Add(4);
            int Available(FishermansStayGroupDefinition group) =>
                group.Variants.Count(v =>
                    v.Required.All(active.Contains) && !v.Forbidden.Any(active.Contains)
                );
            if (
                Available(GlorianaStays.Definition.Stays[0]) != (fore && main ? 1 : 0)
                || Available(GlorianaStays.Definition.Stays[1])
                    != (main && mizzen ? (top ? 2 : 1) : 0)
            )
                throw new Exception("Gloriana has missing or ambiguous stays for fitted supports.");
        }

        Reject<ArgumentException>(() => BrigControls.Definition.Ancestry.Sections(section: 127));
        Reject<ArgumentException>(() => BrigControls.Definition.Ancestry.Base(section: 127));
        MastAncestry Profile(IReadOnlyDictionary<int, int> parents) =>
            new MastAncestry(mastParents: parents);

        Reject<ArgumentException>(() => Profile(new Dictionary<int, int> { { 0, 1 } }));
        Reject<ArgumentException>(() => Profile(new Dictionary<int, int> { { 0, 0 } }));
        Reject<ArgumentException>(() => Profile(new Dictionary<int, int> { { 0, 1 }, { 1, 0 } }));
        Reject<ArgumentException>(() => Profile(new Dictionary<int, int> { { 0, -2 } }));
        var parents = new Dictionary<int, int> { { 0, -1 } };
        var profile = Profile(parents);
        parents[0] = 0;
        if (!profile.Sections(0).SequenceEqual(new[] { 0 }))
            throw new Exception("Caller mutation corrupted validated mast ancestry.");
        var sample = ShroudControls.Definition.SheetFallbacks[0];
        Reject<ArgumentException>(() =>
            new BoatControlDefinition(
                ancestry: BrigControls.Definition.Ancestry,
                sheetFallbacks: new[] { sample, sample }
            )
        );
        BoatControlDefinition HalyardProfile(params HalyardFallbackDefinition[] groups) =>
            new BoatControlDefinition(
                ancestry: CogControls.Definition.Ancestry,
                halyardFallbacks: groups
            );
        var seat = GlorianaControls.Definition.HalyardFallbacks[0].Fallback;
        var halyard = new HalyardFallbackDefinition(mast: 57, fallback: seat);
        Reject<ArgumentException>(() => HalyardProfile(halyard, halyard));
        Reject<ArgumentException>(() =>
            HalyardProfile(new HalyardFallbackDefinition(mast: 127, fallback: seat))
        );
        Reject<ArgumentException>(() => new HalyardFallbackDefinition(mast: 57, fallback: null));
        Reject<ArgumentException>(() => new HalyardFallbackDefinition(mast: -1, fallback: seat));
        Reject<ArgumentException>(() => new HalyardFallbackDefinition(mast: 128, fallback: seat));
        Console.WriteLine(
            "PASS: immutable boat profiles and halyard groups, ordered mast ancestry, missing entries, duplicate groups/categories and invalid-fallback/cyclic-parent rejection."
        );
    }

    private static void CheckCatalog()
    {
        var stayOnly = new BoatRegistration(boatName: "stay only", stays: BrigStays.Definition);
        var controlsOnly = new BoatRegistration(
            boatName: "controls only",
            controls: CogControls.Definition
        );
        if (
            stayOnly.StayProfile != BrigStays.Definition
            || stayOnly.Controls != null
            || controlsOnly.Controls != CogControls.Definition
            || controlsOnly.StayProfile != null
        )
            throw new Exception("Each boat feature must be independently optional.");

        var all = BoatCatalog.All;
        CheckReadOnly(all);
        if (all.Select(b => b.BoatName).Distinct().Count() != all.Count)
            throw new Exception("Duplicate boat identity in a configuration catalog.");
        foreach (var entry in all)
        foreach (string suffix in new[] { "", "(Clone)", " (Clone)(Clone)" })
            if (!ReferenceEquals(BoatCatalog.Find(boatName: entry.BoatName + suffix), entry))
                throw new Exception("Configuration lookup changed for " + entry.BoatName + suffix);
        foreach (
            string unknown in new[]
            {
                null,
                "",
                "BOAT LEOPARD (207)",
                "BOAT medi medium (50) custom",
            }
        )
            if (BoatCatalog.Find(boatName: unknown) != null)
                throw new Exception("Unknown boat gained configuration: " + unknown);
    }

    // Reconstruct every authored definition using mutable arrays, then mutate all
    // inputs and try the exposed IList setters. Covers nested collections too.
    private static void CheckCopies(object original)
    {
        const BindingFlags flags =
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var type = original.GetType();
        var constructor = type.GetConstructors(flags).Single();
        var fields = constructor
            .GetParameters()
            .Select(p =>
                type.GetFields(flags)
                    .Single(f => string.Equals(f.Name, p.Name, StringComparison.OrdinalIgnoreCase))
            )
            .ToArray();
        var arguments = fields.Select(f => f.GetValue(original)).ToArray();
        for (int i = 0; i < arguments.Length; i++)
            if (arguments[i] is IList list)
            {
                var element = fields[i].FieldType.GetGenericArguments().Single();
                var copy = Array.CreateInstance(element, list.Count);
                list.CopyTo(copy, 0);
                arguments[i] = copy;
            }
        var rebuilt = constructor.Invoke(arguments);
        for (int i = 0; i < arguments.Length; i++)
            if (arguments[i] is Array input)
            {
                var exposed = (IList)fields[i].GetValue(rebuilt);
                var expected = exposed.Cast<object>().ToArray();
                for (int j = 0; j < input.Length; j++)
                    input.SetValue(null, j);
                if (!exposed.Cast<object>().SequenceEqual(expected))
                    throw new Exception(
                        "Mutable definition input: " + type.Name + "." + fields[i].Name
                    );
                CheckReadOnly(exposed);
            }
    }

    private static void CheckReadOnly(object collection)
    {
        if (collection is Array || collection is not IList list || !list.IsReadOnly)
            throw new Exception("Definition collection exposes mutable storage.");
        if (list.Count > 0)
            Reject<NotSupportedException>(() => list[0] = list[0]);
    }

    private static void Reject<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }
        throw new Exception("Expected " + typeof(T).Name + " for invalid profile lookup/data.");
    }
}
