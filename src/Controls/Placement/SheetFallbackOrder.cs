// Selects eligible authored pairs and orders new placements along the boat's aft (-Z) direction.
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Controls.Configuration;

namespace MoreSailwindSails.Controls.Placement
{
    internal static class SheetFallbackOrder
    {
        // Null means a recognized sail has not supplied a valid fitted span yet.
        internal static float Boundary(float mastZ, float? fittedSpan) =>
            fittedSpan.HasValue
            && !float.IsNaN(fittedSpan.Value)
            && !float.IsInfinity(fittedSpan.Value)
            && fittedSpan.Value >= 0f
                ? mastZ - fittedSpan.Value
                : float.NaN;

        internal static IEnumerable<SheetFallbackPair> FromBoundary(
            IEnumerable<SheetFallbackPair> fallbacks,
            float aftBoundaryZ
        ) =>
            fallbacks
                .Where(item => Eligible(item: item, aftBoundaryZ: aftBoundaryZ))
                .OrderByDescending(item =>
                    System.Math.Max(item.Port.Contact.z, item.Starboard.Contact.z)
                );

        private static bool Eligible(SheetFallbackPair item, float aftBoundaryZ) =>
            item != null
            && item.InvalidSide == null
            && item.Port.Contact.z <= aftBoundaryZ
            && item.Starboard.Contact.z <= aftBoundaryZ;
    }
}
