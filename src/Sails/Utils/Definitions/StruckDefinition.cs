// Validates the shared mesh and dye texture independently of mast sail balance.
using System.IO;
using System.Runtime.Serialization;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    [DataContract]
    internal class StruckDefinition
    {
        [DataMember(Name = "version", IsRequired = true)]
        internal int Version;

        [DataMember(Name = "family", IsRequired = true)]
        internal string Family;

        [DataMember(Name = "struckAsset", IsRequired = true)]
        internal string StruckAsset;

        [DataMember(Name = "struckTexture", IsRequired = true)]
        internal string StruckTexture;

        internal BakedMeshResource StruckResource { get; private set; }

        internal void ValidateStruck(string family, BakeKind kind)
        {
            string resource = family + ".family.json";
            if (Version != 1 || Family != family)
                throw new InvalidDataException(
                    $"{resource}: expected version 1 and family '{family}'."
                );
            if (string.IsNullOrWhiteSpace(StruckAsset))
                throw new InvalidDataException($"{resource}: missing struckAsset.");
            if (
                string.IsNullOrWhiteSpace(StruckTexture)
                || !StruckTexture.EndsWith(".png", System.StringComparison.Ordinal)
                || typeof(StruckDefinition).Assembly.GetManifestResourceInfo(StruckTexture) == null
            )
                throw new InvalidDataException(
                    $"{resource}: missing struckTexture '{StruckTexture}'."
                );
            try
            {
                StruckResource = BakedMeshResource.Load(asset: StruckAsset, expected: kind);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(
                    $"{resource}: invalid struckAsset. {error.Message}",
                    error
                );
            }
        }
    }
}
