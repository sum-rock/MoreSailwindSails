// Selects supported placements while preserving valid claims and atomic sheet pairs.
using System.Linq;

namespace MoreSailwindSails.Controls.Placement
{
    internal static class WinchPlacementPolicy
    {
        internal static WinchResolution Resolve(
            WinchReservations ledger,
            object owner,
            WinchCandidate current,
            WinchCandidate[] native,
            WinchCandidate fallback = null
        )
        {
            var result = new WinchResolution();
            var candidates =
                fallback == null ? native : native.Concat(new[] { fallback }).ToArray();
            // Keep coincident donors distinct until selection. Their aliases still conflict.
            var stable = candidates.FirstOrDefault(c => c.SamePlacement(current));
            if (stable != null && stable.Supported && stable.Vacant)
            {
                if (ledger.TryAcquireSeats(owner: owner, seats: stable.Seats))
                {
                    result.Candidate = stable;
                    return result;
                }
            }
            ledger.Release(owner);
            foreach (var candidate in candidates)
            {
                if (!candidate.Supported)
                    result.MissingSupports++;
                else if (!candidate.Vacant)
                {
                    if (candidate.Fallback)
                        result.FallbackBlocked++;
                    else
                        result.NativeUnavailable++;
                }
                else
                {
                    if (ledger.TryAcquireSeats(owner: owner, seats: candidate.Seats))
                    {
                        result.Candidate = candidate;
                        return result;
                    }
                    if (candidate.Fallback)
                        result.FallbackBlocked++;
                    else
                        result.Reserved++;
                }
            }
            return result;
        }
    }

    // Reports a selected placement and the reasons other candidates were unavailable.
    internal sealed class WinchResolution
    {
        internal WinchCandidate Candidate;
        internal int NativeUnavailable,
            Reserved,
            MissingSupports,
            FallbackBlocked;
    }
}
