// Reads versioned JSON resources from the same assembly as the baked meshes.
using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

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

        internal static T Parse<T>(Stream stream) =>
            (T)(
                new DataContractJsonSerializer(typeof(T)).ReadObject(stream)
                ?? throw new InvalidDataException("Empty definition.")
            );
    }
}
