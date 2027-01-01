// Reads versioned YAML resources from the same assembly as the baked meshes.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    [DataContract]
    internal struct FamilyRig<T>
    {
        [DataMember(Name = "rig", IsRequired = true)]
        public T Rig;
    }

    internal static class DefinitionReader
    {
        internal static T ReadRig<T>(string resource)
            where T : class =>
            Read<FamilyRig<T>>(resource: resource).Rig
            ?? throw new InvalidDataException($"{resource}: missing rig.");

        internal static T Read<T>(string resource)
        {
            using (
                var stream = typeof(DefinitionReader).Assembly.GetManifestResourceStream(resource)
            )
            {
                if (stream == null)
                    throw new InvalidDataException($"Missing definition {resource}.");
                try
                {
                    return Parse<T>(stream: stream);
                }
                catch (Exception error)
                {
                    throw new InvalidDataException($"{resource}: {error.Message}", error);
                }
            }
        }

        internal static T Parse<T>(Stream stream)
        {
            var yaml = new YamlStream();
            try
            {
                using (var reader = new StreamReader(stream))
                    yaml.Load(reader);
            }
            catch (YamlException error)
            {
                throw new InvalidDataException(
                    $"Invalid YAML at {error.Start}: {error.Message}",
                    error
                );
            }
            if (yaml.Documents.Count != 1)
                throw new InvalidDataException("Expected one YAML document.");
            return (T)Bind(node: yaml.Documents[0].RootNode, type: typeof(T), path: typeof(T).Name);
        }

        // Family balance and rigging read independent projections of the same mapping.
        // Only explicitly declared fields are configuration, including inherited fields.
        private static object Bind(YamlNode node, Type type, string path)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(string[]) && node is YamlSequenceNode sequence)
                return sequence
                    .Children.Select(
                        (item, i) =>
                            (string)Bind(node: item, type: typeof(string), path: $"{path}[{i}]")
                    )
                    .ToArray();

            if (node is YamlScalarNode scalar)
            {
                if (type == typeof(string))
                    return scalar.Value;
                if (
                    type == typeof(int)
                    && int.TryParse(
                        scalar.Value,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out int integer
                    )
                )
                    return integer;
                if (
                    type == typeof(float)
                    && float.TryParse(
                        scalar.Value,
                        NumberStyles.Float,
                        CultureInfo.InvariantCulture,
                        out float number
                    )
                )
                    return number;
            }
            if (
                !(node is YamlMappingNode mapping)
                || !type.IsDefined(typeof(DataContractAttribute), false)
            )
                throw new InvalidDataException($"{path}: expected {type.Name} at {node.Start}.");

            var result = Activator.CreateInstance(type);
            const BindingFlags flags =
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (var field in type.GetFields(flags))
            {
                var member = field.GetCustomAttribute<DataMemberAttribute>();
                if (member == null)
                    continue;
                string key = member.Name;
                if (mapping.Children.TryGetValue(key, out var value))
                    field.SetValue(
                        result,
                        Bind(node: value, type: field.FieldType, path: $"{path}.{key}")
                    );
                else if (member.IsRequired)
                    throw new InvalidDataException($"{path}: missing {key}.");
            }
            return result;
        }
    }
}
