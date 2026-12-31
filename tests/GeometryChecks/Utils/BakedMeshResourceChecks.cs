// Exercise malformed directories and family data independently of the embedded DLL.
using System;
using System.IO;
using System.Security.Cryptography;
using MoreSailwindSails.Sails.TopsailGaff;

namespace MoreSailwindSails.Tests.GeometryChecks.Utils;

internal static class BakedMeshResourceChecks
{
    internal static void Run()
    {
        const string name = "TopsailGaffMkABakedAsset.g.mesh";
        using var stream = typeof(BakedMeshResource).Assembly.GetManifestResourceStream(name);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        var bytes = copy.ToArray();
        void Reject(byte[] data, string reason, BakeKind expected = BakeKind.Gaff)
        {
            try
            {
                var resource = new BakedMeshResource(
                    name: name,
                    expected: expected,
                    open: () => data == null ? null : new MemoryStream(data)
                );
                new TopsailGaffReader(
                    resource: resource,
                    struck: BakeParity.Configured("TopsailGaff", "struckAsset", BakeKind.GaffStruck)
                ).Create();
            }
            catch (InvalidDataException error)
                when (error.Message.Contains(name) && error.Message.Contains(reason))
            {
                return;
            }
            throw new Exception($"Accepted invalid resource: {reason}");
        }
        Reject(null, "missing");
        Reject(bytes, "kind", BakeKind.Spritsail);
        Reject(bytes[..15], "truncated");
        Reject(bytes[..^1], "length");
        void Corrupt(int offset, string reason)
        {
            var data = (byte[])bytes.Clone();
            BitConverter.GetBytes(int.MaxValue).CopyTo(data, offset);
            Reject(data, reason);
        }
        Corrupt(0, "version");
        Corrupt(44, "section count");
        Corrupt(50, "offset");
        Corrupt(58, "count");
        Corrupt(bytes.Length - 4, "integrity");

        // Keep the checksum valid so these exercise the family decoder.
        var valid = new BakedMeshResource(
            name: name,
            expected: BakeKind.Gaff,
            open: () => new MemoryStream(bytes)
        );
        foreach (
            var (key, reason) in new[]
            {
                ("Tack", "index"),
                ("ReefPoses.count", "record count"),
                ("Sail.Submesh.0.Triangles", "vertex index"),
                ("ReefAnchors", "vertex index"),
                ("HoopVertices", "vertex index"),
                ("Sail.Submesh.0.Material", "unknown"),
            }
        )
        {
            var data = (byte[])bytes.Clone();
            var section = valid.Section(key);
            long offset = valid.PayloadStart + section.Offset;
            data[offset] = data[offset + 1] = 255;
            SHA256.HashData(data.AsSpan(36)).CopyTo(data, 4);
            Reject(data, reason);
        }
        var sprit = BakeParity.Spritsail("A");
        var first = sprit.Create();
        var second = sprit.Create();
        if (
            !ReferenceEquals(first.Fittings, second.Fittings)
            || !ReferenceEquals(first.CanvasUV, second.CanvasUV)
            || ReferenceEquals(first.Sail.Vertices, second.Sail.Vertices)
        )
            throw new Exception("Spritsail visual or cloth ownership changed.");
        var gaff = BakeParity.Gaff("AR");
        var a = gaff.Create();
        var b = gaff.Create();
        if (
            !ReferenceEquals(a.Routes, b.Routes)
            || !ReferenceEquals(a.Palette, b.Palette)
            || ReferenceEquals(a.ReefPoses[0].Vertices, b.ReefPoses[0].Vertices)
        )
            throw new Exception("Gaff visual or reef ownership changed.");
    }
}
