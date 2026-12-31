// Shared prefab references and control contract for mast sails with paired sheets.
using MoreSailwindSails.Controls;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    internal abstract class LooseFootedRig : FamilySailRig, INativeSailControlRig
    {
        [SerializeField]
        internal Sail Sail;

        [SerializeField]
        internal SailFlutterAudio FlutterAudio;

        [SerializeField]
        internal Transform Frame;

        [SerializeField]
        internal Transform ClothBone;

        [SerializeField]
        internal Transform SheetLineAttachment;

        [SerializeField]
        internal Transform ReefLineAttachment;

        [SerializeField]
        internal float BaseScale;

        [SerializeField]
        internal Texture2D Canvas;

        [SerializeField]
        internal MeshRenderer ColorReference;

        [SerializeField]
        internal Material TemplateMaterial;
        internal BoatRefs Boat { get; private protected set; }
        internal float? FittedSheetSpan { get; private protected set; }
        internal bool SailingReady { get; private protected set; }
        internal Mast Mast => mast;
        internal bool Fitted => fitted;

        internal virtual ILooseFootedHalyard CreateHalyard(RopeEffect source) =>
            new LooseFootedRopes(rig: this, layout: Layout, source: source);

        internal abstract bool CanRoute(Vector3 guide);
        internal abstract LooseFootedLayout Layout { get; }
        internal abstract float TopsailRise { get; }
        internal abstract void Refresh();
        protected abstract void RefreshPose();
        internal abstract void SyncColor();
        protected Rigidbody body;
        protected HingeJoint hinge;
        protected LooseFootedRigging rigging;
        protected ShipyardSailColChecker checker;
        protected bool fitted;
        protected int fittedFrame;
        protected Mast mast;
        protected Vector3 neutralPosition;
        protected SkinnedMeshRenderer clothRenderer;
        protected bool dirty = true;

        void INativeSailControlRig.AttachControls()
        {
            Refresh();
            if (rigging)
                rigging.Refresh();
        }

        internal bool PrepareSailing()
        {
            SailingReady = false;
            Refresh();
            UpdateBodyMotion();
            rigging.Refresh();
            RefreshPose();
            // A closed sail must stop wind torque as well as propulsion, without resetting azimuth.
            if (Sail.IsInstalled() && Sail.currentUnroll <= 0.001f)
            {
                LooseFootedPhysics.Clear(sail: Sail);
                return false;
            }
            bool ready =
                isActiveAndEnabled
                && fitted
                && Time.frameCount > fittedFrame
                && mast
                && mast.gameObject.activeInHierarchy
                && Sail.IsInstalled()
                && Sail.shipRigidbody
                && Sail.shipRigidbody == mast.shipRigidbody
                && GameState.playing
                && !GameState.currentShipyard
                && !GameState.shipyardUpdatingOrder
                && !checker.checking
                && rigging.SheetsReady
                && MastFittingGeometry.Finite(value: Sail.minAngle)
                && MastFittingGeometry.Finite(value: Sail.maxAngle)
                && Sail.minAngle < Sail.maxAngle;
            if (!ready)
            {
                LooseFootedPhysics.Clear(sail: Sail);
                return false;
            }
            SailingReady = true;
            return true;
        }

        protected void UpdateBodyMotion()
        {
            var ship = hinge.connectedBody;
            // A kinematic sail joined to a dynamic boat anchors the boat to the sail.
            // Match the connected body's mode regardless of deployment, controls or loading.
            bool kinematic = !ship || ship.isKinematic;
            if (body.isKinematic == kinematic)
                return;
            body.isKinematic = kinematic;
            if (kinematic)
                return;
            // Rejoin moving boats without introducing a stationary mass at the mast.
            body.velocity = ship.GetPointVelocity(worldPoint: body.worldCenterOfMass);
            body.angularVelocity = ship.angularVelocity;
        }

        internal void ChangeScale(float height, float width)
        {
            MastSailFitting.ChangeScale(root: ScaleRoot, height: height, width: width);
            dirty = true;
            Refresh();
            MastSailFitting.RefreshArea(sail: Sail);
        }

        internal void PositionCollisionChecker(ShipyardSailColChecker target, float angle)
        {
            Refresh();
            MastSailFitting.PositionCollisionChecker(
                root: target.transform,
                mast: mast,
                frame: Frame,
                neutralPosition: neutralPosition,
                angle: angle
            );
        }

        protected void Initialize()
        {
            body = GetComponent<Rigidbody>();
            hinge = GetComponent<HingeJoint>();
            rigging = GetComponent<LooseFootedRigging>();
            checker = Sail.GetComponent<SailConnections>().colChecker;
            clothRenderer = Sail.cloth.GetComponent<SkinnedMeshRenderer>();
        }

        protected void Release()
        {
            ReleaseStruck();
            if (checker && !checker.transform.IsChildOf(parent: transform))
                Destroy(obj: checker.gameObject);
            if (
                clothRenderer
                && clothRenderer.sharedMaterial
                && clothRenderer.sharedMaterial != TemplateMaterial
            )
                Destroy(obj: clothRenderer.sharedMaterial);
        }

        protected Material RestoreCanvas()
        {
            var renderer = Sail.cloth.GetComponent<SkinnedMeshRenderer>();
            var material = renderer.sharedMaterial;
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
            material.mainTexture = Canvas ? Canvas : Texture2D.whiteTexture;
            var previous = ColorReference.sharedMaterial;
            if (previous && previous != material && previous != TemplateMaterial)
                Destroy(obj: previous);
            ColorReference.sharedMaterial = material;
            return material;
        }
    }
}
