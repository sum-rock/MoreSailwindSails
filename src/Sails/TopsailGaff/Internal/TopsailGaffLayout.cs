// Checks the shared control layout before constructing any gaff hardware.
using System;
using System.IO;
using System.Runtime.Serialization;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Ropes;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    [DataContract]
    internal struct GaffHardware
    {
        [DataMember(Name = "sheetBlock", IsRequired = true)]
        public HardwareDefinition SheetBlock;

        [DataMember(Name = "sheetAttachment", IsRequired = true)]
        public HardwareDefinition SheetAttachment;

        [DataMember(Name = "halyardRoute", IsRequired = true)]
        public HardwareDefinition HalyardRoute;

        [DataMember(Name = "halyardTie", IsRequired = true)]
        public HardwareDefinition HalyardTie;
    }

    [DataContract]
    internal sealed class TopsailGaffLayout
    {
        internal const string Resource = "TopsailGaff.family.json";
        private static readonly Lazy<TopsailGaffLayout> layout = new Lazy<TopsailGaffLayout>(() =>
            DefinitionReader.ReadRig<TopsailGaffLayout>(resource: Resource)
        );
        internal static TopsailGaffLayout Shared => layout.Value;

        [DataMember(Name = "hardware", IsRequired = true)]
        internal GaffHardware Hardware;

        [DataMember(Name = "sheet", IsRequired = true)]
        internal RopeDefinition Sheet;

        [DataMember(Name = "halyard", IsRequired = true)]
        internal RopeDefinition Halyard;

        internal void Validate(int sheetPoints)
        {
            CheckNode("sheetBlock", Hardware.SheetBlock);
            CheckNode("sheetAttachment", Hardware.SheetAttachment);
            CheckNode("halyardRoute", Hardware.HalyardRoute);
            CheckNode("halyardTie", Hardware.HalyardTie);
            CheckLine("sheet", Sheet);
            CheckLine("halyard", Halyard);
            if (
                Sheet.Anchors.Length != sheetPoints + 1
                || Sheet.Anchors[sheetPoints] != "AngleController"
            )
                throw new InvalidDataException(
                    $"{Resource}: rig.sheet.anchors requires {sheetPoints} baked points followed by AngleController."
                );
            for (int i = 0; i < sheetPoints; i++)
                if (Sheet.Anchors[i] != "SheetBlock" && Sheet.Anchors[i] != "Boom")
                    throw new InvalidDataException(
                        $"{Resource}: invalid rig.sheet.anchors[{i}] '{Sheet.Anchors[i]}'."
                    );
            foreach (var anchor in Halyard.Anchors)
                if (
                    anchor != "ReefController"
                    && anchor != "MastGuide"
                    && anchor != "HalyardRoute"
                    && anchor != "HalyardTie"
                )
                    throw new InvalidDataException(
                        $"{Resource}: invalid rig.halyard.anchors entry '{anchor}'."
                    );
        }

        private static void CheckNode(string key, HardwareDefinition node)
        {
            if (
                string.IsNullOrWhiteSpace(node.Name)
                || (node.Parent != "Boom" && node.Parent != "Frame")
            )
                throw new InvalidDataException(
                    $"{Resource}: invalid rig.hardware.{key} name '{node.Name}' or parent '{node.Parent}'."
                );
        }

        private static void CheckLine(string key, RopeDefinition line)
        {
            if (
                string.IsNullOrWhiteSpace(line.Name)
                || line.Anchors == null
                || line.Anchors.Length < 2
            )
                throw new InvalidDataException(
                    $"{Resource}: rig.{key} requires a name and at least two anchors."
                );
            if (line.Material != "Angle" && line.Material != "Reef")
                throw new InvalidDataException(
                    $"{Resource}: invalid rig.{key}.material '{line.Material}'."
                );
            if (line.Visibility != "AngleBound" && line.Visibility != "ReefBound")
                throw new InvalidDataException(
                    $"{Resource}: invalid rig.{key}.visibility '{line.Visibility}'."
                );
        }
    }
}
