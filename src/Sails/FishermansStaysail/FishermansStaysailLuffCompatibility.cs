// Checks the fitted edges of sails sharing a fisherman’s staysail luff mast.
using MoreSailwindSails.Sails.FishermansFlyingSail;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailLuffCompatibility
    {
        internal static bool TryOverlap(Sail first, Sail second, out bool overlap)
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
            Vector3 otherHead,
                otherFoot;
            if (other.GetComponent<FishermansStaysailRig>())
            {
                var otherBinding = FishermansStaysailRigging.For(sail: other);
                if (
                    !otherBinding.Bind(mast: otherMast)
                    || !binding.Pair.SharesLuffMast(otherBinding.Pair.Fore)
                )
                    return false;
                otherBinding.ForeSailFrame(out otherHead, out var otherAxis);
                otherFoot = otherHead - otherAxis * other.GetScaledHeight();
            }
            else
            {
                // An ordinary jib's parent is a stay mount rather than a luff section.
                if (!binding.Pair.SharesLuffMast(otherMast))
                    return false;
                if (other.GetComponent<FishermansFlyingSailRig>())
                {
                    var flying = FishermansFlyingSailRigging.For(sail: other);
                    if (!flying.Bind(mast: otherMast))
                        return false;
                    flying.LuffSailFrame(out otherHead, out var otherAxis);
                    otherFoot = otherHead - otherAxis * other.GetScaledHeight();
                }
                else
                {
                    float top = other.GetCurrentInstallHeight() - otherMast.mastHeight;
                    otherHead = otherMast.transform.TransformPoint(Vector3.forward * top);
                    otherFoot = otherMast.transform.TransformPoint(
                        Vector3.forward * (top - other.GetScaledHeight())
                    );
                }
            }
            binding.ForeSailFrame(out var head, out var axis);
            overlap = FishermansStaysailInstallationGeometry.LuffsOverlap(
                firstHead: head,
                firstFoot: head - axis * staysail.GetScaledHeight(),
                secondHead: otherHead,
                secondFoot: otherFoot,
                axis: axis
            );
            return true;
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
                    if (
                        item
                        && item.activeInHierarchy
                        && TryOverlap(
                            first: sail,
                            second: item.GetComponent<Sail>(),
                            overlap: out bool overlap
                        )
                        && overlap
                    )
                        return true;
            }
            return false;
        }

        private static Mast Mount(Sail sail) =>
            sail.transform.parent ? sail.transform.parent.GetComponent<Mast>() : null;
    }
}
