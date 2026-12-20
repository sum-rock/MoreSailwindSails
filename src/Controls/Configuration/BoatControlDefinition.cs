// Owns one boat's physical mast ancestry and fallback winch placements.
using System;
using System.Collections.Generic;
using System.Linq;

namespace MoreSailwindSails.Controls.Configuration
{
    internal sealed class BoatControlDefinition
    {
        internal readonly MastAncestry Ancestry;
        internal readonly IReadOnlyList<SheetFallbackPair> SheetFallbacks;
        internal readonly IReadOnlyList<HalyardFallbackSeat> HalyardFallbacks;

        internal BoatControlDefinition(
            MastAncestry ancestry,
            IEnumerable<SheetFallbackPair> sheetFallbacks = null,
            IEnumerable<HalyardFallbackSeat> halyardFallbacks = null
        )
        {
            Ancestry = ancestry;
            var sheetFallbacksCopy = (sheetFallbacks ?? Array.Empty<SheetFallbackPair>()).ToArray();
            var halyardFallbacksCopy = (
                halyardFallbacks ?? Array.Empty<HalyardFallbackSeat>()
            ).ToArray();
            SheetFallbacks = Array.AsReadOnly(sheetFallbacksCopy);
            HalyardFallbacks = Array.AsReadOnly(halyardFallbacksCopy);
            if (
                HalyardFallbacks.Any(g =>
                    g == null || !g.Valid || !Ancestry.MastParents.ContainsKey(g.Mast)
                )
                || HalyardFallbacks.Select(g => g.Mast).Distinct().Count() != HalyardFallbacks.Count
            )
                throw new ArgumentException("Unknown or duplicate halyard fallback mast.");
            if (SheetFallbacks.GroupBy(c => c?.Name).Any(g => g.Count() != 1))
                throw new ArgumentException("Duplicate sheet fallback name.");
            if (
                SheetFallbacks.Any(g =>
                    g == null || !Ancestry.MastParents.ContainsKey(g.TemplateMast)
                )
            )
                throw new ArgumentException("Unknown sheet fallback donor mast.");
        }
    }
}
