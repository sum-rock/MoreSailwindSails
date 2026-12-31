// Validate the shared native sheet endpoints and visual halyard before cloning the donor.
using System;
using System.IO;
using System.Runtime.Serialization;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Ropes;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    [DataContract]
    internal struct LooseFootedHardware
    {
        [DataMember(Name = "sheetAttachment", IsRequired = true)]
        public HardwareDefinition SheetAttachment;

        [DataMember(Name = "reefAttachment", IsRequired = true)]
        public HardwareDefinition ReefAttachment;
    }

    [DataContract]
    internal sealed class LooseFootedLayout
    {
        internal const string Resource = "LooseFootedSpritsail.rig.json";
        private static readonly Lazy<LooseFootedLayout> spritsail = Load(
            resource: Resource,
            spar: "Sprit"
        );
        private static readonly Lazy<LooseFootedLayout> spencer = Load(
            resource: "Spencer.rig.json",
            spar: "Gaff"
        );
        internal static LooseFootedLayout Spritsail => spritsail.Value;
        internal static LooseFootedLayout Spencer => spencer.Value;

        private static Lazy<LooseFootedLayout> Load(string resource, string spar) =>
            new Lazy<LooseFootedLayout>(() =>
            {
                var result = DefinitionReader.Read<LooseFootedLayout>(resource: resource);
                result.Validate(resource: resource, spar: spar);
                return result;
            });

        [DataMember(Name = "version", IsRequired = true)]
        internal int Version;

        [DataMember(Name = "hardware", IsRequired = true)]
        internal LooseFootedHardware Hardware;

        // Both native jib controllers get their own rotating endpoint at the same clew.
        [DataMember(Name = "sheet", IsRequired = true)]
        internal HardwareDefinition Sheet;

        [DataMember(Name = "halyard", IsRequired = true)]
        internal RopeDefinition Halyard;

        internal bool UsesGuide => Halyard.Anchors.Length >= 3;

        internal void Validate(string resource = Resource, string spar = "Sprit")
        {
            if (Version != 1)
                throw new InvalidDataException($"{resource}: unsupported version {Version}.");
            // The cloth refresh writes local coordinates in these specific baked frames.
            CheckNode(
                key: "hardware.sheetAttachment",
                node: Hardware.SheetAttachment,
                parent: "ClothBone"
            );
            CheckNode(key: "hardware.reefAttachment", node: Hardware.ReefAttachment, parent: spar);
            CheckNode(key: "sheet", node: Sheet, parent: "SheetAttachment");
            if (string.IsNullOrWhiteSpace(Halyard.Name))
                throw new InvalidDataException($"{resource}: missing halyard.name.");
            if (Halyard.Material != "Reef" && Halyard.Material != "Angle")
                throw new InvalidDataException(
                    $"{resource}: invalid halyard.material '{Halyard.Material}'."
                );
            if (Halyard.Visibility != "ReefBound")
                throw new InvalidDataException(
                    $"{resource}: invalid halyard.visibility '{Halyard.Visibility}'."
                );
            var anchors = Halyard.Anchors;
            if (spar == "Gaff")
            {
                if (
                    anchors == null
                    || anchors.Length != 4
                    || anchors[0] != "ReefController"
                    || anchors[1] != "MastGuide"
                    || anchors[2] != "ReefAttachment"
                    || anchors[3] != "SheetAttachment"
                )
                    throw new InvalidDataException(
                        $"{resource}: halyard.anchors must lead through the mast and gaff blocks to the clew."
                    );
            }
            else if (
                anchors == null
                || (anchors.Length != 2 && anchors.Length != 3)
                || anchors[0] != "ReefController"
                || anchors[anchors.Length - 1] != "ReefAttachment"
                || (UsesGuide && anchors[1] != "MastGuide")
            )
                throw new InvalidDataException(
                    $"{resource}: halyard.anchors must run from ReefController to ReefAttachment, optionally through MastGuide."
                );

            void CheckNode(string key, HardwareDefinition node, string parent)
            {
                if (string.IsNullOrWhiteSpace(node.Name) || node.Parent != parent)
                    throw new InvalidDataException(
                        $"{resource}: {key} requires a name and parent '{parent}', got '{node.Name}' and '{node.Parent}'."
                    );
            }
        }
    }
}
