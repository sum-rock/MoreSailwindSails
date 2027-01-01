// Reads versioned YAML resources from the same assembly as the baked meshes.
using System;
using System.IO;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization.NodeDeserializers;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal static class DefinitionReader
    {
        private static readonly IDeserializer Deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .WithDuplicateKeyChecking()
            .WithEnforceRequiredMembers()
            // Otherwise an explicit null silently becomes zero for settings like initialSheetTrim.
            .WithoutNodeDeserializer<NullNodeDeserializer>()
            .Build();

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
            try
            {
                using (var reader = new StreamReader(stream))
                    return (T)(
                        Deserializer.Deserialize(input: reader, type: typeof(T))
                        ?? throw new InvalidDataException("Empty definition.")
                    );
            }
            catch (YamlException error)
            {
                throw new InvalidDataException(
                    $"Invalid YAML at {error.Start}: {error.Message}",
                    error
                );
            }
        }
    }
}
