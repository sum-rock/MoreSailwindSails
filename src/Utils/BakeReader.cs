// Decode typed, range-checked sections into the same Unity values used by the rigs.
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MoreSailwindSails
{
    internal sealed class BakeReader : IDisposable
    {
        private readonly BinaryReader input;
        private readonly BakedMeshResource resource;

        internal BakeReader(BakedMeshResource resource, BinaryReader input)
        {
            this.resource = resource;
            this.input = input;
        }

        public void Dispose() => input.Dispose();

        internal bool Has(string name) => resource.Has(name);

        internal void Require(bool valid, string reason) => resource.Require(valid, reason);

        private int Seek(string key, SectionType type, int? count = null)
        {
            var section = resource.Section(key);
            if (section.Type != type || (count.HasValue && count.Value != section.Count))
                throw resource.Error(
                    $"{key}: expected {type} count {count}, found {section.Type} count {section.Count}"
                );
            input.BaseStream.Position = resource.PayloadStart + section.Offset;
            return section.Count;
        }

        private T[] Array<T>(string key, SectionType type, Func<T> read, int? expected = null)
        {
            int count = Seek(key, type, expected);
            var values = new T[count];
            for (int i = 0; i < count; i++)
                values[i] = read();
            return values;
        }

        internal T[] Records<T>(string name, Func<string, T> read, int? expected = null)
        {
            int count = Int(name + ".count");
            Require(
                count > 0
                    && count <= resource.SectionCount
                    && (!expected.HasValue || expected == count),
                name + ": invalid record count"
            );
            var values = new T[count];
            for (int i = 0; i < count; i++)
                values[i] = read(name + "." + i + ".");
            return values;
        }

        internal string Text(string key) =>
            Encoding.UTF8.GetString(input.ReadBytes(Seek(key, SectionType.Text)));

        internal T Label<T>(string key)
            where T : struct
        {
            string label = Text(key);
            if (
                !Enum.TryParse<T>(label, out var result)
                || result.ToString() != label
                || !Enum.IsDefined(typeof(T), result)
            )
                throw resource.Error($"{key}: unknown {typeof(T).Name} '{label}'");
            return result;
        }

        internal float Float(string key)
        {
            Seek(key, SectionType.Float, 1);
            return input.ReadSingle();
        }

        internal float[] Floats(string key, int? count = null) =>
            Array(key, SectionType.Float, input.ReadSingle, count);

        internal int Int(string key)
        {
            if (resource.Section(key).Type == SectionType.Short)
            {
                Seek(key, SectionType.Short, 1);
                return input.ReadUInt16();
            }
            Seek(key, SectionType.Integer, 1);
            return input.ReadInt32();
        }

        internal bool Flag(string key)
        {
            int value = Int(key);
            Require(value == 0 || value == 1, key + ": invalid flag");
            return value == 1;
        }

        internal int Index(string key, int length)
        {
            int value = Int(key);
            Require(value >= 0 && value < length, key + ": invalid index");
            return value;
        }

        internal int[] Indices(string key, int? count = null) =>
            resource.Section(key).Type == SectionType.Short
                ? Array<int>(key, SectionType.Short, () => input.ReadUInt16(), count)
                : Array(key, SectionType.Integer, input.ReadInt32, count);

        internal int[] VertexIndices(string key, int vertices, int? count = null)
        {
            var values = Indices(key: key, count: count);
            Require(
                !System.Array.Exists(values, i => i < 0 || i >= vertices),
                key + ": invalid vertex index"
            );
            return values;
        }

        internal int[] Triangles(string key, int vertices)
        {
            var values = VertexIndices(key: key, vertices: vertices);
            Require(
                values.Length > 0 && values.Length % 3 == 0,
                key + ": invalid triangle indices"
            );
            return values;
        }

        private Vector3 ReadVector() =>
            new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());

        private Vector4 Column() =>
            new Vector4(
                input.ReadSingle(),
                input.ReadSingle(),
                input.ReadSingle(),
                input.ReadSingle()
            );

        internal Vector3 Vector(string key)
        {
            Seek(key, SectionType.Vector, 1);
            return ReadVector();
        }

        internal Vector3[] Vectors(string key, int? count = null) =>
            Array(key, SectionType.Vector, ReadVector, count);

        internal Vector2[] UVs(string key, int? count = null) =>
            Array(
                key,
                SectionType.UV,
                () => new Vector2(input.ReadSingle(), input.ReadSingle()),
                count
            );

        internal Quaternion Rotation(string key)
        {
            Seek(key, SectionType.Rotation, 1);
            return new Quaternion(
                input.ReadSingle(),
                input.ReadSingle(),
                input.ReadSingle(),
                input.ReadSingle()
            );
        }

        internal Matrix4x4 Matrix(string key)
        {
            Seek(key, SectionType.Matrix, 1);
            return new Matrix4x4(Column(), Column(), Column(), Column());
        }

        internal Vector3[][] Channel(string name, int count, int vertices) =>
            Records(
                name: name,
                read: p => Vectors(key: p + "Vertices", count: vertices),
                expected: count
            );

        internal int[][] Submeshes<T>(string prefix, int vertices, out T[] materials)
            where T : struct
        {
            materials = Records(prefix + "Submesh", p => Label<T>(p + "Material"));
            return Records(prefix + "Submesh", p => Triangles(p + "Triangles", vertices));
        }
    }
}
