// Binds staysail geometry and controls to the fitted stay's endpoints and prerequisites.
using MoreSailwindSails.Boats.Rigging;
using MoreSailwindSails.Controls;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    // Save ownership stays on the fitted stay; the physical pivot is the fore mast.
    internal sealed class FishermansStaysailRigging : MonoBehaviour
    {
        internal InterMastStay Pair { get; private set; }
        private Sail sail;
        private GameObject controlsRoot;
        private Transform mastGuide,
            upperGuide;
        private Vector3 halyardLeadLocal;
        private bool bindingDirty;
        private bool controlsDirty;

        internal void Invalidate() => bindingDirty = controlsDirty = true;

        internal static FishermansStaysailRigging For(Sail sail)
        {
            var rig =
                sail.GetComponent<FishermansStaysailRigging>()
                ?? sail.gameObject.AddComponent<FishermansStaysailRigging>();
            rig.sail = sail;
            return rig;
        }

        internal bool Bind(Mast mast)
        {
            // A removal preview temporarily enables two mutually exclusive options.
            // Keep the current support until that order finishes, so the removal
            // guard cannot be evaded by silently rebinding to the preview option.
            if (
                Pair != null
                && Pair.Mount == mast
                && Pair.Active
                && (!bindingDirty || GameState.currentShipyard)
            )
                return true;
            if (!InterMastStay.TryResolve(mast, out var resolved))
                return false;
            bool changed =
                Pair == null
                || Pair.Mount != resolved.Mount
                || Pair.Fore != resolved.Fore
                || Pair.Aft != resolved.Aft;
            controlsDirty |= changed;
            Pair = resolved;
            // Put the lead on the forward face of the aft spar, one shaft radius
            // above the stay. Work in collider space to respect mast rake and scale.
            var spar = Pair.Aft.GetComponent<CapsuleCollider>();
            var frame = spar.transform;
            var axis =
                spar.direction == 0 ? Vector3.right
                : spar.direction == 1 ? Vector3.up
                : Vector3.forward;
            var boatUp = Pair.Boat.transform.up;
            if (Vector3.Dot(frame.TransformVector(axis), boatUp) < 0)
                axis = -axis;
            var anchor = frame.InverseTransformPoint(AftPoint);
            var center = spar.center + Vector3.Project(anchor - spar.center, axis);
            var towardFore = Vector3
                .ProjectOnPlane(frame.InverseTransformPoint(ForePoint) - center, axis)
                .normalized;
            var lead = center + (towardFore + axis) * spar.radius;
            var masthead = spar.center + axis * (0.5f * spar.height);
            halyardLeadLocal = frame.InverseTransformPoint(
                FishermansStaysailFrameGeometry.CapLeadAtMasthead(
                    lead: frame.TransformPoint(lead),
                    masthead: frame.TransformPoint(masthead),
                    mastAxis: frame.TransformVector(axis),
                    boatUp: boatUp
                )
            );
            bindingDirty = false;
            if (changed)
                Plugin.Log.LogInfo(
                    $"FishermansStaysail mast rig: boat={Pair.Boat.name}, fore={Pair.Fore.orderIndex}, aft={Pair.Aft.orderIndex}."
                );
            return true;
        }

        internal static string InstallError(Sail sail, Mast mast)
        {
            if (!InterMastStay.IsInterMastStay(mount: mast))
                return "(REQUIRES AN ACTIVE INTER-MAST STAY)";
            var rig = sail.GetComponent<FishermansStaysailRig>();
            if (!rig || !rig.RefreshFrame())
                return "(STAYSAIL RIG NOT READY)";
            var binding = For(sail);
            binding.ForeSailFrame(out var head, out var axis);
            var scale = sail.cloth.transform.parent.localScale;
            float width = -rig.Corners[0].z * scale.z;
            var bottom = binding.SupportBottom;
            float room = Vector3.Dot(head - bottom, axis);
            float span = Vector3
                .ProjectOnPlane(binding.AftPoint - binding.ForePoint, axis)
                .magnitude;
            return FishermansStaysailInstallationGeometry.FitError(
                width,
                -rig.Corners[2].x * scale.x,
                mast.mastHeight - sail.GetCurrentInstallHeight(),
                room,
                span
            );
        }

        internal Vector3 ForePoint => Pair.ForePoint;
        internal Vector3 AftPoint => Pair.AftPoint;
        internal Vector3 ForeAxis => MastAxis(Pair.Fore);

        private Vector3 MastAxis(Mast mast)
        {
            var c = mast.GetComponent<CapsuleCollider>();
            var axis = c.transform.TransformDirection(
                c.direction == 0 ? Vector3.right
                : c.direction == 1 ? Vector3.up
                : Vector3.forward
            );
            return Vector3.Dot(axis, Pair.Boat.transform.up) < 0 ? -axis : axis;
        }

        internal Vector3 SupportBottom => Pair.SupportBottom;

        internal float HeadSlope =>
            FishermansStaysailInstallationGeometry.HeadSlope(AftPoint - ForePoint, ForeAxis);

        internal void ForeSailFrame(out Vector3 point, out Vector3 axis)
        {
            axis = ForeAxis;
            point =
                ForePoint
                - axis
                    * (
                        FishermansStaysailInstallationGeometry.HeadClearance
                        + Pair.Mount.mastHeight
                        - sail.GetCurrentInstallHeight()
                    );
        }

        internal Vector3 AftReference => AftPoint;

        // Reefing follows the same straight mast axis across connected sections.
        internal Vector3 LuffPoint(Vector3 requested) =>
            FishermansStaysailFrameGeometry.ProjectOntoMast(
                point: requested,
                forePoint: ForePoint,
                axis: ForeAxis
            );

        internal void AttachControls()
        {
            var mast = sail.transform.parent ? sail.transform.parent.GetComponent<Mast>() : null;
            if (!Bind(mast))
                return;
            if (!controlsRoot)
            {
                controlsRoot = new GameObject("FishermansStaysail rope guides");
                controlsRoot.SetActive(false);
                controlsRoot.transform.SetParent(Pair.Boat.transform, false);
                mastGuide = new GameObject("FishermansStaysail halyard guide").transform;
                mastGuide.SetParent(controlsRoot.transform, false);
                upperGuide = new GameObject("FishermansStaysail upper halyard guide").transform;
                upperGuide.SetParent(controlsRoot.transform, false);
                controlsRoot.SetActive(true);
            }
            FittedStayControls.Attach(
                sail: sail,
                boat: Pair.Boat,
                mount: mast,
                fore: Pair.Fore,
                aft: Pair.Aft
            );
            controlsDirty = false;
            var connections = sail.GetComponent<SailConnections>();
            connections.colChecker.RegisterBoatWalkCol(mast.walkColMast);
            // Preserve native collision results, including limits restored from saves.
            sail.minAngle = connections.colChecker.colAngleMin;
            sail.maxAngle = connections.colChecker.colAngleMax;
        }

        internal void UpdateHalyard(Transform attachment)
        {
            if (!controlsRoot || controlsDirty)
                AttachControls();
            if (!controlsRoot || Pair == null || !Pair.Active)
                return;
            // These are sail-owned guides. Never hand the physical mast fitting
            // or a skin bone to RopeEffect, which rotates endpoints with LookAt.
            upperGuide.position = Pair.Aft.transform.TransformPoint(halyardLeadLocal);
            mastGuide.position = upperGuide.position - MastAxis(Pair.Aft) * 0.05f;
            var connections = sail.GetComponent<SailConnections>();
            var guide = connections.mastReefAttachment;
            var upper = connections.mastReefAttExtension;
            if (guide.parent != mastGuide)
                guide.SetParent(mastGuide, false);
            guide.localPosition = Vector3.zero;
            if (upper.parent != upperGuide)
                upper.SetParent(upperGuide, false);
            upper.localPosition = Vector3.zero;
            connections.reefController.GetComponent<RopeEffect>().attachment = guide;
            guide.GetComponent<RopeEffect>().attachment = upper;
            upper.GetComponent<RopeEffect>().attachment = attachment;
        }

        internal bool DependsOn(BoatPartOption option) =>
            Pair != null
            && Pair.Mount
            && transform.parent == Pair.Mount.transform
            && Pair.DependsOn(option);

        private void OnEnable() => Invalidate();

        private void OnDestroy()
        {
            if (controlsRoot)
                Object.Destroy(controlsRoot);
        }
    }
}
