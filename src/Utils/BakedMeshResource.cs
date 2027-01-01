// Index MSS2 resources once. Each decode gets an independent stream over the embedded bytes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace MoreSailwindSails
{
    internal enum BakeKind
    {
        Gaff,
        GaffStruck,
        Spritsail,
        SpritsailStruck,
        Staysail,
        FlyingSail,
        Spencer = 7, // Preserve the MSS2 wire IDs after retiring kind 6.
        SpencerStruck,
        StaysailStruck,
    }

    internal enum SectionType : byte
    {
        Text,
        Integer,
        Short,
        Float,
        UV,
        Vector,
        Rotation,
        Matrix,
    }

    internal struct MeshSection
    {
        internal SectionType Type;
        internal int Offset,
            Count;
    }

    internal sealed class BakedMeshResource
    {
        // MSS2 magic, 32-byte digest of the remaining bytes, then three Int32 fields.
        // Directory entries have a 14-byte prefix and a variable-length UTF-8 key.
        private const int HeaderSize = 48;
        private const int EntrySize = 14;
        private static readonly int[] Strides = { 1, 4, 2, 4, 8, 12, 16, 64 };
        private static readonly Dictionary<string, BakedMeshResource> Resources =
            new Dictionary<string, BakedMeshResource>();
        private readonly Dictionary<string, MeshSection> sections =
            new Dictionary<string, MeshSection>();
        private readonly Func<Stream> open;
        private readonly string name;
        private readonly BakeKind kind;
        internal readonly long PayloadStart;

        internal static BakedMeshResource Load(string asset, BakeKind expected)
        {
            lock (Resources)
            {
                if (!Resources.TryGetValue(asset, out var resource))
                {
                    string name = asset + ".g.mesh";
                    resource = new BakedMeshResource(
                        name: name,
                        expected: expected,
                        open: () =>
                            typeof(BakedMeshResource).Assembly.GetManifestResourceStream(name)
                    );
                    Resources.Add(asset, resource);
                }
                resource.Expect(expected);
                return resource;
            }
        }

        internal BakedMeshResource(string name, BakeKind expected, Func<Stream> open)
        {
            this.name = name;
            this.open = open;
            using (
                var reader = new BinaryReader(open() ?? throw Error("missing embedded resource"))
            )
            using (var sha = SHA256.Create())
            {
                var stream = reader.BaseStream;
                Require(stream.Length >= HeaderSize, "truncated header");
                Require(
                    Encoding.ASCII.GetString(reader.ReadBytes(4)) == "MSS2",
                    "unsupported version or magic (expected MSS2)"
                );
                var hash = reader.ReadBytes(32);
                kind = (BakeKind)reader.ReadInt32();
                Expect(expected);
                Require(
                    reader.ReadInt32() == stream.Length,
                    "incorrect file length or truncated resource"
                );
                int entries = reader.ReadInt32();
                Require(
                    entries > 0 && entries <= (stream.Length - HeaderSize) / (EntrySize + 1),
                    "invalid section count"
                );
                long offset = 0;
                for (int i = 0; i < entries; i++)
                {
                    Require(
                        stream.Length - stream.Position >= EntrySize,
                        "truncated section directory"
                    );
                    int size = reader.ReadByte();
                    int type = reader.ReadByte();
                    int position = reader.ReadInt32();
                    int length = reader.ReadInt32();
                    int count = reader.ReadInt32();
                    Require(
                        size > 0 && size <= stream.Length - stream.Position,
                        "invalid section name length"
                    );
                    string key = Encoding.UTF8.GetString(reader.ReadBytes(size));
                    Require(!sections.ContainsKey(key), $"duplicate section {key}");
                    Require(
                        type < Strides.Length
                            && count >= 0
                            && length == (long)count * Strides[type],
                        $"{key}: invalid type, length or count"
                    );
                    Require(
                        position == offset && offset + length <= stream.Length,
                        $"{key}: invalid offset or range"
                    );
                    sections.Add(
                        key,
                        new MeshSection
                        {
                            Type = (SectionType)type,
                            Offset = position,
                            Count = count,
                        }
                    );
                    offset += length;
                }
                PayloadStart = stream.Position;
                Require(
                    PayloadStart + offset == stream.Length,
                    "section ranges do not match payload length"
                );
                stream.Position = 36;
                Require(hash.SequenceEqual(sha.ComputeHash(stream)), "SHA-256 integrity failure");
            }
        }

        private void Expect(BakeKind expected) =>
            Require(kind == expected, $"wrong asset kind {kind}, expected {expected}");

        internal InvalidDataException Error(string reason) =>
            new InvalidDataException($"{name}: {reason}.");

        internal void Require(bool valid, string reason)
        {
            if (!valid)
                throw Error(reason);
        }

        internal bool Has(string key) => sections.ContainsKey(key);

        internal MeshSection Section(string key)
        {
            if (!sections.TryGetValue(key, out var section))
                throw Error($"missing section {key}");
            return section;
        }

        internal int SectionCount => sections.Count;

        internal BakeReader Open() =>
            new BakeReader(resource: this, input: new BinaryReader(open()));

        // Only immutable assemblies may be reused across cuts and instances.
        private object shared;

        internal void ClearShared()
        {
            lock (this)
                shared = null;
        }

        internal T ReadShared<T>(Func<BakeReader, T> decode)
            where T : class
        {
            lock (this)
            {
                if (shared == null)
                    shared = Read(decode);
                return (T)shared;
            }
        }

        internal T Read<T>(Func<BakeReader, T> decode)
        {
            using (var reader = Open())
                return decode(reader);
        }
    }
}
