// Resolves the shared struck assembly and accounts for Sailwind's category factors.
using System.IO;
using System.Runtime.Serialization;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    [DataContract]
    internal struct SailBalance
    {
        [DataMember(Name = "priceMultiplier", IsRequired = true)]
        internal float PriceMultiplier;

        [DataMember(Name = "powerMultiplier", IsRequired = true)]
        internal float PowerMultiplier;

        [DataMember(Name = "upwindEfficiencyMultiplier", IsRequired = true)]
        internal float UpwindEfficiencyMultiplier;

        [DataMember(Name = "massPerSquareMeter", IsRequired = true)]
        internal float MassPerSquareMeter;

        [DataMember(Name = "badTackMultiplier")]
        internal float? BadTackMultiplier;
    }

    [DataContract]
    internal struct FamilyFitting
    {
        [DataMember(Name = "baseHeightMultiplier", IsRequired = true)]
        internal float BaseHeightMultiplier;

        [DataMember(Name = "maximumSheetAngle", IsRequired = true)]
        internal int MaximumSheetAngle;
    }

    [DataContract]
    internal struct FamilyControls
    {
        [DataMember(Name = "initialSheetTrim", IsRequired = true)]
        internal float InitialSheetTrim;
    }

    [DataContract]
    internal sealed class FamilyDefinition
    {
        [DataMember(Name = "version", IsRequired = true)]
        internal int Version;

        [DataMember(Name = "family", IsRequired = true)]
        internal string Family;

        [DataMember(Name = "category", IsRequired = true)]
        internal string Category;

        [DataMember(Name = "struckAsset", IsRequired = true)]
        internal string StruckAsset;

        [DataMember(Name = "struckTexture", IsRequired = true)]
        internal string StruckTexture;

        internal BakedMeshResource StruckResource { get; private set; }

        [DataMember(Name = "balance", IsRequired = true)]
        internal SailBalance Balance;

        [DataMember(Name = "fitting", IsRequired = true)]
        internal FamilyFitting Fitting;

        [DataMember(Name = "controls")]
        internal FamilyControls? Controls;

        internal float PriceFactor { get; private set; }
        internal float PowerFactor { get; private set; }
        internal float BadTackMultiplier => Balance.BadTackMultiplier ?? 1f;
        private SailCategory category;

        internal static FamilyDefinition Load(string family)
        {
            var definition = DefinitionReader.Read<FamilyDefinition>(
                resource: family + ".family.json"
            );
            definition.Validate(family: family);
            return definition;
        }

        internal void Validate(string family)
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
                || typeof(FamilyDefinition).Assembly.GetManifestResourceInfo(StruckTexture) == null
            )
                throw new InvalidDataException(
                    $"{resource}: missing struckTexture '{StruckTexture}'."
                );
            try
            {
                StruckResource = BakedMeshResource.Load(
                    asset: StruckAsset,
                    expected: family == "TopsailGaff" ? BakeKind.GaffStruck
                        : family == "Spencer" ? BakeKind.SpencerStruck
                        : BakeKind.SpritsailStruck
                );
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException(
                    $"{resource}: invalid struckAsset. {error.Message}",
                    error
                );
            }
            if (Category != "gaff" && Category != "other")
                throw new InvalidDataException(
                    $"{resource}: unsupported mast sail category '{Category}'."
                );
            if (
                !Positive(Balance.PriceMultiplier)
                || !Positive(Balance.PowerMultiplier)
                || !Positive(Balance.UpwindEfficiencyMultiplier)
                || !Positive(Balance.MassPerSquareMeter)
            )
                throw new InvalidDataException(
                    $"{resource}: price, power, upwind efficiency and mass settings must be positive and finite."
                );
            if (
                Balance.BadTackMultiplier.HasValue
                && (
                    family != "LooseFootedSpritsail"
                    || !(BadTackMultiplier >= 0 && BadTackMultiplier <= 1)
                )
            )
                throw new InvalidDataException(
                    $"{resource}: badTackMultiplier is a spritsail penalty between 0 and 1."
                );

            if (
                !Positive(Fitting.BaseHeightMultiplier)
                || Fitting.MaximumSheetAngle <= 0
                || Fitting.MaximumSheetAngle > 90
            )
                throw new InvalidDataException(
                    $"{resource}: expected positive base height and a sheet angle from 1 to 90 degrees."
                );
            if (
                Controls.HasValue
                && (
                    family == "TopsailGaff"
                    || !(
                        Controls.Value.InitialSheetTrim >= 0 && Controls.Value.InitialSheetTrim <= 1
                    )
                )
            )
                throw new InvalidDataException(
                    $"{resource}: initialSheetTrim requires paired sheets and a fraction from 0 to 1."
                );

            category = Category == "gaff" ? SailCategory.gaff : SailCategory.other;
            // GetSailPrice has already applied its category factor. ApplyForce applies
            // its own after GetRealSailPower. JSON expresses the desired totals.
            PriceFactor = Balance.PriceMultiplier / (category == SailCategory.gaff ? 1.25f : 1f);
            PowerFactor = Balance.PowerMultiplier / (category == SailCategory.gaff ? .85f : 1f);
        }

        private static bool Positive(float value) => value > 0 && !float.IsInfinity(value);

        internal float InstalledMass(float fittedArea) => fittedArea * Balance.MassPerSquareMeter;

        internal float BaseHeight(float donorHeight) => donorHeight * Fitting.BaseHeightMultiplier;

        internal float InitialSheetLength(float donorLength) =>
            Controls.HasValue ? 1f - Controls.Value.InitialSheetTrim : donorLength;

        internal void ConfigureTravel(ShipyardSailColChecker checker)
        {
            checker.startMinAngle = -Fitting.MaximumSheetAngle;
            checker.startMaxAngle = Fitting.MaximumSheetAngle;
        }

        internal void Apply(Sail sail, Sail donor)
        {
            sail.category = category;
            sail.installHeight = BaseHeight(donorHeight: donor.installHeight);
            sail.upwindEfficiency = donor.upwindEfficiency * Balance.UpwindEfficiencyMultiplier;
        }
    }
}
