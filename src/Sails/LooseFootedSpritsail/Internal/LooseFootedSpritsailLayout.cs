// Validate the shared native sheet endpoints and visual halyard before cloning the donor.
using System;
using System.IO;
using System.Runtime.Serialization;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Ropes;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    [DataContract]
    internal struct SpritsailHardware
    {
        [DataMember(Name = "sheetAttachment", IsRequired = true)]
        public HardwareDefinition SheetAttachment;

        [DataMember(Name = "reefAttachment", IsRequired = true)]
        public HardwareDefinition ReefAttachment;
    }

    [DataContract]
    internal sealed class LooseFootedSpritsailLayout
    {
        internal const string Resource = "LooseFootedSpritsail.rig.json";
        private static readonly Lazy<LooseFootedSpritsailLayout> layout =
            new Lazy<LooseFootedSpritsailLayout>(() =>
            {
                var definition = DefinitionReader.Read<LooseFootedSpritsailLayout>(
                    resource: Resource
                );
                definition.Validate();
                return definition;
            });
        internal static LooseFootedSpritsailLayout Shared => layout.Value;

        [DataMember(Name = "version", IsRequired = true)]
        internal int Version;

        [DataMember(Name = "hardware", IsRequired = true)]
        internal SpritsailHardware Hardware;

        // Both native jib controllers get their own rotating endpoint at the same clew.
        [DataMember(Name = "sheet", IsRequired = true)]
        internal HardwareDefinition Sheet;

        [DataMember(Name = "halyard", IsRequired = true)]
        internal RopeDefinition Halyard;

        internal bool UsesGuide => Halyard.Anchors.Length == 3;

        internal void Validate()
        {
            if (Version != 1)
                throw new InvalidDataException($"{Resource}: unsupported version {Version}.");
            // The cloth refresh writes local coordinates in these specific baked frames.
            CheckNode(
                key: "hardware.sheetAttachment",
                node: Hardware.SheetAttachment,
                parent: "ClothBone"
            );
            CheckNode(
                key: "hardware.reefAttachment",
                node: Hardware.ReefAttachment,
                parent: "Sprit"
            );
            CheckNode(key: "sheet", node: Sheet, parent: "SheetAttachment");
            if (string.IsNullOrWhiteSpace(Halyard.Name))
                throw new InvalidDataException($"{Resource}: missing halyard.name.");
            if (Halyard.Material != "Reef" && Halyard.Material != "Angle")
                throw new InvalidDataException(
                    $"{Resource}: invalid halyard.material '{Halyard.Material}'."
                );
            if (Halyard.Visibility != "ReefBound")
                throw new InvalidDataException(
                    $"{Resource}: invalid halyard.visibility '{Halyard.Visibility}'."
                );
            var anchors = Halyard.Anchors;
            if (
                anchors == null
                || (anchors.Length != 2 && anchors.Length != 3)
                || anchors[0] != "ReefController"
                || anchors[anchors.Length - 1] != "ReefAttachment"
                || (UsesGuide && anchors[1] != "MastGuide")
            )
                throw new InvalidDataException(
                    $"{Resource}: halyard.anchors must run from ReefController to ReefAttachment, optionally through MastGuide."
                );
        }

        private static void CheckNode(string key, HardwareDefinition node, string parent)
        {
            if (string.IsNullOrWhiteSpace(node.Name) || node.Parent != parent)
                throw new InvalidDataException(
                    $"{Resource}: {key} requires a name and parent '{parent}', got '{node.Name}' and '{node.Parent}'."
                );
        }
    }
}
