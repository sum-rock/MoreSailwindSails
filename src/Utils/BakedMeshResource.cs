using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MoreSailwindSails
{
    // Validates each factory's embedded mesh once and reads fresh arrays without retaining a byte copy.
    internal sealed class BakedMeshResource
    {
        private readonly string name;

        internal BakedMeshResource(string asset, string hash)
        {
            name = asset + ".g.mesh";
            using (var reader = new BinaryReader(Open()))
            using (var sha = SHA256.Create())
            {
                var version = Encoding.ASCII.GetString(reader.ReadBytes(4));
                reader.BaseStream.Position = 0;
                var actual = BitConverter
                    .ToString(sha.ComputeHash(reader.BaseStream))
                    .Replace("-", "");
                if (version != "MSS1" || actual != hash)
                    throw new InvalidDataException(
                        $"Incompatible baked mesh {name} (expected MSS1 and matching factory hash)."
                    );
            }
        }

        private Stream Open() =>
            typeof(BakedMeshResource).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException($"Missing embedded baked mesh {name}.");

        private T[] Read<T>(int offset, int count, int stride, Func<BinaryReader, T> read)
        {
            using (var reader = new BinaryReader(Open()))
            {
                if (
                    offset < 4
                    || count < 0
                    || offset + (long)count * stride > reader.BaseStream.Length
                )
                    throw new InvalidDataException(
                        $"Invalid array in baked mesh {name} at offset {offset}."
                    );
                reader.BaseStream.Position = offset;
                var result = new T[count];
                for (int i = 0; i < count; i++)
                    result[i] = read(reader);
                return result;
            }
        }

        internal Vector3[] Vectors(int offset, int count) =>
            Read(
                offset: offset,
                count: count,
                stride: 12,
                read: r => new Vector3(x: r.ReadSingle(), y: r.ReadSingle(), z: r.ReadSingle())
            );

        internal Vector2[] UVs(int offset, int count) =>
            Read(
                offset: offset,
                count: count,
                stride: 8,
                read: r => new Vector2(x: r.ReadSingle(), y: r.ReadSingle())
            );

        internal int[] ShortIndices(int offset, int count) =>
            Read<int>(offset: offset, count: count, stride: 2, read: r => r.ReadUInt16());

        internal int[] Indices(int offset, int count) =>
            Read(offset: offset, count: count, stride: 4, read: r => r.ReadInt32());

        internal float[] Floats(int offset, int count) =>
            Read(offset: offset, count: count, stride: 4, read: r => r.ReadSingle());
    }
}
