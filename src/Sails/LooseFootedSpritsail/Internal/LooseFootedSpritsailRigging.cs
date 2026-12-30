// Adapts native sail connections to shared winch placement, and routes the visual halyard independently.
using HarmonyLib;
using MoreSailwindSails.Controls;
using MoreSailwindSails.Controls.Runtime;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailRigging : MonoBehaviour, ISailControlRig
    {
        private static readonly AccessTools.FieldRef<RopeEffect, ClothRope> clothRope =
            AccessTools.FieldRefAccess<RopeEffect, ClothRope>(fieldName: "clothRope");

        [SerializeField]
        internal LooseFootedSpritsailRig Rig;

        [SerializeField]
        internal SailConnections Connections;

        internal RopeControllerSailAngleJib Left =>
            Connections?.angleControllerLeft as RopeControllerSailAngleJib;
        internal RopeControllerSailAngleJib Right =>
            Connections?.angleControllerRight as RopeControllerSailAngleJib;
        internal RopeControllerSailReef Reef =>
            Connections?.reefController as RopeControllerSailReef;

        [SerializeField]
        internal JibAngleMaster AngleMaster;

        private WinchGroup group;
        private SailControlSet winches;
        private Transform reefGuide;
        private bool guideDirty = true;
        private bool guideWarned;
        private LooseFootedSpritsailRopes ropes;
        private readonly Mast[] supports = new Mast[1];
        private BoatRefs boat;
        private Mast mast;
        private RopeEffect leftRope,
            rightRope;
        private int sheetsEnabledFrame;
        private bool sheetsActive;

        internal bool SheetsReady => sheetsActive && Time.frameCount > sheetsEnabledFrame;

        private void Awake()
        {
            leftRope = Left.GetComponent<RopeEffect>();
            rightRope = Right.GetComponent<RopeEffect>();
            var layout = LooseFootedSpritsailLayout.Shared;
            ropes = new LooseFootedSpritsailRopes(
                rig: Rig,
                layout: layout,
                source: layout.Halyard.Material == "Angle"
                    ? leftRope
                    : Reef.GetComponent<RopeEffect>()
            );
        }

        private void OnEnable()
        {
            guideDirty = true;
            WinchControls.RequestUpdate(boat: boat);
        }

        internal void Refresh()
        {
            var nextMast = Rig.Mast;
            var nextBoat = Rig.Boat;
            if (mast != nextMast || boat != nextBoat)
            {
                ReleaseControls();
                mast = nextMast;
                boat = nextBoat;
                guideWarned = false;
            }
            if (!CanRequestControls())
            {
                ReleaseControls();
                return;
            }
            if (group == null)
                group = WinchControls.Register(
                    boat: boat,
                    owner: gameObject,
                    consumer: this,
                    donor: mast,
                    label: "Loose Footed Spritsail"
                );
            Reef.gameObject.SetActive(value: Placed(control: winches.Reef, controller: Reef));
            leftRope.ReceiveSailArea(area: Rig.Sail.sailArea);
            rightRope.ReceiveSailArea(area: Rig.Sail.sailArea);
            SetSheetsActive(
                active: Placed(control: winches.Left, controller: Left)
                    && Placed(control: winches.Right, controller: Right)
            );
        }

        internal void InvalidateGuide() => guideDirty = true;

        private void RefreshGuide()
        {
            if (Rig.ClothGeometry == null)
                return;
            if (
                guideDirty
                || (
                    !ReferenceEquals(reefGuide, null)
                    && (!reefGuide || !reefGuide.gameObject.activeInHierarchy)
                )
            )
            {
                reefGuide = FindGuide();
                guideDirty = false;
                if (reefGuide)
                    guideWarned = false;
            }
            if (
                !reefGuide
                && !guideWarned
                && Rig.Sail.IsInstalled()
                && !GameState.currentlyLoading
                && !GameState.shipyardUpdatingOrder
            )
            {
                Plugin.Log.LogWarning(
                    $"No valid spritsail halyard guide. Boat={boat.name}, mast={mast.orderIndex}, sail={Rig.Sail.sailName}, mastOrder={Rig.Sail.mastOrder}. Halyard rope hidden."
                );
                guideWarned = true;
            }
        }

        private Transform FindGuide()
        {
            var guides = mast.mastReefAtt;
            int order = Rig.Sail.mastOrder;
            if (
                guides != null
                && order >= 0
                && order < guides.Length
                && EligibleGuide(guide: guides[order])
            )
                return guides[order];
            Transform closest = null;
            float distance = float.PositiveInfinity;
            foreach (var candidates in new[] { mast.mastReefAtt, mast.mastReefAttExtension })
            {
                if (candidates == null)
                    continue;
                foreach (var candidate in candidates)
                {
                    if (!EligibleGuide(guide: candidate))
                        continue;
                    float next = (candidate.position - Rig.Frame.position).sqrMagnitude;
                    if (next < distance)
                    {
                        closest = candidate;
                        distance = next;
                    }
                }
            }
            return closest;
        }

        private bool EligibleGuide(Transform guide)
        {
            if (!guide || !guide.gameObject.activeInHierarchy || Rig.ClothGeometry == null)
                return false;
            var point = Rig.Frame.InverseTransformPoint(position: guide.position);
            return Rig.ClothGeometry.CanRoute(guide: point);
        }

        internal void Draw()
        {
            if (group != null && ropes.UsesGuide)
                RefreshGuide();
            ropes.Draw(
                winch: Reef.gameObject.activeInHierarchy ? Reef.transform : null,
                guide: reefGuide
            );
        }

        private static bool Placed(GPButtonRopeWinch control, RopeController controller) =>
            control && control.gameObject.activeInHierarchy && control.rope == controller;

        private void SetSheetsActive(bool active)
        {
            if (active && !sheetsActive)
                sheetsEnabledFrame = Time.frameCount;
            sheetsActive = active;
            if (AngleMaster)
                AngleMaster.enabled = active;
            if (Left)
                Left.gameObject.SetActive(value: active);
            if (Right)
                Right.gameObject.SetActive(value: active);
            if (!active)
            {
                HideClothRope(rope: leftRope);
                HideClothRope(rope: rightRope);
            }
        }

        private static void HideClothRope(RopeEffect rope)
        {
            // Native 3D ropes are siblings of their controller, not children.
            // Deactivating the controller alone can leave a rope visible at its old seat.
            var cloth = rope ? clothRope(rope) : null;
            if (cloth)
                cloth.gameObject.SetActive(value: false);
        }

        private bool CanRequestControls() =>
            isActiveAndEnabled
            && boat
            && mast
            && mast.gameObject.activeInHierarchy
            && Rig.Mast == mast;

        public bool TryGetControlRequest(out SailControlRequest request)
        {
            request = default;
            if (!CanRequestControls())
                return false;
            // The allocator wakes on rigging changes and delayed part activation.
            InvalidateGuide();
            supports[0] = mast;
            request = new SailControlRequest
            {
                Owner = gameObject,
                Boat = boat,
                Forward = mast,
                Halyard = mast,
                Supports = supports,
                SourcePolicy = NativeControlSourcePolicy.FittedMast,
                SourceMast = mast,
                FittedSheetSpan = Rig.FittedSheetSpan,
                Left = Left,
                Right = Right,
                Reef = Reef,
            };
            return true;
        }

        public void OnControlsChanged(SailControlSet controls) => winches = controls;

        private void HideControls()
        {
            SetSheetsActive(active: false);
            if (Reef)
                Reef.gameObject.SetActive(value: false);
            ropes?.Hide();
            reefGuide = null;
            guideDirty = true;
        }

        private void ReleaseControls()
        {
            HideControls();
            if (group != null && boat)
                WinchControls.Unregister(boat: boat, owner: gameObject, consumer: this);
            group = null;
            winches = default;
        }

        // Keep controllers in place during hierarchy activation changes. The allocator
        // releases inactive requests on its next update, when reparenting is safe.
        private void OnDisable()
        {
            HideControls();
            WinchControls.RequestUpdate(boat: boat);
        }

        private void OnDestroy()
        {
            HideControls();
            // Final disposal releases claims without rescuing ropes into a dying boat.
            group?.Dispose();
            // Controllers may have been detached to the boat during live placement.
            if (Left)
                Destroy(obj: Left.gameObject);
            if (Right)
                Destroy(obj: Right.gameObject);
            if (Reef)
                Destroy(obj: Reef.gameObject);
        }
    }
}
