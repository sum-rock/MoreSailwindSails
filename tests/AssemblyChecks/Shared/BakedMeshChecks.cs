// Verify the deployed DLL contains only the expected shared and cut-specific resources.
using System;
using System.Linq;
using System.Reflection;
using MoreSailwindSails.Sails.Utils.Definitions;

namespace MoreSailwindSails.Tests.AssemblyChecks.Shared;

internal static class BakedMeshChecks
{
    internal static void Run(Assembly assembly)
    {
        var keys = SailRegistry
            .Gaffs.Cuts.Select(c => c.Asset)
            .Concat(SailRegistry.Spritsails.Cuts.Select(c => c.Asset))
            .Concat(SailRegistry.Spencers.Cuts.Select(c => c.Asset))
            .Append(SailRegistry.Gaffs.Definition.StruckAsset)
            .Append(SailRegistry.Spritsails.Definition.StruckAsset)
            .Append(SailRegistry.Spencers.Definition.StruckAsset)
            .ToHashSet();
        foreach (
            var (asset, kind) in new[]
            {
                ("FishermansStayBakedMesh", BakeKind.Stay),
                ("FishermansStaysailStruckBakedAsset", BakeKind.StaysailStruck),
                ("FishermansFlyingSailBakedMesh", BakeKind.FlyingSail),
                ("FishermansStaysailMkABakedMesh", BakeKind.Staysail),
                ("FishermansStaysailMkBBakedMesh", BakeKind.Staysail),
                ("FishermansStaysailMkCBakedMesh", BakeKind.Staysail),
            }
        )
        {
            BakedMeshResource.Load(asset: asset, expected: kind);
            keys.Add(asset);
        }
        var resources = assembly
            .GetManifestResourceNames()
            .Where(n => n.EndsWith(".g.mesh", StringComparison.Ordinal))
            .ToHashSet();
        if (
            !resources.SetEquals(keys.Select(k => k + ".g.mesh"))
            || assembly.GetTypes().Any(t => keys.Contains(t.Name))
        )
            throw new Exception("Unexpected embedded bake or obsolete generated factory.");
        Console.WriteLine($"PASS: {keys.Count} self-contained embedded assets.");
    }
}
