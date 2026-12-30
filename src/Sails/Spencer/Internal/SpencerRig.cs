// Fits the stationary jackstay and rotating gaff about the same swivel pin.
using MoreSailwindSails.Controls;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.Spencer
{
    [DefaultExecutionOrder(100)]
    internal sealed class SpencerRig : LooseFootedRig
    {
        internal override FamilyDefinition Family => SailRegistry.Spencers.Definition;

        [SerializeField]
        internal Transform Gaff,
            FixedFrame,
            ShaftFrame,
            Standing,
            Collars,
            PeakCollar,
            Ties;

        [SerializeField]
        internal Transform[] Hanks;

        [SerializeField]
        internal BoxCollider[] Clearance;

        [SerializeField]
        internal float SupportRise;
        internal override float TopsailRise => SupportRise * ScaleRoot.localScale.y;
        internal override LooseFootedLayout Layout => LooseFootedLayout.Spencer;

        // The attachment stays on the raised gaff throughout the reef stroke.
        internal override bool CanRoute(Vector3 guide) => true;

        internal override void SyncColor() => RestoreCanvas();

        private SpencerAssetData data;
        private SpencerGeometry geometry;
        private SpencerCloth cloth;
        private RoutedRope[] supports;
        private Transform parent;
        private Collider shaft;
        private Vector3 size;
        private Rigidbody mastBody;
        private float radius;
        private readonly MastFittingSections sections = new MastFittingSections();
        private float deployment = -1;

        // Sail.UpdateWindForceOnSail already scales force by currentUnroll.
        internal float ReefPowerMultiplier =>
            geometry != null && Sail.currentUnroll > .001f
                ? geometry.AreaFraction / Sail.currentUnroll
                : 0;

        private void Awake()
        {
            Initialize();
            data = SpencerPrefab.CreateAsset(prefabIndex: Sail.prefabIndex);
            geometry = new SpencerGeometry(data: data);
            cloth = new SpencerCloth(
                rig: this,
                geometry: geometry,
                renderer: clothRenderer,
                data: data
            );
            supports = new RoutedRope[data.Supports.Length];
            var source = rigging.Left.GetComponent<RopeEffect>();
            for (int i = 0; i < supports.Length; i++)
                supports[i] = LooseFootedRopes.Create(
                    parent: Frame,
                    name: "Peak support " + i,
                    source: source,
                    count: 2
                );
            Sail.windcenter.SetParent(parent: ClothBone, worldPositionStays: false);
            Sail.windcenter.localRotation = Quaternion.LookRotation(
                forward: Vector3.up,
                upwards: Vector3.right
            );
        }

        private void OnEnable()
        {
            dirty = true;
            Refresh();
        }

        private void OnDisable()
        {
            SailingReady = false;
            if (FlutterAudio)
                FlutterAudio.Silence();
        }

        private void OnDestroy()
        {
            cloth?.Release();
            Release();
        }

        private void LateUpdate()
        {
            Refresh();
            rigging.Refresh();
            if (!fitted)
            {
                FlutterAudio.Silence();
                return;
            }
            RefreshPose();
            // The hinge moves the entire sail body. Cancel that movement for the fixed hardware.
            FixedFrame.SetPositionAndRotation(
                position: mast.transform.TransformPoint(
                    position: neutralPosition + ShaftFrame.localPosition
                ),
                rotation: mast.transform.rotation * Frame.localRotation
            );
            if (sections.Refresh(vessel: Boat, lower: mast, frame: ShaftFrame))
            {
                var seat = sections.Seat(
                    height: data.SupportHeight * ClothBone.localScale.y,
                    swing: Quaternion.identity,
                    baseRadius: radius
                );
                PeakCollar.localPosition = seat.center;
                PeakCollar.localRotation = Quaternion.FromToRotation(
                    fromDirection: Vector3.up,
                    toDirection: seat.axis
                );
                PeakCollar.localScale = new Vector3(
                    seat.radius / data.Radius,
                    ClothBone.localScale.y,
                    seat.radius / data.Radius
                );
            }
            for (int i = 0; i < supports.Length; i++)
            {
                var rope = supports[i];
                rope.SetPosition(
                    index: 0,
                    position: PeakCollar.TransformPoint(position: Vector3.back * data.Radius)
                );
                rope.SetPosition(
                    index: 1,
                    position: Gaff.TransformPoint(position: data.Supports[i])
                );
                rope.SetVisible(visible: true);
            }
            cloth.Render(deployment: deployment);
            rigging.Draw();
        }

        protected override void RefreshPose()
        {
            if (!fitted)
                return;
            float set = Sail.currentUnroll <= .001f ? 0 : Mathf.Clamp01(Sail.currentUnroll);
            if (deployment == set)
                return;
            deployment = set;
            geometry.Pose(deployment: set);
            for (int i = 0; i < Hanks.Length; i++)
                Hanks[i].localPosition = geometry.Hanks[i];
            Ties.gameObject.SetActive(value: set == 0);
            SheetLineAttachment.localPosition = geometry.Vertices[SpencerGeometry.Clew];
            Sail.windcenter.localPosition = geometry.WindCenter;
        }

        internal override void Refresh()
        {
            if (!isActiveAndEnabled || data == null)
                return;
            if (transform.parent != parent)
            {
                parent = transform.parent;
                mast = parent ? parent.GetComponent<Mast>() : null;
                shaft = mast ? mast.GetComponent<Collider>() : null;
                if (mast && !shaft && mast.mastCols != null)
                    foreach (var capsule in mast.mastCols)
                        if (capsule)
                        {
                            shaft = capsule;
                            break;
                        }
                Boat = mast ? mast.GetComponentInParent<BoatRefs>() : null;
                fitted = false;
                FittedSheetSpan = null;
                dirty = true;
            }
            if (!mast)
                return;
            var origin = new Vector3(0, 0, Sail.GetCurrentInstallHeight() - mast.mastHeight);
            if (
                !dirty
                && size.Equals(ScaleRoot.localScale)
                && origin == neutralPosition
                && hinge.connectedBody == Sail.shipRigidbody
                && mastBody == mast.shipRigidbody
            )
                return;
            Boat = mast.GetComponentInParent<BoatRefs>();
            mastBody = mast.shipRigidbody;
            neutralPosition = origin;
            size = ScaleRoot.localScale;
            MastMeasurement.Measure(
                mastCollider: shaft,
                mast: mast.transform,
                neutralPosition: origin,
                center: out var center,
                axis: out var axis,
                radius: out radius
            );
            if (!MastFittingGeometry.Finite(value: radius) || radius <= 0)
                radius = data.Radius * BaseScale;
            var aft = Boat
                ? Quaternion.Inverse(
                    MastMeasurement
                        .RelativeMatrix(node: mast.transform, parent: Boat.transform)
                        .rotation
                ) * Vector3.back
                : Vector3.up;
            aft = Vector3.ProjectOnPlane(vector: aft, planeNormal: axis);
            if (aft.sqrMagnitude < 1e-6f)
                aft = Vector3.ProjectOnPlane(vector: Vector3.right, planeNormal: axis);
            var rotation = Quaternion.LookRotation(forward: -aft.normalized, upwards: axis);
            float offset = radius + (data.Pivot - data.Radius) * BaseScale;
            var pivot = center + rotation * Vector3.back * offset;
            transform.localPosition = origin;
            transform.localRotation = Quaternion.identity;
            Frame.localPosition = pivot;
            Frame.localRotation = rotation;
            FixedFrame.localPosition = center;
            ShaftFrame.localPosition = center;
            ShaftFrame.localRotation = rotation;
            sections.Fit(origin: origin);
            FixedFrame.localRotation = rotation;
            hinge.autoConfigureConnectedAnchor = false;
            hinge.anchor = pivot;
            hinge.axis = axis;
            hinge.useLimits = true;
            hinge.useMotor = hinge.useSpring = false;
            hinge.connectedBody = Sail.shipRigidbody;
            var world = mast.transform.TransformPoint(position: origin + pivot);
            hinge.connectedAnchor = Sail.shipRigidbody
                ? Sail.shipRigidbody.transform.InverseTransformPoint(position: world)
                : world;
            body.centerOfMass = pivot;
            body.inertiaTensor = Vector3.one * body.mass;
            body.inertiaTensorRotation = Quaternion.identity;
            UpdateBodyMotion();
            rigging.AngleMaster.UpdateInitialAngle();
            var scale = new Vector3(size.z, size.y, size.z) * BaseScale;
            ClothBone.localScale = scale;
            Standing.localScale = new Vector3(BaseScale, scale.y, BaseScale);
            Standing.localPosition = Vector3.back * offset;
            Collars.localScale = new Vector3(radius / data.Radius, scale.y, radius / data.Radius);

            var rendererTransform = Sail.cloth.transform;
            rendererTransform.localPosition = Vector3.zero;
            rendererTransform.localRotation = Quaternion.identity;
            rendererTransform.localScale = new Vector3(1 / size.x, 1 / size.y, 1 / size.z);
            Sail.cloth.enabled = false;
            Sail.sailArea = BaseArea * size.y * size.z;
            var span =
                rotation
                * Vector3.forward
                * (
                    data.Sail.Vertices[SpencerGeometry.Clew].z
                    - data.Sail.Vertices[SpencerGeometry.Throat].z
                )
                * scale.z;
            FittedSheetSpan = Boat
                ? SailControlGeometry.SheetSpan(
                    neutralWidthInBoat: MastMeasurement
                        .RelativeMatrix(node: mast.transform, parent: Boat.transform)
                        .MultiplyVector(vector: span)
                )
                : null;
            RefreshCollision(scale: scale);
            rigging.InvalidateGuide();
            fitted = true;
            fittedFrame = Time.frameCount;
            dirty = false;
            cloth.InvalidateBounds();
            deployment = -1;
            RefreshPose();
        }

        private void RefreshCollision(Vector3 scale)
        {
            // Follow the raked head and rising foot with a strip per panel column.
            for (int i = 0; i < Clearance.Length; i++)
            {
                var box = Clearance[i];
                var bounds = new Bounds(center: data.Sail.Vertices[i], size: Vector3.zero);
                for (int j = i; j < data.Sail.Vertices.Length; j += SpencerGeometry.Columns)
                {
                    bounds.Encapsulate(point: data.Sail.Vertices[j]);
                    bounds.Encapsulate(point: data.Sail.Vertices[j + 1]);
                }
                // Include the projecting cap beyond the peak and the raised spar above the cloth.
                if (i == Clearance.Length - 1)
                    bounds.Encapsulate(
                        point: new Vector3(0, data.Gaff.BoundsMax.y, data.Gaff.BoundsMin.z)
                    );
                var middle = bounds.center;
                middle.x = 0;
                middle.y += .15f;
                var extent = bounds.size;
                extent.x = .18f;
                extent.y += .30f;
                box.transform.localPosition =
                    Frame.localPosition + Frame.localRotation * Vector3.Scale(a: middle, b: scale);
                box.transform.localRotation = Frame.localRotation;
                box.size = Vector3.Scale(a: extent, b: scale);
            }
        }
    }
}
