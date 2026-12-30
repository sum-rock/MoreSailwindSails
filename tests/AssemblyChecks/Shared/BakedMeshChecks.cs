using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace MoreSailwindSails.Tests.AssemblyChecks.Shared;

// Exercise the actual DLL's resource names, versions and hashes independently of GeometryChecks.
internal static class BakedMeshChecks
{
    internal static void Run(Assembly assembly)
    {
        var factories = assembly
            .GetTypes()
            .Where(t =>
                t.Name.EndsWith("BakedAsset", StringComparison.Ordinal)
                || t.Name.EndsWith("BakedMesh", StringComparison.Ordinal)
            )
            .ToArray();
        var resources = assembly
            .GetManifestResourceNames()
            .Where(name => name.EndsWith(".g.mesh", StringComparison.Ordinal))
            .ToHashSet();
        foreach (var factory in factories)
        {
            if (!resources.Remove(factory.Name + ".g.mesh"))
                throw new Exception($"Missing embedded mesh for {factory.Name}.");
            RuntimeHelpers.RunClassConstructor(factory.TypeHandle);
        }
        if (factories.Length < 19 || resources.Count != 0)
            throw new Exception(
                $"Expected at least 19 mesh factories, found {factories.Length}. Unused resources: {string.Join(", ", resources)}."
            );
        Console.WriteLine($"PASS: {factories.Length} embedded meshes match their factories.");
    }
}
