using System;
using System.IO;

namespace MoreSailwindSails.Tests.GeometryChecks.Utils;

// Both a missing resource and a mismatched factory must identify the affected asset.
internal static class BakedMeshResourceChecks
{
    internal static void Run()
    {
        Reject(asset: "MissingBakedMesh");
        Reject(asset: "FishermansStayBakedMesh");
    }

    private static void Reject(string asset)
    {
        try
        {
            _ = new BakedMeshResource(asset: asset, hash: "stale");
        }
        catch (InvalidDataException error)
            when (error.Message.Contains(asset, StringComparison.Ordinal))
        {
            return;
        }
        throw new Exception($"Accepted invalid mesh for {asset}.");
    }
}
