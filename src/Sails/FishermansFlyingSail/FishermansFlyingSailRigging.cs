using System;
using System.Linq;
using MoreSailwindSails.BoatConfiguration;
using MoreSailwindSails.Controls;
using MoreSailwindSails.Controls.Runtime;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    // Runtime support belongs to the sail; no synthetic Mast or shipyard part is created.
    internal sealed class FishermansFlyingSailRigging : MonoBehaviour, ISailControlRig
    {
        internal sealed class MountPair
        {
            internal BoatRefs Boat;
            internal Mast Fore,
                Aft;
            internal Mast ForeHead,
                AftHead;
            internal CapsuleCollider ForeCollider;

            internal bool Active =>
                Fore
                && ForeCollider
                && Aft
                && ForeHead
                && AftHead
                && Fore.gameObject.activeInHierarchy
                && Aft.gameObject.activeInHierarchy
                && ForeHead.gameObject.activeInHierarchy
                && AftHead.gameObject.activeInHierarchy;
        }

        internal MountPair Pair { get; private set; }
        private Sail sail;
        private SailConnections connections;
        private FishermansFlyingSailRig sailRig;
        private BoatRefs controlBoat;
        private readonly Mast[] controlSupports = new Mast[4];
        private OwnedWinch leftControl,
            rightControl,
            reefControl;

        public bool TryGetControlRequest(out SailControlRequest request)
        {
            request = default;
            if (
                !sail
                || !sail.gameObject.activeInHierarchy
                || Pair == null
                || !Pair.Active
                || sail.transform.parent != Pair.Fore.transform
                || !connections
            )
                return false;
            controlSupports[0] = Pair.Fore;
            controlSupports[1] = Pair.Aft;
            controlSupports[2] = Pair.ForeHead;
            controlSupports[3] = Pair.AftHead;
            request = new SailControlRequest
            {
                Owner = sail.gameObject,
                Boat = Pair.Boat,
                Forward = Pair.Fore,
                Halyard = Pair.Fore,
                Supports = controlSupports,
                SourcePolicy = NativeControlSourcePolicy.FittedMast,
                SourceMast = Pair.Fore,
                FittedSheetSpan = sailRig ? sailRig.FittedSheetSpan : null,
                Left = connections.angleControllerLeft,
                Right = connections.angleControllerRight,
                Reef = connections.reefController,
            };
            return true;
        }

        public void OnControlsChanged(SailControlSet controls)
        {
            // Controllers bind through the request. Physical mast arrays retain native controls.
        }

        private float controlRetryAfter;
        private bool controlWarning;

        private bool EnsureControls()
        {
            if (Time.unscaledTime < controlRetryAfter)
                return false;
            if (controlBoat && controlBoat != Pair.Boat)
                ReleaseControls();
            controlBoat = Pair.Boat;
            connections = connections ? connections : sail.GetComponent<SailConnections>();
            sailRig = sailRig ? sailRig : sail.GetComponent<FishermansFlyingSailRig>();
            try
            {
                EnsureControl(control: ref leftControl, role: WinchRole.Left);
                EnsureControl(control: ref rightControl, role: WinchRole.Right);
                EnsureControl(control: ref reefControl, role: WinchRole.Reef);
                WinchControls.Register(boat: controlBoat, owner: sail.gameObject, consumer: this);
                controlWarning = false;
                return true;
            }
            catch (Exception exception)
            {
                ReleaseControls();
                controlRetryAfter = Time.unscaledTime + 1f;
                if (!controlWarning)
                    Plugin.Log.LogWarning($"Flying Sail controls unavailable: {exception}");
                controlWarning = true;
                return false;
            }
        }

        private void EnsureControl(ref OwnedWinch control, WinchRole role)
        {
            if (control != null && control.Winch)
                return;
            control?.Retire();
            control = CreateControl(role: role);
        }

        private OwnedWinch CreateControl(WinchRole role) =>
            WinchControls.Create(
                boat: controlBoat,
                owner: sail.gameObject,
                parent: controlBoat.transform,
                donorMast: Pair.Fore,
                role: role,
                label: "FishermansFlyingSail " + role
            );

        private void ReleaseControls()
        {
            if (controlBoat)
                WinchControls.Unregister(boat: controlBoat, owner: gameObject, consumer: this);
            leftControl?.Retire();
            rightControl?.Retire();
            reefControl?.Retire();
            leftControl = rightControl = reefControl = null;
            controlBoat = null;
        }

        private void OnEnable() => Invalidate();

        private void OnDisable() => ReleaseControls();

        private Mast lastResolvedMount;
        private float retryMountAfter;
        private bool bindingDirty;
        private bool controlsDirty;

        internal void Invalidate() => bindingDirty = controlsDirty = true;

        internal static FishermansFlyingSailRigging For(Sail sail)
        {
            var rig =
                sail.GetComponent<FishermansFlyingSailRigging>()
                ?? sail.gameObject.AddComponent<FishermansFlyingSailRigging>();
            rig.sail = sail;
            return rig;
        }

        internal static bool TryResolve(Mast fore, out MountPair pair)
        {
            pair = null;
            if (
                !fore
                || fore.onlyStaysails
                || fore.onlySquareSails
                || !fore.gameObject.activeInHierarchy
            )
                return false;
            var boat = fore.GetComponentInParent<BoatRefs>();
            var collider = fore.GetComponent<CapsuleCollider>();
            if (!boat || !collider || boat.masts == null)
                return false;
            var definition = BoatCatalog.Find(boatName: boat.name);
            var masts = boat.masts;
            var roots = new Mast[masts.Length];
            var stations = new Vector3[masts.Length];
            int mounted = -1;
            for (int i = 0; i < masts.Length; i++)
            {
                var section = masts[i];
                if (!section || section.onlyStaysails || !section.gameObject.activeInHierarchy)
                {
                    stations[i].y = float.NaN;
                    continue;
                }
                var root = PhysicalMast(section, definition, masts);
                roots[i] = root;
                var head = boat.transform.InverseTransformPoint(root.transform.position);
                var axis = boat.transform.InverseTransformDirection(root.transform.forward);
                stations[i] = FishermansFlyingSailMastInstallationGeometry.Station(
                    head,
                    axis,
                    boat.transform.InverseTransformPoint(section.transform.position).y
                );
                if (section == fore)
                    mounted = i;
            }
            if (
                !FishermansFlyingSailMastInstallationGeometry.SelectMastheads(
                    stations,
                    mounted,
                    out int foreHead,
                    out int aftHead
                )
            )
                return false;
            pair = new MountPair
            {
                Boat = boat,
                Fore = fore,
                Aft = roots[aftHead],
                ForeHead = masts[foreHead],
                AftHead = masts[aftHead],
                ForeCollider = collider,
            };
            return true;
        }

        private static Mast PhysicalMast(Mast section, BoatDefinition definition, Mast[] masts)
        {
            // Some native upper sections are siblings of their lower mast.
            if (definition != null && definition.MastParents.ContainsKey(section.orderIndex))
            {
                int index = definition.Base(section.orderIndex);
                if (
                    index < masts.Length
                    && masts[index]
                    && masts[index].gameObject.activeInHierarchy
                )
                    return masts[index];
            }
            var root = section;
            for (var parent = section.transform.parent; parent; parent = parent.parent)
            {
                var mast = parent.GetComponent<Mast>();
                if (mast)
                    root = mast;
                if (parent.GetComponent<BoatRefs>())
                    break;
            }
            return root;
        }

        private static GPButtonRopeWinch FirstControl(GPButtonRopeWinch[] winches) =>
            winches?.FirstOrDefault(w =>
                w && w.GetComponent<Renderer>() && w.GetComponent<Collider>()
            );

        internal bool Bind(Mast mast)
        {
            if (!bindingDirty && lastResolvedMount == mast)
            {
                if (Pair != null && Pair.Active)
                    return true;
                if (Pair == null && Time.unscaledTime < retryMountAfter)
                    return false;
            }
            // A pending removal can temporarily activate mutually exclusive mast options.
            if (GameState.shipyardUpdatingOrder && Pair != null && Pair.Fore == mast && Pair.Active)
                return true;
            lastResolvedMount = mast;
            bindingDirty = false;
            if (!TryResolve(mast, out var resolved))
            {
                if (Pair != null)
                    ReleaseControls();
                Pair = null;
                controlsDirty = true;
                retryMountAfter = Time.unscaledTime + 1f;
                return false;
            }
            controlsDirty |=
                Pair == null
                || Pair.Fore != mast
                || Pair.Aft != resolved.Aft
                || Pair.ForeHead != resolved.ForeHead
                || Pair.AftHead != resolved.AftHead;
            Pair = resolved;
            return true;
        }

        internal static string InstallError(Sail sail, Mast mast)
        {
            var rig = sail.GetComponent<FishermansFlyingSailRigging>();
            if (
                rig && mast && sail.transform.parent == mast.transform
                    ? rig.Bind(mast)
                    : TryResolve(mast, out _)
            )
                return null;
            return "(REQUIRES A SUPPORTED MAST WITH A SECOND MAST AFT)";
        }

        private static float MastRadius(CapsuleCollider collider)
        {
            var scale = collider.transform.lossyScale;
            return collider.radius
                * Mathf.Max(
                    Mathf.Abs(collider.direction == 0 ? scale.y : scale.x),
                    Mathf.Abs(collider.direction == 2 ? scale.y : scale.z)
                );
        }

        internal void LuffSailFrame(out Vector3 point, out Vector3 axis)
        {
            var mast = Pair.Fore;
            var heightPoint = mast.transform.TransformPoint(
                new Vector3(0, 0, sail.GetCurrentInstallHeight() - mast.mastHeight)
            );
            MastFrame(Pair, heightPoint, out point, out axis);
            point = FishermansFlyingSailFrameGeometry.LuffPivot(
                point,
                axis,
                AftReference,
                MastRadius(Pair.ForeCollider)
            );
        }

        private static void MastFrame(
            MountPair pair,
            Vector3 heightPoint,
            out Vector3 point,
            out Vector3 axis
        )
        {
            var collider = pair.ForeCollider;
            var localAxis =
                collider.direction == 0 ? Vector3.right
                : collider.direction == 1 ? Vector3.up
                : Vector3.forward;
            var bottom = pair.Boat.transform.InverseTransformPoint(
                collider.transform.TransformPoint(
                    collider.center - localAxis * collider.height * 0.5f
                )
            );
            var top = pair.Boat.transform.InverseTransformPoint(
                collider.transform.TransformPoint(
                    collider.center + localAxis * collider.height * 0.5f
                )
            );
            if (bottom.y > top.y)
            {
                var swap = bottom;
                bottom = top;
                top = swap;
            }
            point = pair.Boat.transform.TransformPoint(
                FishermansFlyingSailMastInstallationGeometry.AtHeight(
                    bottom,
                    top,
                    pair.Boat.transform.InverseTransformPoint(heightPoint).y
                )
            );
            axis = pair.Boat.transform.TransformDirection((top - bottom).normalized);
        }

        internal Vector3 AftReference => Pair.AftHead.transform.position;

        internal Vector3 DeckPoint
        {
            get
            {
                LuffSailFrame(out var top, out var axis);
                // Native mastHeight ends at the usable mast base. The hoist winch
                // supplies the deck datum even when fitting to a topmast section.
                float y =
                    Pair.Boat.transform.InverseTransformPoint(
                        FirstControl(Pair.Fore.reefWinch).transform.position
                    ).y - 0.5f;
                var localTop = Pair.Boat.transform.InverseTransformPoint(top);
                var localAxis = Pair.Boat.transform.InverseTransformDirection(axis);
                return Pair.Boat.transform.TransformPoint(
                    FishermansFlyingSailMastInstallationGeometry.AtHeight(
                        localTop,
                        localTop + localAxis,
                        y
                    )
                );
            }
        }

        internal void AttachControls()
        {
            var mast = sail.transform.parent ? sail.transform.parent.GetComponent<Mast>() : null;
            if (!Bind(mast))
                return;
            if (!EnsureControls())
                return;
            controlsDirty = false;
            var connections = sail.GetComponent<SailConnections>();
            connections.colChecker.RegisterBoatWalkCol(mast.walkColMast);
            // Old saves can restore the wider donor range; keep the checker,
            // shipyard description and native sail limits in agreement.
            connections.colChecker.colAngleMin = FishermansFlyingSailTravel.Clamp(
                connections.colChecker.colAngleMin
            );
            connections.colChecker.colAngleMax = FishermansFlyingSailTravel.Clamp(
                connections.colChecker.colAngleMax
            );
            sail.minAngle = connections.colChecker.colAngleMin;
            sail.maxAngle = connections.colChecker.colAngleMax;
        }

        internal void UpdateHalyard(Transform[] attachments, bool struck)
        {
            if (
                controlsDirty
                || leftControl == null
                || !leftControl.Winch
                || rightControl == null
                || !rightControl.Winch
                || reefControl == null
                || !reefControl.Winch
            )
                AttachControls();
            if (!sailRig || Pair == null)
                return;
            var guide = sailRig.HalyardGuide;
            var upper = sailRig.UpperHalyardGuide;
            guide.position = Pair.ForeHead.transform.position;
            upper.position = guide.position + Pair.Boat.transform.up * 0.05f;
            connections.reefController.GetComponent<RopeEffect>().attachment = guide;
            guide.GetComponent<RopeEffect>().attachment = upper;
            upper.GetComponent<RopeEffect>().attachment = attachments[0];
            if (struck)
                attachments[0].position = Pair.ForeHead.transform.position;
        }

        internal bool DependsOn(BoatPartOption option)
        {
            if (Pair == null)
                return false;
            return new[] { Pair.Fore, Pair.Aft, Pair.ForeHead, Pair.AftHead }.Any(m =>
                m && (m.GetComponent<BoatPartOption>() == option || option.childMast == m)
            );
        }

        private void OnDestroy() => ReleaseControls();
    }
}
