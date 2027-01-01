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
            Deck,
            Jackstay,
            Tail,
            Collars,
            Bracket,
            PeakCollar,
            MastBlock,
            GaffBlock,
            TackRing,
            ClewRing,
            Struck;

        [SerializeField]
        internal MeshRenderer StruckRenderer;

        [SerializeField]
        internal Transform[] Hanks,
            Splices;

        [SerializeField]
        internal BoxCollider[] Clearance;

        [SerializeField]
        internal float SupportRise;
        internal override float TopsailRise => SupportRise * ScaleRoot.localScale.y;
        internal override LooseFootedLayout Layout => LooseFootedLayout.Spencer;

        // The attachment stays on the raised gaff throughout the reef stroke.
        internal override bool CanRoute(Vector3 guide) => true;

        internal override void SyncColor() =>
            StruckRenderer.sharedMaterial = RecolorStruck(cloth: RestoreCanvas());

        internal override ILooseFootedHalyard CreateHalyard(RopeEffect source) =>
            new SpencerHalyard(rig: this, source: source);

        internal SpencerAssetData Data => data;
        private SpencerAssetData data;
        private SpencerGeometry geometry;
        private SpencerCloth cloth;

        [SerializeField]
        internal Material Cord;
        private (LineRenderer line, RoutedRope rope)[] supports;
        private Transform parent;
        private Collider shaft;
        private Vector3 size;
        private Rigidbody mastBody;
        private float peakRadius;
        private MeshFilter mastFilter;
        private readonly MastSurface mastSurface = new MastSurface();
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
            data = SailRegistry.Spencers.Runtime(prefabIndex: Sail.prefabIndex);
            geometry = new SpencerGeometry(data: data);
            cloth = new SpencerCloth(
                rig: this,
                geometry: geometry,
                renderer: clothRenderer,
                data: data
            );
            supports = new (LineRenderer, RoutedRope)[data.Supports.Length];
            for (int i = 0; i < supports.Length; i++)
            {
                var root = new GameObject(name: "Peak support " + i);
                root.transform.SetParent(parent: Frame, worldPositionStays: false);
                var line = root.AddComponent<LineRenderer>();
                line.sharedMaterial = Cord;
                line.generateLightingData = true;
                line.positionCount = 2;
                supports[i] = (line, RoutedRope.AttachLocal(line: line));
            }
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
            if (
                sections.Refresh(
                    vessel: Boat,
                    lower: mast,
                    frame: ShaftFrame,
                    deckClearance: (data.Pivot - data.Radius) * BaseScale
                )
            )
            {
                FitJackstay();
                var seat = sections.Seat(
                    height: data.SupportHeight * ClothBone.localScale.y,
                    swing: Quaternion.identity,
                    baseRadius: peakRadius
                );
                PeakCollar.localPosition = seat.center;
                PeakCollar.localRotation = Quaternion.FromToRotation(
                    fromDirection: Vector3.up,
                    toDirection: seat.axis
                );
                PeakCollar.localScale = SpencerGeometry.CollarScale(
                    radius: seat.radius,
                    reference: data.Radius,
                    verticalScale: ClothBone.localScale.y
                );
            }
            var start = Frame.InverseTransformPoint(
                position: PeakCollar.TransformPoint(position: data.PeakEye)
            );
            var scale = ClothBone.localScale;
            var inSpar = new Vector3(
                x: start.x / scale.x,
                y: start.y / scale.y,
                z: start.z / scale.z
            );
            for (int i = 0; i < supports.Length; i++)
            {
                var rope = supports[i].rope;
                var pin = data.Supports[i];
                var direction = SpencerGeometry.SpliceDirection(pin: pin, lead: inSpar);
                Splices[i].localRotation = Quaternion.FromToRotation(
                    fromDirection: Vector3.up,
                    toDirection: direction
                );
                rope.Local.SetPosition(index: 0, position: start);
                rope.Local.SetPosition(
                    index: 1,
                    position: Vector3.Scale(a: pin + direction * data.SpliceLength, b: scale)
                );
                rope.Local.Visible = true;
                rope.RefreshLocal();
            }
            cloth.Render(deployment: deployment);
            rigging.Draw();
        }

        private void FitJackstay()
        {
            var swivel = Standing.localPosition;
            var deck = sections.DeckPoint ?? swivel + Vector3.down * Sail.GetCurrentInstallHeight();
            var fit = SpencerGeometry.JackstayFit(
                data: data,
                swivel: swivel,
                deck: deck,
                verticalScale: Standing.localScale.y,
                baseScale: BaseScale
            );
            Deck.localPosition = deck;
            Deck.localScale = Vector3.one * fit.hardwareScale;
            FitLine(line: Jackstay, bottom: fit.hank, top: fit.head);
            FitLine(line: Tail, bottom: fit.foot, top: fit.hank);
        }

        private void FitLine(Transform line, Vector3 bottom, Vector3 top)
        {
            var span = top - bottom;
            line.localPosition = bottom;
            line.localRotation = Quaternion.FromToRotation(
                fromDirection: Vector3.up,
                toDirection: span
            );
            line.localScale = new Vector3(
                x: BaseScale,
                y: span.magnitude / data.Jackstay.BoundsMax.y,
                z: BaseScale
            );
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
            clothRenderer.enabled = set > 0;
            Struck.gameObject.SetActive(value: set == 0);
            SheetLineAttachment.localPosition = geometry.Vertices[SpencerGeometry.Clew];
            ClewRing.localPosition = Vector3.Scale(
                a: SheetLineAttachment.localPosition,
                b: ClothBone.localScale
            );
            TackRing.localPosition = Vector3.Scale(
                a: geometry.Vertices[SpencerGeometry.Tack],
                b: ClothBone.localScale
            );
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
                mastFilter = mast ? mast.GetComponent<MeshFilter>() : null;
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
            if (mastSurface.Update(source: mastFilter ? mastFilter.sharedMesh : null))
                dirty = true;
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
                radius: out float radius
            );
            if (!MastFittingGeometry.Finite(value: radius) || radius <= 0)
                radius = data.Radius * BaseScale;
            var rotation = MastMeasurement.Rotation(
                mast: mast.transform,
                boat: Boat ? Boat.transform : null,
                axis: axis
            );
            var scale = new Vector3(size.z, size.y, size.z) * BaseScale;
            var seats = mastSurface.Measure(
                origin: origin + center,
                rotation: rotation,
                fallback: radius,
                fit: sample =>
                    SpencerGeometry.CollarRadii(data: data, verticalScale: scale.y, sample: sample)
            );
            peakRadius = seats.peak;
            float offset = seats.truss + (data.Pivot - data.Radius) * BaseScale;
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
            ClothBone.localScale = scale;
            // A width-only resize should leave the thimble round.
            ClewRing.localScale = TackRing.localScale =
                Vector3.one * Mathf.Min(a: scale.y, b: scale.z);
            for (int i = 0; i < supports.Length; i++)
            {
                var line = supports[i].line;
                line.startWidth = line.endWidth = data.SupportWidths[i] * scale.y;
            }
            Standing.localScale = new Vector3(BaseScale, scale.y, BaseScale);
            Standing.localPosition = Vector3.back * offset;
            Collars.localScale = SpencerGeometry.CollarScale(
                radius: seats.truss,
                reference: data.Radius,
                verticalScale: scale.y
            );
            Bracket.localScale = SpencerGeometry.CollarScale(
                radius: seats.bracket,
                reference: data.Radius,
                verticalScale: scale.y
            );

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
