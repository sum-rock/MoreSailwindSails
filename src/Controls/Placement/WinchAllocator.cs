// Selects and reserves complete placements, preferring a still-eligible current assignment.
using System.Collections.Generic;
using System.Linq;

namespace MoreSailwindSails.Controls.Placement
{
    // Boat-owned allocation by seat identity and aliases, without geometric clearance.
    internal sealed class WinchAllocator
    {
        private sealed class Reservation
        {
            internal object Owner;
            internal WinchSeat Seat;
        }

        private readonly List<Reservation> entries = new List<Reservation>();
        internal int Count => entries.Count;
        internal long EntriesCreated { get; private set; }

        internal bool HoldsSeats(object owner, WinchSeat[] seats)
        {
            int count = 0;
            foreach (var entry in entries)
            {
                if (!ReferenceEquals(entry.Owner, owner))
                    continue;
                bool found = false;
                foreach (var seat in seats)
                    if (entry.Seat.SamePose(seat) && entry.Seat.Aliases.SequenceEqual(seat.Aliases))
                    {
                        found = true;
                        break;
                    }
                if (!found)
                    return false;
                count++;
            }
            return count == seats.Length;
        }

        // Check the whole transaction before touching the ledger. A failed
        // acquisition cannot leave half a pair or consume another owner's seat.
        internal bool TryAcquireSeats(object owner, WinchSeat[] seats)
        {
            if (
                owner == null
                || seats == null
                || seats.Length == 0
                || seats.Any(s => s == null || !s.Valid)
            )
                return false;
            for (int i = 0; i < seats.Length; i++)
            {
                for (int j = 0; j < i; j++)
                    if (seats[i].Conflicts(seats[j]))
                        return false;
                if (
                    entries.Any(e => !ReferenceEquals(e.Owner, owner) && seats[i].Conflicts(e.Seat))
                )
                    return false;
            }
            if (HoldsSeats(owner: owner, seats: seats))
                return true;
            Release(owner);
            foreach (var seat in seats)
            {
                entries.Add(new Reservation { Owner = owner, Seat = seat });
                EntriesCreated++;
            }
            return true;
        }

        internal void Release(object owner) =>
            entries.RemoveAll(e => ReferenceEquals(e.Owner, owner));

        internal WinchResolution Allocate(
            object owner,
            WinchCandidate current,
            IReadOnlyList<WinchCandidate> candidates
        )
        {
            var result = new WinchResolution();
            // Keep coincident donors distinct until selection. Their aliases still conflict.
            var stable = candidates.FirstOrDefault(c => c.SamePlacement(current));
            if (stable != null && stable.Supported && stable.Vacant)
            {
                if (TryAcquireSeats(owner: owner, seats: stable.Seats))
                {
                    result.Candidate = stable;
                    return result;
                }
            }
            Release(owner);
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
                    if (TryAcquireSeats(owner: owner, seats: candidate.Seats))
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
