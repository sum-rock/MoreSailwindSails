// Resolves the shared struck assembly and accounts for Sailwind's category factors.
using System.IO;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal struct SailBalance
    {
        public required float PriceMultiplier;
        public required float PowerMultiplier;
        public required float UpwindEfficiencyMultiplier;
        public required float MassPerSquareMeter;
        public float? BadTackMultiplier;
    }

    internal struct FamilyFitting
    {
        public required float BaseHeightMultiplier;
        public required int MaximumSheetAngle;
    }

    internal struct FamilyControls
    {
        public required float InitialSheetTrim;
    }

    // Read the shared settings without choosing a rig type until the layout is requested.
    internal sealed class FamilyRig<T> : FamilyDefinition
    {
        public required T Rig;
    }

    internal class FamilyDefinition : StruckDefinition
    {
        public required string Category;
        public required SailBalance Balance;
        public required FamilyFitting Fitting;
        public FamilyControls? Controls;

        internal float PriceFactor { get; private set; }
        internal float PowerFactor { get; private set; }
        internal float BadTackMultiplier => Balance.BadTackMultiplier ?? 1f;
        private SailCategory category;

        internal static FamilyDefinition Load(string family)
        {
            var definition = DefinitionReader.Read<FamilyRig<object>>(
                resource: family + ".family.yaml"
            );
            definition.Validate(family: family);
            return definition;
        }

        internal void Validate(string family)
        {
            string resource = family + ".family.yaml";
            ValidateStruck(
                family: family,
                kind: family == "TopsailGaff" ? BakeKind.GaffStruck
                    : family == "Spencer" ? BakeKind.SpencerStruck
                    : BakeKind.SpritsailStruck
            );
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
            // its own after GetRealSailPower. YAML expresses the desired totals.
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
