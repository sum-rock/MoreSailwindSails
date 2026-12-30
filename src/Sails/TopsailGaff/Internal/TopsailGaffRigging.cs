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
    internal sealed class TopsailGaffRigging
    {
        internal const string Resource = "TopsailGaff.rig.json";
        private static readonly Lazy<TopsailGaffRigging> layout = new Lazy<TopsailGaffRigging>(() =>
            DefinitionReader.Read<TopsailGaffRigging>(resource: Resource)
        );
        internal static TopsailGaffRigging Layout => layout.Value;

        [DataMember(Name = "version", IsRequired = true)]
        internal int Version;

        [DataMember(Name = "hardware", IsRequired = true)]
        internal GaffHardware Hardware;

        [DataMember(Name = "sheet", IsRequired = true)]
        internal RopeDefinition Sheet;

        [DataMember(Name = "halyard", IsRequired = true)]
        internal RopeDefinition Halyard;

        internal void Validate(int sheetPoints)
        {
            if (Version != 1)
                throw new InvalidDataException($"{Resource}: unsupported version {Version}.");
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
                    $"{Resource}: sheet.anchors requires {sheetPoints} baked points followed by AngleController."
                );
            for (int i = 0; i < sheetPoints; i++)
                if (Sheet.Anchors[i] != "SheetBlock" && Sheet.Anchors[i] != "Boom")
                    throw new InvalidDataException(
                        $"{Resource}: invalid sheet.anchors[{i}] '{Sheet.Anchors[i]}'."
                    );
            foreach (var anchor in Halyard.Anchors)
                if (
                    anchor != "ReefController"
                    && anchor != "MastGuide"
                    && anchor != "HalyardRoute"
                    && anchor != "HalyardTie"
                )
                    throw new InvalidDataException(
                        $"{Resource}: invalid halyard.anchors entry '{anchor}'."
                    );
        }

        private static void CheckNode(string key, HardwareDefinition node)
        {
            if (
                string.IsNullOrWhiteSpace(node.Name)
                || (node.Parent != "Boom" && node.Parent != "Frame")
            )
                throw new InvalidDataException(
                    $"{Resource}: invalid hardware.{key} name '{node.Name}' or parent '{node.Parent}'."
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
                    $"{Resource}: {key} requires a name and at least two anchors."
                );
            if (line.Material != "Angle" && line.Material != "Reef")
                throw new InvalidDataException(
                    $"{Resource}: invalid {key}.material '{line.Material}'."
                );
            if (line.Visibility != "AngleBound" && line.Visibility != "ReefBound")
                throw new InvalidDataException(
                    $"{Resource}: invalid {key}.visibility '{line.Visibility}'."
                );
        }
    }
}
