// Registers the optional stay and control profiles together by native boat name.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Controls.Configuration.Boats;
using MoreSailwindSails.Stays.FishermansStay.Configuration.Boats;

namespace MoreSailwindSails.BoatConfiguration
{
    internal static class BoatCatalog
    {
        internal static readonly IReadOnlyList<BoatRegistration> All = Array.AsReadOnly(
            new[]
            {
                new BoatRegistration(
                    boatName: "BOAT medi medium (50)",
                    stays: BrigStays.Definition,
                    controls: BrigControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT junk medium (80)",
                    stays: JunkStays.Definition,
                    controls: JunkControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT junk large (70)",
                    stays: JongStays.Definition,
                    controls: JongControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT dhow medium (20)",
                    stays: SanbuqStays.Definition,
                    controls: SanbuqControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT medi small (40)",
                    stays: CogStays.Definition,
                    controls: CogControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT Shroud Large",
                    stays: ShroudStays.Definition,
                    controls: ShroudControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT dhow large (30)",
                    stays: LargeDhowStays.Definition,
                    controls: LargeDhowControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT GLORIANA (182)",
                    stays: GlorianaStays.Definition,
                    controls: GlorianaControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT CHRONIAN (187)",
                    stays: ChronianStays.Definition,
                    controls: ChronianControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT CAELANOR (192)",
                    stays: CaelanorStays.Definition,
                    controls: CaelanorControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT junk small singleroof(90)",
                    stays: KakamStays.Definition,
                    controls: KakamControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT dhow small (10)",
                    stays: DhowStays.Definition,
                    controls: DhowControls.Definition
                ),
                new BoatRegistration(
                    boatName: "BOAT Shroud Small (160)",
                    stays: ShBaStays.Definition,
                    controls: ShBaControls.Definition
                ),
            }
        );

        internal static BoatRegistration Find(string boatName)
        {
            boatName = NormalizeName(boatName: boatName);
            return All.FirstOrDefault(d => d.BoatName == boatName);
        }

        private static string NormalizeName(string boatName)
        {
            if (boatName == null)
                return null;
            while (boatName.EndsWith("(Clone)", StringComparison.Ordinal))
                boatName = boatName.Substring(0, boatName.Length - 7).TrimEnd();
            return boatName;
        }
    }
}
