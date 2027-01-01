using System;
using MoreSailwindSails.Controls;
using MoreSailwindSails.Sails.FishermansStaysail;
using MoreSailwindSails.Sails.Utils;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Sails.Utils.Prefabs;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    // Serialized fields are intentionally copied into each installed prefab instance.
    [DefaultExecutionOrder(100)]
    internal sealed class FishermansFlyingSailRig : MonoBehaviour, INativeSailControlRig
    {
        public Sail Sail;
        private FishermansFlyingSailAnimation animation;
        private FishermansFlyingSailAnimation Animation =>
            animation
            ?? (
                animation = SailRegistry
                    .FlyingSails.Runtime(prefabIndex: Sail.prefabIndex)
                    .Animation
            );
        internal FishermansFlyingSailTravel Travel => Animation.Travel;

        public Texture2D Canvas;

        internal void SyncColor()
        {
            if (!Canvas)
                return;
            var material = Sail.cloth.GetComponent<SkinnedMeshRenderer>().sharedMaterial;
            SailTexture.Apply(material: material, canvas: Canvas);
            AnimatedRenderer.sharedMaterial = material;
            FurledColorReference.sharedMaterial = material;
        }

        public Transform[] Bones;
        public Vector3[] Corners;
        public Transform SheetAttachment;
        public Transform[] HalyardAttachments;
        public Transform HalyardGuide;
        public Transform UpperHalyardGuide;
        public MeshRenderer AnimatedRenderer;
        public MeshFilter AnimatedFilter;

        [SerializeField]
        private SkinnedMeshRenderer nativeRenderer;

        [SerializeField]
        private SailFlutterAudio flutterAudio;
        private FishermansStaysailFlutter flutter;
        private float flutterStrength;
        private Mesh instanceMesh;
        private FishermansStaysailFixedHead tack;
        private Vector3[] vertices;
        private static readonly int[] CornerIndices = { 0, 24, 800, 824 };
        public MeshRenderer FurledColorReference;
        public Transform FlyingFrame;
        public Vector3 OriginalHingeAxis;
        public Vector3 OriginalHingeAnchor;
        public bool OriginalAutoAnchor;
        public FishermansFlyingSailSupportLine SupportLine;
        public Transform Shadow;
        private float? fittedSheetSpan;
        internal float? FittedSheetSpan =>
            isActiveAndEnabled
            && boundToMast
            && !bindingDirty
            && Sail
            && lastMount
            && Sail.transform.parent == lastMount.transform
                ? fittedSheetSpan
                : null;
        private FishermansFlyingSailRigging rigging;
        private Mast lastMount;
        private bool bindingDirty = true;
        private bool boundToMast;
        private Vector3 pivot;
        private Vector3 pivotAxis;
        private Vector3 lastScale;
        private Vector3 lastFramePosition;
        private Quaternion lastFrameRotation;

        void INativeSailControlRig.AttachControls() =>
            FishermansFlyingSailRigging.For(sail: Sail).AttachControls();

        private void OnEnable() => bindingDirty = true;

        private void FixedUpdate() => RefreshFlyingFrame();

        internal static void Configure(
            Sail sail,
            Sail donor,
            FishermansFlyingSailMeshData data,
            Mesh mesh,
            Mesh shadowMesh
        )
        {
            float width = data.Corners[1].z - data.Corners[0].z;
            var renderer = SailPrefab.BindCloth(
                sail: sail,
                mesh: mesh,
                material: SailMaterials.Cloth(source: donor)
            );
            var cloth = sail.cloth;
            var scaleRoot = cloth.transform.parent;
            var reef = sail.GetComponent<ReefEffectAnimUniversal>();

            var rig = sail.gameObject.AddComponent<FishermansFlyingSailRig>();
            rig.Sail = sail;
            rig.nativeRenderer = renderer;
            rig.flutterAudio = SailFlutterAudio.Configure(sail: sail, donor: donor, snap: true);
            rig.Corners = data.Corners;
            var originalHinge = sail.GetComponent<HingeJoint>();
            rig.OriginalHingeAxis = originalHinge.axis;
            rig.OriginalHingeAnchor = originalHinge.anchor;
            rig.OriginalAutoAnchor = originalHinge.autoConfigureConnectedAnchor;
            rig.FlyingFrame = new GameObject("FishermansFlyingSail mast pivot frame").transform;
            rig.FlyingFrame.SetParent(sail.transform, false);
            scaleRoot.SetParent(rig.FlyingFrame, false);
            rig.Bones = new Transform[data.Corners.Length];
            for (int i = 0; i < rig.Bones.Length; i++)
            {
                var bone = new GameObject("FishermansFlyingSail corner " + i).transform;
                bone.SetParent(cloth.transform, false);
                bone.localPosition = data.Corners[i];
                rig.Bones[i] = bone;
            }
            // RopeEffect.LookAt rotates both endpoint transforms. Never give
            // it a skin bone directly: use independent leaves beneath the bones.
            rig.HalyardAttachments = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var attachment = new GameObject("FishermansFlyingSail head halyard " + i).transform;
                attachment.SetParent(rig.Bones[i], false);
                rig.HalyardAttachments[i] = attachment;
            }
            var connections = sail.GetComponent<SailConnections>();
            rig.SheetAttachment = SailControllers.BindJib(
                connections: connections,
                donor: donor,
                clew: rig.Bones[3],
                head: rig.HalyardAttachments[0]
            );
            // Keep both guides on the sail instead of moving them to optional mast slots.
            rig.HalyardGuide = connections.mastReefAttachment;
            rig.UpperHalyardGuide = connections.mastReefAttExtension;
            connections.mastReefAttachment = null;
            connections.mastReefAttExtension = null;
            // A hauled sheet targets the authored sheeted-in pose on either tack.
            // The donor jib instead closes its port/starboard sheets at +16/-16 degrees.
            ((RopeControllerSailAngleJib)connections.angleControllerLeft).closestAngle = 0f;
            ((RopeControllerSailAngleJib)connections.angleControllerRight).closestAngle = 0f;
            var left = connections.angleControllerLeft.GetComponent<RopeEffect>();
            var right = connections.angleControllerRight.GetComponent<RopeEffect>();
            rig.SupportLine = FishermansFlyingSailSupportLine.Create(
                sail.transform,
                left,
                right,
                rig.Bones
            );
            sail.windcenter = new GameObject("FishermansFlyingSail wind center").transform;
            sail.windcenter.SetParent(scaleRoot, false);
            sail.windcenter.localPosition = data.WindCenter * width;
            sail.windcenter.localRotation = data.WindRotation;
            connections.colChecker = SailPrefab
                .NewNode(name: "Sail clearance", parent: scaleRoot)
                .gameObject.AddComponent<ShipyardSailColChecker>();
            ConfigureCollision(
                checker: connections.colChecker,
                width: width,
                maximumAngle: data.Animation.Travel.MaximumAngle
            );
            var box = SailPrefab.Shadow(
                frame: rig.FlyingFrame,
                mesh: shadowMesh,
                scale: scaleRoot.localScale
            );
            rig.Shadow = box.transform;
            box.center = new Vector3(mesh.bounds.center.x, 0, mesh.bounds.center.z);
            box.size = new Vector3(
                mesh.bounds.size.x,
                mesh.bounds.size.y * 2 + 0.1f,
                mesh.bounds.size.z
            );
            var surface = new GameObject("FishermansFlyingSail animated cloth");
            surface.transform.SetParent(cloth.transform, false);
            rig.AnimatedFilter = surface.AddComponent<MeshFilter>();
            rig.AnimatedFilter.sharedMesh = mesh;
            rig.AnimatedRenderer = surface.AddComponent<MeshRenderer>();
            rig.AnimatedRenderer.sharedMaterials = renderer.sharedMaterials;
            rig.AnimatedRenderer.enabled = false;
            var furled = new GameObject("FishermansFlyingSail furled color reference");
            furled.transform.SetParent(scaleRoot, false);
            rig.FurledColorReference = furled.AddComponent<MeshRenderer>();
            rig.FurledColorReference.sharedMaterials = renderer.sharedMaterials;
            rig.FurledColorReference.enabled = false;
            reef.furledSail = rig.FurledColorReference;
        }

        private static void ConfigureCollision(
            ShipyardSailColChecker checker,
            float width,
            float maximumAngle
        )
        {
            // The native checker sweeps whole degrees. Include the final fractional pose.
            checker.startMaxAngle = Mathf.CeilToInt(maximumAngle);
            checker.startMinAngle = -checker.startMaxAngle;
            checker.colAngleMin = checker.startMinAngle;
            checker.colAngleMax = checker.startMaxAngle;
            var root = checker.transform;
            for (int i = 0; i < FishermansFlyingSailGeometry.Columns; i++)
            {
                var box = SailPrefab
                    .NewNode(name: "FishermansFlyingSail collision strip " + i, parent: root)
                    .gameObject.AddComponent<BoxCollider>();
                FishermansFlyingSailMastInstallationGeometry.CollisionStrip(
                    width,
                    i,
                    0,
                    out var center,
                    out var size
                );
                box.center = center;
                box.size = size;
                box.isTrigger = true;
            }
        }

        internal bool RefreshFlyingFrame()
        {
            if (!Sail || !FlyingFrame || Bones == null || Bones.Length != 4)
                return false;
            var mount = Sail.transform.parent ? Sail.transform.parent.GetComponent<Mast>() : null;
            if (mount != lastMount)
            {
                bool wasBound = boundToMast;
                lastMount = mount;
                rigging = mount ? FishermansFlyingSailRigging.For(Sail) : null;
                if (wasBound && !rigging)
                {
                    FlyingFrame.localPosition = Vector3.zero;
                    FlyingFrame.localRotation = Quaternion.identity;
                    var originalHinge = Sail.GetComponent<HingeJoint>();
                    originalHinge.axis = OriginalHingeAxis;
                    originalHinge.anchor = OriginalHingeAnchor;
                    originalHinge.autoConfigureConnectedAnchor = OriginalAutoAnchor;
                }
                boundToMast = false;
                bindingDirty = true;
            }
            if (!rigging || !rigging.Bind(mount))
            {
                fittedSheetSpan = null;
                bindingDirty = true;
                return false;
            }

            rigging.LuffSailFrame(out var forePoint, out var foreAxis);
            var scaleRoot = Sail.cloth.transform.parent;
            // Preserve the native saved installation coordinate. Offset the
            // model and hinge together onto the fixed offset luff line. Sheet
            // rotation then leaves both short mast ties stationary.
            var origin = new Vector3(0, 0, Sail.GetCurrentInstallHeight() - mount.mastHeight);
            var nextPivot = mount.transform.InverseTransformPoint(forePoint) - origin;
            var nextAxis = mount.transform.InverseTransformDirection(foreAxis).normalized;
            var aftDirection = mount.transform.InverseTransformDirection(
                Vector3.ProjectOnPlane(rigging.AftReference - forePoint, foreAxis).normalized
            );
            var alignment =
                Quaternion.LookRotation(aftDirection, Vector3.Cross(aftDirection, nextAxis))
                * Quaternion.Inverse(scaleRoot.localRotation);
            FlyingFrame.localRotation = alignment;
            FlyingFrame.localPosition = FishermansFlyingSailFrameGeometry.ModelOffset(
                nextPivot,
                alignment
                    * (
                        scaleRoot.localPosition
                        + scaleRoot.localRotation * Vector3.Scale(Corners[0], scaleRoot.localScale)
                    )
            );
            bool changed =
                bindingDirty
                || !boundToMast
                || FishermansFlyingSailFrameGeometry.PositionChanged(nextPivot, pivot)
                || FishermansFlyingSailFrameGeometry.PositionChanged(nextAxis, pivotAxis)
                || FishermansFlyingSailFrameGeometry.PositionChanged(
                    lastScale,
                    scaleRoot.localScale
                )
                || FishermansFlyingSailFrameGeometry.PositionChanged(
                    lastFramePosition,
                    FlyingFrame.localPosition
                )
                || Quaternion.Angle(lastFrameRotation, FlyingFrame.localRotation) > 0.05f;
            if (changed)
            {
                var body = Sail.GetComponent<Rigidbody>();
                var hinge = Sail.GetComponent<HingeJoint>();
                if (!boundToMast || GameState.currentShipyard)
                    body.rotation = mount.transform.rotation;
                body.position = forePoint - body.rotation * nextPivot;
                RefreshCollisionStrips();
                hinge.autoConfigureConnectedAnchor = false;
                hinge.connectedBody = mount.shipRigidbody;
                hinge.axis = nextAxis;
                hinge.anchor = nextPivot;
                hinge.connectedAnchor = mount.shipRigidbody.transform.InverseTransformPoint(
                    forePoint
                );
                if (!boundToMast)
                    Sail.GetComponent<JibAngleMaster>().UpdateInitialAngle();
                pivot = nextPivot;
                pivotAxis = nextAxis;
                lastScale = scaleRoot.localScale;
                lastFramePosition = FlyingFrame.localPosition;
                lastFrameRotation = FlyingFrame.localRotation;
                var neutralWidth = mount.transform.TransformVector(
                    FlyingFrame.localRotation
                        * (
                            scaleRoot.localRotation
                            * Vector3.Scale(
                                new Vector3(0f, 0f, Corners[1].z - Corners[0].z),
                                scaleRoot.localScale
                            )
                        )
                );
                fittedSheetSpan = MoreSailwindSails.Controls.SailControlGeometry.SheetSpan(
                    neutralWidthInBoat: rigging.Pair.Boat.transform.InverseTransformVector(
                        neutralWidth
                    )
                );
                boundToMast = true;
                bindingDirty = false;
            }
            return true;
        }

        private void RefreshCollisionStrips()
        {
            // The entire neutral panel is outside the mast rim. Keep its first
            // strip: clipping a mast radius here would hide real obstructions.
            var boxes = Sail.GetComponent<SailConnections>()
                .colChecker.GetComponentsInChildren<BoxCollider>(true);
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].enabled = FishermansFlyingSailMastInstallationGeometry.CollisionStrip(
                    -Corners[0].z,
                    i,
                    0,
                    out var center,
                    out var size
                );
                boxes[i].center = center;
                boxes[i].size = size;
            }
        }

        internal bool PositionCollisionChecker(
            Transform checker,
            float angle,
            out Quaternion neutralRotation
        ) =>
            MastSailFitting.PositionClothChecker(
                sail: Sail,
                mast: lastMount,
                frame: FlyingFrame,
                pivot: pivot,
                pivotAxis: pivotAxis,
                checker: checker,
                angle: angle,
                neutralRotation: out neutralRotation
            );

        private void PoseAnimation()
        {
            if (!instanceMesh)
            {
                instanceMesh = AnimatedFilter.mesh;
                instanceMesh.MarkDynamic();
                flutter = new FishermansStaysailFlutter(width: -Corners[0].z);
                vertices = new Vector3[instanceMesh.vertexCount];
            }
            var cloth = Sail.cloth.transform;
            var scale = cloth.parent;
            rigging.LuffSailFrame(out var head, out var axis);
            var aft = rigging.AftReference - head;
            var angle = FishermansStaysailTravel.SignedAngle(
                neutral: aft,
                current: cloth.forward,
                mastAxis: axis
            );
            var ease = Animation.SheetEase(angle: angle);
            tack.Update(
                wind: Sail.apparentWind,
                mastAxis: axis,
                aftDirection: aft,
                seconds: Time.deltaTime
            );
            // The clips include sheet rotation. Place them in the mast's neutral
            // frame so the native hinge cannot rotate the rendered sail a second time.
            var origin = new Vector3(0, 0, Sail.GetCurrentInstallHeight() - lastMount.mastHeight);
            var toLocal =
                cloth.worldToLocalMatrix
                * lastMount.transform.localToWorldMatrix
                * Matrix4x4.TRS(
                    origin + FlyingFrame.localPosition,
                    FlyingFrame.localRotation,
                    Vector3.one
                )
                * Matrix4x4.TRS(scale.localPosition, scale.localRotation, scale.localScale);
            Animation.Pose(
                vertices: vertices,
                deployment: Sail.currentUnroll,
                ease: ease,
                side: -tack.Side,
                width: -Corners[0].z
            );
            for (int i = 0; i < Bones.Length; i++)
                Bones[i].localPosition = toLocal.MultiplyPoint3x4(vertices[CornerIndices[i]]);
            var waves = FlutterWaves();
            for (int i = 0; i < vertices.Length; i++)
                vertices[i] = toLocal.MultiplyPoint3x4(
                    flutter.VisualVertex(authored: vertices[i], index: i, waves: waves)
                );
            instanceMesh.vertices = vertices;
            instanceMesh.RecalculateNormals();
            instanceMesh.RecalculateBounds();
        }

        private Vector4 FlutterWaves()
        {
            bool sailing = SailFlutter.CanAnimate(
                sailing: GameState.playing && !GameState.currentShipyard,
                preview: false,
                loading: GameState.currentlyLoading,
                updatingOrder: GameState.shipyardUpdatingOrder,
                sunk: Sail.damage && Sail.damage.sunk
            );
            flutterStrength = sailing
                ? SailFlutter.SmoothStrength(
                    current: flutterStrength,
                    target: SailFlutter.Strength(
                        capturedWind: Sail.GetCapturedWindFraction(),
                        windSpeed: Sail.apparentWind.magnitude,
                        shadow: Sail.GetCurrentShadowMult()
                    ),
                    deltaTime: Time.deltaTime
                )
                : 0;
            float deployment = FishermansStaysailFlutter.Deployment(unroll: Sail.currentUnroll);
            flutterAudio.SetFlutter(
                strength: flutterStrength,
                deployment: deployment,
                supported: sailing
            );
            return SailFlutter.Waves(
                time: Time.time,
                phase: (GetInstanceID() & 0xffff) * 0.01f,
                strength: flutterStrength * deployment
            );
        }

        private void OnDestroy()
        {
            if (instanceMesh)
                UnityEngine.Object.Destroy(instanceMesh);
        }

        private void OnDisable()
        {
            fittedSheetSpan = null;
            bindingDirty = true;
            if (flutterAudio)
                flutterAudio.Silence();
            if (AnimatedRenderer)
                AnimatedRenderer.enabled = false;
            if (SupportLine)
                SupportLine.Hide();
        }

        private void LateUpdate()
        {
            if (!Sail || Bones == null || Bones.Length != 4)
                return;
            bool supported = RefreshFlyingFrame();
            if (Shadow)
            {
                var scale = Sail.cloth.transform.parent;
                Shadow.localPosition = scale.localPosition;
                Shadow.localRotation = scale.localRotation;
                Shadow.localScale = scale.localScale;
            }
            bool struck = Sail.currentUnroll <= 0f;
            if (supported)
            {
                PoseAnimation();
                HalyardAttachments[0].localPosition = Vector3.zero;
                SheetAttachment.localPosition = Vector3.zero;
                rigging.UpdateHalyard(HalyardAttachments, struck);
                if (struck)
                    SheetAttachment.position = rigging.Pair.ForeHead.transform.position;
            }
            else
                flutterAudio.Silence();
            bool visible = supported && !GameState.currentlyLoading;
            if (visible)
            {
                rigging.LuffSailFrame(out var luffPoint, out var axis);
                var aft = FishermansFlyingSailFrameGeometry.AftDirection(
                    luffPoint,
                    axis,
                    rigging.AftReference
                );
                SupportLine.Draw(
                    Bones,
                    rigging.Pair.AftHead.transform.position,
                    rigging.Pair.ForeHead.transform.position,
                    aft,
                    luffPoint - aft * FishermansFlyingSailFrameGeometry.TieLength,
                    axis,
                    struck
                );
            }
            else
                SupportLine.Hide();
            Sail.cloth.enabled = false;
            nativeRenderer.enabled = false;
            AnimatedRenderer.sharedMaterial = nativeRenderer.sharedMaterial;
            AnimatedRenderer.enabled = visible && !struck;
            FurledColorReference.sharedMaterial = nativeRenderer.sharedMaterial;
            FurledColorReference.enabled = false;
        }
    }
}
