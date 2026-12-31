// Validates all families together before the directory or shipyard sees a cut.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.FishermansStaysail.MkA;
using MoreSailwindSails.Sails.FishermansStaysail.MkB;
using MoreSailwindSails.Sails.FishermansStaysail.MkC;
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

        // These four rigs have fixed animation and mounting contracts for their save IDs.
        internal static readonly Dictionary<int, SailRecord> Fishermans =
            new Dictionary<int, SailRecord>();

        private static readonly Dictionary<int, string> FixedAssets = new Dictionary<int, string>
        {
            [FishermansFlyingSailPrefab.PrefabIndex] = "FishermansFlyingSailBakedMesh",
            [FishermansStaysailMkA.PrefabIndex] = "FishermansStaysailMkABakedMesh",
            [FishermansStaysailMkB.PrefabIndex] = "FishermansStaysailMkBBakedMesh",
            [FishermansStaysailMkC.PrefabIndex] = "FishermansStaysailMkCBakedMesh",
        };

        static SailRegistry()
        {
            var resources = typeof(SailRegistry).Assembly.GetManifestResourceNames();
            var records = new Dictionary<string, SailRecord>();
            foreach (
                var name in resources.Where(n => n.EndsWith(".sail.json", StringComparison.Ordinal))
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
                if (
                    record.Family == "FishermansStaysail"
                    || record.Family == "FishermansFlyingSail"
                )
                    Fishermans.Add(key: record.PrefabIndex, value: record);
                else if (record.Family == "TopsailGaff" && Gaffs.Definition != null)
                    Gaffs.Cuts.Add(
                        new SailDefinition<TopsailGaffAssetData>(
                            record: record,
                            factory: new TopsailGaffReader(
                                resource: Resource(record),
                                struck: Gaffs.Definition.StruckResource
                            ).Create
                        )
                    );
                else if (record.Family == "Spencer" && Spencers.Definition != null)
                    Spencers.Cuts.Add(
                        new SailDefinition<SpencerAssetData>(
                            record: record,
                            factory: new SpencerReader(
                                resource: Resource(record),
                                struck: Spencers.Definition.StruckResource
                            ).Create
                        )
                    );
                else if (record.Family == "LooseFootedSpritsail" && Spritsails.Definition != null)
                    Spritsails.Cuts.Add(
                        new SailDefinition<LooseFootedSpritsailAssetData>(
                            record: record,
                            factory: new LooseFootedSpritsailReader(
                                resource: Resource(record),
                                struck: Spritsails.Definition.StruckResource
                            ).Create
                        )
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
            FixedAssets.TryGetValue(cut.PrefabIndex, out var fixedAsset);
            bool fisherman =
                cut.Family == "FishermansStaysail" || cut.Family == "FishermansFlyingSail";
            if (
                cut.PrefabIndex <= 0
                || fisherman != (fixedAsset != null)
                || (fisherman && cut.Asset != fixedAsset)
            )
                return $"Invalid or reserved prefabIndex {cut.PrefabIndex}.";
            if (string.IsNullOrWhiteSpace(cut.DisplayName))
                return "Missing displayName.";
            if (
                !fisherman
                && cut.Family != "TopsailGaff"
                && cut.Family != "LooseFootedSpritsail"
                && cut.Family != "Spencer"
            )
                return $"Unknown family '{cut.Family}'.";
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

        private static BakedMeshResource Resource(SailRecord cut) =>
            BakedMeshResource.Load(
                asset: cut.Asset,
                expected: cut.Family == "TopsailGaff" ? BakeKind.Gaff
                    : cut.Family == "Spencer" ? BakeKind.Spencer
                    : cut.Family == "FishermansStaysail" ? BakeKind.Staysail
                    : cut.Family == "FishermansFlyingSail" ? BakeKind.FlyingSail
                    : BakeKind.Spritsail
            );
    }
}
