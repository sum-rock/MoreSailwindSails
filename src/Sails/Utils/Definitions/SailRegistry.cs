// Validates all families together before the directory or shipyard sees a cut.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.Spencer;
using MoreSailwindSails.Sails.TopsailGaff;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    [DataContract]
    internal struct SailRecord
    {
        [DataMember(Name = "version", IsRequired = true)]
        public int Version;

        [DataMember(Name = "family", IsRequired = true)]
        public string Family;

        [DataMember(Name = "prefabIndex", IsRequired = true)]
        public int PrefabIndex;

        [DataMember(Name = "displayName", IsRequired = true)]
        public string DisplayName;

        [DataMember(Name = "asset", IsRequired = true)]
        public string Asset;

        [DataMember(Name = "texture", IsRequired = true)]
        public string Texture;
    }

    internal static class SailRegistry
    {
        internal static readonly SailFamily<TopsailGaffAssetData> Gaffs =
            new SailFamily<TopsailGaffAssetData>(
                family: "TopsailGaff",
                register: TopsailGaffPrefab.Register
            );
        internal static readonly SailFamily<LooseFootedSpritsailAssetData> Spritsails =
            new SailFamily<LooseFootedSpritsailAssetData>(
                family: "LooseFootedSpritsail",
                register: LooseFootedSpritsailPrefab.Register
            );

        internal static readonly SailFamily<SpencerAssetData> Spencers =
            new SailFamily<SpencerAssetData>(family: "Spencer", register: SpencerPrefab.Register);

        internal static readonly SailFamily<FishermansFlyingSailMeshData> FlyingSails =
            new SailFamily<FishermansFlyingSailMeshData>(
                register: FishermansFlyingSailPrefab.Register
            );
        internal static readonly SailFamily<FishermansStaysailMeshData> Staysails =
            new SailFamily<FishermansStaysailMeshData>(register: FishermansStaysailPrefab.Register);

        static SailRegistry()
        {
            var resources = typeof(SailRegistry).Assembly.GetManifestResourceNames();
            var records = new Dictionary<string, SailRecord>();
            foreach (
                var name in resources.Where(n => n.EndsWith(".sail.yaml", StringComparison.Ordinal))
            )
            {
                try
                {
                    records.Add(name, DefinitionReader.Read<SailRecord>(resource: name));
                }
                catch (InvalidDataException error)
                {
                    Plugin.Log.LogError(error.Message);
                }
            }
            foreach (
                var record in Validate(
                    records: records,
                    resources: resources,
                    report: message => Plugin.Log.LogError(message)
                )
            )
            {
                if (record.Family == "FishermansFlyingSail")
                    FlyingSails.Add(
                        record: record,
                        factory: resource =>
                            new FishermansFlyingSailReader(resource: resource).Create()
                    );
                else if (record.Family == "FishermansStaysail")
                    Staysails.Add(
                        record: record,
                        factory: resource =>
                            new FishermansStaysailReader(resource: resource).Create()
                    );
                else if (record.Family == "TopsailGaff" && Gaffs.Definition != null)
                    Gaffs.Add(
                        record: record,
                        factory: resource =>
                            new TopsailGaffReader(
                                resource: resource,
                                struck: Gaffs.Definition.StruckResource
                            ).Create()
                    );
                else if (record.Family == "Spencer" && Spencers.Definition != null)
                    Spencers.Add(
                        record: record,
                        factory: resource =>
                            new SpencerReader(
                                resource: resource,
                                struck: Spencers.Definition.StruckResource
                            ).Create()
                    );
                else if (record.Family == "LooseFootedSpritsail" && Spritsails.Definition != null)
                    Spritsails.Add(
                        record: record,
                        factory: resource =>
                            new LooseFootedSpritsailReader(
                                resource: resource,
                                struck: Spritsails.Definition.StruckResource
                            ).Create()
                    );
            }
        }

        internal static IEnumerable<SailRecord> Validate(
            Dictionary<string, SailRecord> records,
            string[] resources,
            Action<string> report
        )
        {
            foreach (
                var group in records.GroupBy(pair => pair.Value.PrefabIndex).OrderBy(g => g.Key)
            )
            {
                if (group.Count() > 1)
                {
                    report(
                        $"Duplicate prefabIndex {group.Key}: {string.Join(", ", group.Select(pair => pair.Key))}"
                    );
                    continue;
                }
                var entry = group.First();
                var cut = entry.Value;
                string error = Error(cut: cut, resources: resources);
                if (error == null)
                    yield return cut;
                else
                    report($"{entry.Key}: {error}");
            }
        }

        private static string Error(SailRecord cut, string[] resources)
        {
            if (cut.Version != 1)
                return $"Unsupported version {cut.Version}.";
            if (cut.PrefabIndex <= 0)
                return $"Invalid prefabIndex {cut.PrefabIndex}.";
            if (string.IsNullOrWhiteSpace(cut.DisplayName))
                return "Missing displayName.";
            if (string.IsNullOrWhiteSpace(cut.Asset) || !resources.Contains(cut.Asset + ".g.mesh"))
                return $"Missing asset {cut.Asset}.g.mesh.";
            if (
                string.IsNullOrWhiteSpace(cut.Texture)
                || !cut.Texture.EndsWith(".png", StringComparison.Ordinal)
                || !resources.Contains(cut.Texture)
            )
                return $"Missing PNG texture '{cut.Texture}'.";
            try
            {
                Resource(cut);
                return null;
            }
            catch (InvalidDataException error)
            {
                return error.Message;
            }
        }

        internal static BakedMeshResource Resource(SailRecord cut)
        {
            BakeKind kind;
            switch (cut.Family)
            {
                case "FishermansFlyingSail":
                    kind = BakeKind.FlyingSail;
                    break;
                case "FishermansStaysail":
                    kind = BakeKind.Staysail;
                    break;
                case "TopsailGaff":
                    kind = BakeKind.Gaff;
                    break;
                case "LooseFootedSpritsail":
                    kind = BakeKind.Spritsail;
                    break;
                case "Spencer":
                    kind = BakeKind.Spencer;
                    break;
                default:
                    throw new InvalidDataException($"Unknown family '{cut.Family}'.");
            }
            return BakedMeshResource.Load(asset: cut.Asset, expected: kind);
        }
    }
}
