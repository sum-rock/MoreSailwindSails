// Checks deployed luffs across physical mast sections and separate stay mounts.
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Sails.FishermansFlyingSail;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.LooseFootedSpritsail;
using MoreSailwindSails.Sails.Spencer;
using MoreSailwindSails.Sails.TopsailGaff;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal static class MastLuffCompatibility
    {
        internal static bool TryStaysailOverlap(Sail first, Sail second, out bool overlap)
        {
            overlap = false;
            if (!first || !second || first == second)
                return false;
            var staysail = first.GetComponent<FishermansStaysailRig>() ? first : second;
            var other = staysail == first ? second : first;
            if (
                !staysail.GetComponent<FishermansStaysailRig>()
                || other.category == SailCategory.square
            )
                return false;
            var binding = FishermansStaysailRigging.For(sail: staysail);
            if (!binding.Bind(mast: Mount(staysail)))
                return false;
            var otherMast = Mount(other);
            if (!otherMast)
                return false;
            var secondLuff = Resolve(sail: other, mast: otherMast, rise: TopsailRise(sail: other));
            if (!secondLuff.HasValue || !binding.Pair.SharesLuffMast(secondLuff.Value.Section))
                return false;
            var firstLuff = StaysailLuff(binding: binding, sail: staysail, axis: out var axis);
            overlap = firstLuff.Overlaps(other: secondLuff.Value, axis: axis);
            return true;
        }

        internal static bool SharesSquareMast(Sail first, Sail second)
        {
            if (!first || !second || first == second)
                return false;
            var square = first.category == SailCategory.square ? first : second;
            var other = square == first ? second : first;
            if (square.category != SailCategory.square)
                return false;
            var squareMast = Mount(sail: square);
            var otherMast = Mount(sail: other);
            if (!squareMast || !otherMast)
                return false;
            if (other.GetComponent<FishermansStaysailRig>())
                return InterMastStay.TryResolve(mount: otherMast, pair: out var pair)
                    && squareMast.GetComponentInParent<BoatRefs>() == pair.Boat
                    && pair.SharesLuffMast(squareMast);
            if (
                other.GetComponent<FishermansFlyingSailRig>()
                || other.GetComponent<TopsailGaffRig>()
                || other.GetComponent<SpencerRig>()
            )
            {
                if (squareMast == otherMast)
                    return true;
                var fitted = new FittedMasts(boat: squareMast.GetComponentInParent<BoatRefs>());
                return fitted.Hierarchy.AreConnected(first: squareMast, second: otherMast);
            }
            return squareMast == otherMast && other.GetComponent<LooseFootedSpritsailRig>();
        }

        internal static float TopsailRise(Sail sail)
        {
            var topsailGaff = sail.GetComponent<TopsailGaffRig>();
            if (topsailGaff)
                return topsailGaff.TopsailRise;
            var spencer = sail.GetComponent<SpencerRig>();
            if (spencer)
                return spencer.TopsailRise;
            var sprit = sail.GetComponent<LooseFootedSpritsailRig>();
            return sprit ? sprit.TopsailRise : 0;
        }

        private static MastLuff<Mast> StaysailLuff(
            FishermansStaysailRigging binding,
            Sail sail,
            out Vector3 axis
        )
        {
            binding.ForeSailFrame(out var head, out axis);
            return new MastLuff<Mast>(
                section: binding.Pair.Fore,
                head: head,
                foot: head - axis * sail.GetScaledHeight()
            );
        }

        private static MastLuff<Mast>? Resolve(Sail sail, Mast mast, float rise)
        {
            if (sail.GetComponent<FishermansStaysailRig>())
            {
                var binding = FishermansStaysailRigging.For(sail: sail);
                if (!binding.Bind(mast: mast))
                    return null;
                return StaysailLuff(binding: binding, sail: sail, axis: out _);
            }
            if (mast.onlyStaysails || sail.category == SailCategory.staysail)
                return null;
            if (sail.GetComponent<FishermansFlyingSailRig>())
            {
                var flying = FishermansFlyingSailRigging.For(sail: sail);
                if (!flying.Bind(mast: mast))
                    return null;
                flying.LuffSailFrame(out var head, out var axis);
                return new MastLuff<Mast>(
                    section: mast,
                    head: head,
                    foot: head - axis * sail.GetScaledHeight()
                );
            }
            return MastLuff<Mast>.FromMast(
                section: mast,
                mastFrame: mast.transform.localToWorldMatrix,
                throat: sail.GetCurrentInstallHeight() - mast.mastHeight,
                luff: sail.GetScaledHeight(),
                rise: rise
            );
        }

        internal static bool HasOverlap(Sail sail, Mast mast)
        {
            if (
                !sail
                || sail.category == SailCategory.square
                || (mast && mast.onlyStaysails && !sail.GetComponent<FishermansStaysailRig>())
            )
                return false;
            var boat = mast ? mast.GetComponentInParent<BoatRefs>() : null;
            if (!boat || boat.masts == null)
                return false;
            FittedMasts fitted = null;
            bool onStay = sail.GetComponent<FishermansStaysailRig>();
            float rise = TopsailRise(sail: sail);
            // Stay mounts and physical mast sections have separate native sail lists.
            // Include pending fittings as well as installed sails, in either order.
            foreach (var candidate in boat.masts)
            {
                if (
                    !candidate
                    || !candidate.gameObject.activeInHierarchy
                    || candidate.sails == null
                )
                    continue;
                foreach (var item in candidate.sails)
                {
                    if (!item || !item.activeInHierarchy)
                        continue;
                    var other = item.GetComponent<Sail>();
                    if (!other || other == sail || other.category == SailCategory.square)
                        continue;
                    if (onStay || other.GetComponent<FishermansStaysailRig>())
                    {
                        if (
                            TryStaysailOverlap(
                                first: sail,
                                second: other,
                                overlap: out bool overlap
                            ) && overlap
                        )
                            return true;
                        continue;
                    }

                    // Native overlap stops at the throat and only checks one mast's list.
                    if (
                        candidate.onlyStaysails
                        || other.category == SailCategory.staysail
                        || sail.category == SailCategory.staysail
                    )
                        continue;
                    float otherRise = TopsailRise(sail: other);
                    if (rise <= 0 && otherRise <= 0)
                        continue;
                    var firstLuff = Resolve(sail: sail, mast: mast, rise: rise);
                    var secondLuff = Resolve(sail: other, mast: candidate, rise: otherRise);
                    if (!firstLuff.HasValue || !secondLuff.HasValue)
                        continue;
                    var section = mast;
                    if (mast != candidate)
                    {
                        if (fitted == null)
                            fitted = new FittedMasts(boat: boat);
                        if (
                            !firstLuff.Value.SharesMast(
                                other: secondLuff.Value,
                                hierarchy: fitted.Hierarchy
                            )
                        )
                            continue;
                        section = fitted.Hierarchy.BaseOf(section: mast);
                    }
                    if (
                        firstLuff.Value.Overlaps(
                            other: secondLuff.Value,
                            axis: section.transform.forward
                        )
                    )
                        return true;
                }
            }
            return false;
        }

        private static Mast Mount(Sail sail) =>
            sail.transform.parent ? sail.transform.parent.GetComponent<Mast>() : null;
    }
}
