using System;
using MoreSailwindSails.Controls;
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Utils.Profiling;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    // Only the inactive template container owns meshes. Installed copies share
    // these read-only assets and must not destroy them when an individual sail is removed.
    internal sealed class FishermansStaysailAssets : MonoBehaviour
    {
        public Mesh[] Meshes;

        private void OnDestroy()
        {
            if (Meshes == null)
                return;
            foreach (var mesh in Meshes)
                if (mesh)
                    UnityEngine.Object.Destroy(mesh);
        }
    }

    // Serialized fields are intentionally copied into each installed prefab instance.
    [DefaultExecutionOrder(100)]
    internal sealed class FishermansStaysailRig
        : MonoBehaviour,
            INativeSailControlRig,
            IFittedSheetSpan
    {
        public Sail Sail;

        [SerializeField]
        private SailFlutterAudio flutterAudio;
        public FishermansStaysailReefing Reefing;
        private Mesh instanceMesh,
            instanceShadow;
        private bool cutInitialized;
        private FishermansStaysailAnimation animation;
        private FishermansStaysailFlutter flutter;
        private double flutterTime;
        private float flutterStrength;
        private float flutterPhase;
        private Vector3[] animatedVertices;
        private ShipyardSailColChecker animatedChecker;
        private SkinnedMeshRenderer animatedRenderer;
        public Transform[] Bones;
        public Vector3[] Corners;
        public Transform SheetAttachment;
        public Transform HalyardAttachment;
        public Transform MastFrame;

        [SerializeField]
        private Vector3 windCenter;

        [SerializeField]
        private Quaternion windRotation;
        public Vector3 OriginalHingeAxis;
        public Vector3 OriginalHingeAnchor;
        public bool OriginalAutoAnchor;
        public Transform Shadow;
        private FishermansStaysailFixedHead fixedHead;
        private FishermansStaysailRigging rigging;
        private Mast lastMount;
        private bool bindingDirty = true;
        private bool boundToMast;
        private Vector3 pivot;
        private Vector3 pivotAxis;
        private Vector3 lastScale;
        private Vector3 lastFramePosition;
        private Quaternion lastFrameRotation;
        private float? fittedSheetSpan;

        void INativeSailControlRig.AttachControls() =>
            FishermansStaysailRigging.For(Sail).AttachControls();

        public float? FittedSheetSpan =>
            isActiveAndEnabled
            && boundToMast
            && lastMount
            && Sail
            && Sail.transform.parent == lastMount.transform
                ? fittedSheetSpan
                : null;

        public void InvalidateSheetSpan()
        {
            fittedSheetSpan = null;
            bindingDirty = true;
        }

        private void OnDisable()
        {
            InvalidateSheetSpan();
            if (flutterAudio)
                flutterAudio.Silence();
        }

        private void OnEnable() => bindingDirty = true;

        private void FixedUpdate() => RefreshFrame();

        internal static void Configure(
            Sail sail,
            FishermansStaysailMeshData data,
            Mesh mesh,
            Mesh shadowMesh
        )
        {
            var cloth = sail.cloth;
            var renderer = cloth.GetComponent<SkinnedMeshRenderer>();
            var scaleRoot = cloth.transform.parent;
            var reef = sail.GetComponent<ReefEffectAnimUniversal>();
            if (!reef || !reef.overrideAnimator)
                throw new InvalidOperationException("Expected the brig jib's furl animator.");
            var nativeReefing = FishermansStaysailReefing.Create(sail: sail, donor: reef);
            // WindCloth can re-enable the solver and renderer during visibility refreshes.
            var windCloth = cloth.GetComponent<WindCloth>();
            if (windCloth)
                windCloth.enabled = false;
            renderer.enabled = false;
            reef.enabled = false;
            reef.overrideAnimator.enabled = false;
            // Hide the original donor bundle; the fitted copy follows the authored head.
            if (reef.furledSail)
                reef.furledSail.enabled = false;
            // Retain the disabled Animator as Shipyard Expansion's scaling reference.
            scaleRoot.localPosition = Vector3.zero;
            scaleRoot.localRotation = Quaternion.identity;
            cloth.transform.localPosition = Vector3.zero;
            cloth.transform.localRotation = Quaternion.identity;
            cloth.transform.localScale = Vector3.one;

            var rig = sail.gameObject.AddComponent<FishermansStaysailRig>();
            rig.Sail = sail;
            rig.flutterAudio = SailFlutterAudio.Configure(sail: sail);
            rig.Reefing = nativeReefing;
            reef.furledSail = nativeReefing.Bundle;
            rig.Corners = data.Corners;
            var originalHinge = sail.GetComponent<HingeJoint>();
            rig.OriginalHingeAxis = originalHinge.axis;
            rig.OriginalHingeAnchor = originalHinge.anchor;
            rig.OriginalAutoAnchor = originalHinge.autoConfigureConnectedAnchor;
            rig.MastFrame = new GameObject("FishermansStaysail mast pivot frame").transform;
            rig.MastFrame.SetParent(sail.transform, false);
            scaleRoot.SetParent(rig.MastFrame, false);
            rig.Bones = new Transform[data.BonePositions.Length];
            for (int i = 0; i < rig.Bones.Length; i++)
            {
                var bone = new GameObject("FishermansStaysail corner " + i).transform;
                bone.SetParent(cloth.transform, false);
                bone.localPosition = data.BonePositions[i];
                rig.Bones[i] = bone;
            }
            // RopeEffect.LookAt rotates both endpoint transforms. Never give
            // it a skin bone directly: use independent leaves beneath the bones.
            rig.HalyardAttachment = new GameObject("FishermansStaysail aft-head halyard").transform;
            rig.HalyardAttachment.SetParent(rig.Bones[1], false);
            mesh.bindposes = new[] { Matrix4x4.identity };
            // The donor Cloth contains serialized simulation data for a different
            // topology. Keep a disabled replacement for native Sail/WindCloth references.
            var clothObject = cloth.gameObject;
            cloth.enabled = false;
            UnityEngine.Object.DestroyImmediate(cloth);

            renderer.sharedMesh = mesh;
            renderer.bones = new[] { clothObject.transform };
            renderer.rootBone = clothObject.transform;
            renderer.quality = SkinQuality.Bone4;
            renderer.localBounds = new Bounds(
                mesh.bounds.center,
                new Vector3(
                    mesh.bounds.size.x + sail.installHeight * 0.25f,
                    mesh.bounds.size.x * 2.25f,
                    sail.installHeight * 1.25f
                )
            );
            renderer.updateWhenOffscreen = true;
            cloth = clothObject.AddComponent<Cloth>();
            cloth.enabled = false;
            sail.cloth = cloth;
            cloth.coefficients = data.Constraints;
            if (cloth.coefficients.Length != mesh.vertexCount)
                throw new InvalidOperationException(
                    "The new Cloth does not match the trapezoid vertex count."
                );
            var connections = sail.GetComponent<SailConnections>();
            var left = connections.angleControllerLeft.GetComponent<RopeEffect>();
            var right = connections.angleControllerRight.GetComponent<RopeEffect>();
            rig.SheetAttachment = left.attachment;
            if (!rig.SheetAttachment || right.attachment != rig.SheetAttachment)
                throw new InvalidOperationException("Expected a shared brig jib sheet attachment.");
            rig.SheetAttachment.SetParent(rig.Bones[3], false);
            rig.SheetAttachment.localPosition = Vector3.zero;
            // Keep donor audio within SailFlapAudio.Awake's two-parent lookup.
            // The separate sensor follows cloth resizing without moving that component.
            sail.windcenter.SetParent(rig.MastFrame, false);
            sail.windcenter.name = "FishermansStaysail audio";
            sail.windcenter = new GameObject(name: "FishermansStaysail wind center").transform;
            sail.windcenter.SetParent(parent: scaleRoot, worldPositionStays: false);
            rig.windCenter = data.Center;
            rig.windRotation = data.WindRotation;
            rig.UpdateWindCenter();
            connections.colChecker.transform.SetParent(scaleRoot, false);
            ConfigureCollision(connections.colChecker, data.Corners);
            foreach (var visual in scaleRoot.GetComponentsInChildren<MeshRenderer>(true))
                visual.enabled = false;
            var shadow = sail.GetComponentInChildren<SailShadowCol>(true);
            if (shadow)
            {
                // SailShadowCol.Awake resolves its Sail exactly two parents up.
                // Keep that contract despite the added mast-pivot frame.
                shadow.transform.SetParent(rig.MastFrame, false);
                rig.Shadow = shadow.transform;
                shadow.transform.localPosition = Vector3.zero;
                shadow.transform.localRotation = Quaternion.identity;
                shadow.transform.localScale = scaleRoot.localScale;
                shadow.GetComponent<MeshFilter>().sharedMesh = shadowMesh;
                var box = shadow.GetComponent<BoxCollider>();
                if (box)
                {
                    var bounds = FishermansStaysailShadowGeometry.ColliderBounds(
                        clothBounds: mesh.bounds
                    );
                    box.center = bounds.center;
                    box.size = bounds.size;
                }
            }
        }

        private static void ConfigureCollision(ShipyardSailColChecker checker, Vector3[] corners)
        {
            checker.colAngleMin = checker.startMinAngle;
            checker.colAngleMax = checker.startMaxAngle;
            // Use narrow inscribed strips rather than the old triangular clew box.
            // Keep the checker outside the animated bones: it measures the fully set sail.
            var root = checker.transform;
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = Vector3.one;
            var old = checker.GetComponentsInChildren<BoxCollider>(true);
            if (old.Length != 1 || old[0].transform.parent != root)
                throw new InvalidOperationException("Unexpected brig jib collision hierarchy.");
            for (int i = 0; i < FishermansStaysailGeometry.Columns; i++)
            {
                var box =
                    i == 0
                        ? old[0]
                        : new GameObject(
                            "FishermansStaysail collision strip " + i
                        ).AddComponent<BoxCollider>();
                box.transform.SetParent(root, false);
                box.transform.localPosition = Vector3.zero;
                box.transform.localRotation = Quaternion.identity;
                box.transform.localScale = Vector3.one;
                box.enabled = FishermansStaysailInstallationGeometry.CollisionStrip(
                    corners,
                    i,
                    0,
                    out var center,
                    out var size
                );
                box.center = center;
                box.size = size;
                box.isTrigger = true;
                var visual = box.GetComponent<MeshRenderer>();
                if (visual)
                    visual.enabled = false;
            }
        }

        internal bool RefreshFrame()
        {
            using (
                PerformanceProfile.Measure(
                    target: ProfileTarget.Frame,
                    family: ProfileFamily.Staysail
                )
            )
            {
                if (
                    !Sail
                    || !MastFrame
                    || Bones == null
                    || Bones.Length != FishermansStaysailGeometry.BoneCount
                )
                {
                    InvalidateSheetSpan();
                    return false;
                }
                var mount = Sail.transform.parent
                    ? Sail.transform.parent.GetComponent<Mast>()
                    : null;
                if (mount != lastMount)
                {
                    InvalidateSheetSpan();
                    bool wasBound = boundToMast;
                    lastMount = mount;
                    fixedHead = default;
                    rigging = mount ? FishermansStaysailRigging.For(Sail) : null;
                    if (wasBound && !rigging)
                    {
                        MastFrame.localPosition = Vector3.zero;
                        MastFrame.localRotation = Quaternion.identity;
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
                    InvalidateSheetSpan();
                    return false;
                }

                if (!cutInitialized)
                    InitializeCut(rigging.HeadSlope);
                rigging.ForeSailFrame(out var forePoint, out var foreAxis);
                var scaleRoot = Sail.cloth.transform.parent;
                // Preserve the native saved installation coordinate. Offset the
                // model so its whole luff sits on the physical forward mast even
                // when the sail is narrower than the distance between the masts.
                var origin = new Vector3(0, 0, Sail.GetCurrentInstallHeight() - mount.mastHeight);
                var nextPivot = mount.transform.InverseTransformPoint(forePoint) - origin;
                var nextAxis = mount.transform.InverseTransformDirection(foreAxis).normalized;
                var aftDirection = mount.transform.InverseTransformDirection(
                    Vector3.ProjectOnPlane(rigging.AftReference - forePoint, foreAxis).normalized
                );
                var alignment =
                    Quaternion.LookRotation(aftDirection, Vector3.Cross(aftDirection, nextAxis))
                    * Quaternion.Inverse(scaleRoot.localRotation);
                MastFrame.localRotation = alignment;
                MastFrame.localPosition = FishermansStaysailFrameGeometry.ModelOffset(
                    nextPivot,
                    alignment
                        * (
                            scaleRoot.localPosition
                            + scaleRoot.localRotation
                                * Vector3.Scale(Corners[0], scaleRoot.localScale)
                        )
                );
                bool changed =
                    bindingDirty
                    || !boundToMast
                    || FishermansStaysailFrameGeometry.PositionChanged(nextPivot, pivot)
                    || FishermansStaysailFrameGeometry.PositionChanged(nextAxis, pivotAxis)
                    || FishermansStaysailFrameGeometry.PositionChanged(
                        lastScale,
                        scaleRoot.localScale
                    )
                    || FishermansStaysailFrameGeometry.PositionChanged(
                        lastFramePosition,
                        MastFrame.localPosition
                    )
                    || Quaternion.Angle(lastFrameRotation, MastFrame.localRotation) > 0.05f;
                if (changed)
                {
                    var body = Sail.GetComponent<Rigidbody>();
                    var hinge = Sail.GetComponent<HingeJoint>();
                    if (!boundToMast || GameState.currentShipyard)
                        body.rotation = mount.transform.rotation;
                    body.position = forePoint - body.rotation * nextPivot;
                    RefreshCollisionStrips();
                    UpdateWindCenter();
                    // The gathered panel stays within its deployed vertical bounds.
                    var clothRenderer = Sail.cloth.GetComponent<SkinnedMeshRenderer>();
                    var bounds = clothRenderer.sharedMesh.bounds;
                    bounds.Expand(
                        new Vector3(
                            -Corners[0].z * 0.3f,
                            -Corners[0].z * 2.5f,
                            -Corners[0].z * 0.4f
                        )
                    );
                    clothRenderer.localBounds = bounds;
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
                    lastFramePosition = MastFrame.localPosition;
                    lastFrameRotation = MastFrame.localRotation;
                    var neutralWidth = mount.transform.TransformVector(
                        MastFrame.localRotation
                            * (
                                scaleRoot.localRotation
                                * Vector3.Scale(
                                    new Vector3(0f, 0f, -Corners[0].z),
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
        }

        // This runs once per installed/preview instance, before authored playback.
        // Each shared inactive prefab retains its mark's nominal cut.
        private void InitializeCut(float slope)
        {
            Sail.cloth.enabled = false;
            var data = GetComponent<FishermansStaysailShape>().Create(-Corners[0].z, slope);
            Corners = data.Corners;
            windCenter = data.Center;
            windRotation = data.WindRotation;
            var renderer = Sail.cloth.GetComponent<SkinnedMeshRenderer>();
            instanceMesh = UnityEngine.Object.Instantiate(renderer.sharedMesh);
            instanceMesh.name =
                GetComponent<FishermansStaysailShape>().ObjectPrefix + " fitted cloth";
            instanceMesh.vertices = data.Vertices;
            instanceMesh.uv = data.UV;
            for (int i = 0; i < Bones.Length; i++)
                Bones[i].localPosition = data.BonePositions[i];
            animation = new FishermansStaysailAnimation(
                data: GetComponent<FishermansStaysailShape>().CreateAnimation(),
                width: -Corners[0].z,
                headSlope: slope
            );
            animatedVertices = new Vector3[data.Vertices.Length];
            flutter = new FishermansStaysailFlutter(width: -Corners[0].z);
            flutterPhase = (GetInstanceID() & 0xffff) * 0.01f;
            animatedChecker = Sail.GetComponent<SailConnections>().colChecker;
            animatedRenderer = renderer;
            instanceMesh.MarkDynamic();
            instanceMesh.RecalculateNormals();
            instanceMesh.RecalculateTangents();
            instanceMesh.RecalculateBounds();
            renderer.sharedMesh = instanceMesh;
            Sail.cloth.coefficients = data.Constraints;
            if (Shadow)
            {
                var filter = Shadow.GetComponent<MeshFilter>();
                instanceShadow = UnityEngine.Object.Instantiate(filter.sharedMesh);
                instanceShadow.vertices = FishermansStaysailShadowGeometry.Samples(
                    vertices: data.Vertices
                );
                instanceShadow.RecalculateBounds();
                filter.sharedMesh = instanceShadow;
                var box = Shadow.GetComponent<BoxCollider>();
                var bounds = FishermansStaysailShadowGeometry.ColliderBounds(
                    clothBounds: instanceMesh.bounds
                );
                box.center = bounds.center;
                box.size = bounds.size;
            }
            cutInitialized = true;
            Sail.SetSailArea();
        }

        private void OnDestroy()
        {
            if (instanceMesh)
                UnityEngine.Object.Destroy(instanceMesh);
            if (instanceShadow)
                UnityEngine.Object.Destroy(instanceShadow);
        }

        private void RefreshCollisionStrips()
        {
            // Cloth attaches to the supporting mast's axis. Its contact with the
            // mast and the roots of its fittings is intentional, not obstruction.
            var mastCollider = rigging.Pair.Fore.GetComponent<CapsuleCollider>();
            var mastScale = mastCollider.transform.lossyScale;
            float radius =
                mastCollider.radius
                * Mathf.Max(
                    mastCollider.direction == 0 ? mastScale.y : mastScale.x,
                    mastCollider.direction == 2 ? mastScale.y : mastScale.z
                );
            float widthScale = Sail.cloth.transform.TransformVector(Vector3.forward).magnitude;
            float clearance = (radius + 0.02f) / Mathf.Max(0.0001f, widthScale);
            var boxes = Sail.GetComponent<SailConnections>()
                .colChecker.GetComponentsInChildren<BoxCollider>(true);
            for (int i = 0; i < boxes.Length; i++)
            {
                boxes[i].enabled = FishermansStaysailInstallationGeometry.CollisionStrip(
                    Corners,
                    i,
                    clearance,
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
        )
        {
            neutralRotation = Quaternion.identity;
            var walk = lastMount.walkColMast;
            if (!walk || checker.parent != walk)
                return false;
            var scaleRoot = Sail.cloth.transform.parent;
            var rotation = Quaternion.AngleAxis(angle, pivotAxis);
            var origin = new Vector3(0, 0, Sail.GetCurrentInstallHeight() - lastMount.mastHeight);
            var modelOffset =
                MastFrame.localPosition + MastFrame.localRotation * scaleRoot.localPosition;
            var position =
                origin
                + FishermansStaysailFrameGeometry.RotateAroundMast(
                    modelOffset,
                    pivot,
                    pivotAxis,
                    angle
                );
            neutralRotation = MastFrame.localRotation * scaleRoot.localRotation;
            checker.SetPositionAndRotation(
                walk.TransformPoint(position),
                walk.rotation * rotation * neutralRotation
            );
            checker.localScale = scaleRoot.localScale;
            return true;
        }

        // The resize hierarchy supplies scaling and live hinge rotation.
        private void UpdateWindCenter()
        {
            Sail.windcenter.localPosition = windCenter;
            Sail.windcenter.localRotation = windRotation;
        }

        internal bool TrySheetAngle(out float angle)
        {
            angle = 0;
            if (!boundToMast || !lastMount || rigging?.Pair == null || !cutInitialized)
                return false;
            if (FishermansStaysailGeometry.IsFurled(unroll: Sail.currentUnroll))
                return true;
            angle = Mathf.Abs(
                FishermansStaysailTravel.SignedAngle(
                    rigging.AftReference - rigging.ForePoint,
                    Bones[3].position - Bones[2].position,
                    rigging.ForeAxis
                )
            );
            return true;
        }

        private void PoseAnimation(bool supported)
        {
            float angle = 0;
            if (supported)
            {
                angle = FishermansStaysailTravel.SignedAngle(
                    neutral: rigging.AftReference - rigging.ForePoint,
                    current: Sail.cloth.transform.forward,
                    mastAxis: rigging.ForeAxis
                );
                fixedHead.Update(
                    wind: Sail.apparentWind,
                    mastAxis: rigging.ForeAxis,
                    aftDirection: rigging.AftReference - rigging.ForePoint,
                    seconds: Time.deltaTime
                );
            }
            float ease = FishermansStaysailAnimation.SheetEase(
                angle: angle,
                minimum: animatedChecker.colAngleMin,
                maximum: animatedChecker.colAngleMax
            );
            // Source +Y depth points opposite positive mast-axis rotation.
            float side = supported ? -fixedHead.Side : 1;
            animation.Pose(deployment: Sail.currentUnroll, ease: ease, side: side);
            var clothTransform = Sail.cloth.transform;
            // Sheet travel is already baked into these poses. Cancel the native
            // hinge rotation once for both the rendered panel and its rope leaves.
            var toLocal = Matrix4x4.identity;
            if (supported)
            {
                var scaleRoot = clothTransform.parent;
                var origin = new Vector3(
                    0,
                    0,
                    Sail.GetCurrentInstallHeight() - lastMount.mastHeight
                );
                toLocal =
                    clothTransform.worldToLocalMatrix
                    * lastMount.transform.localToWorldMatrix
                    * Matrix4x4.TRS(
                        pos: origin + MastFrame.localPosition,
                        q: MastFrame.localRotation,
                        s: Vector3.one
                    )
                    * Matrix4x4.TRS(
                        pos: scaleRoot.localPosition,
                        q: scaleRoot.localRotation,
                        s: scaleRoot.localScale
                    );
            }
            // Keep physical attachments on the authored surface, independently of visual motion.
            var corners = animation.CornerIndices;
            for (int i = 0; i < corners.Length; i++)
                Bones[i].localPosition = toLocal.MultiplyPoint3x4(animation.Vertices[corners[i]]);
            var waves = UpdateFlutter(supported: supported);
            for (int i = 0; i < animatedVertices.Length; i++)
                animatedVertices[i] = toLocal.MultiplyPoint3x4(
                    flutter.VisualVertex(authored: animation.Vertices[i], index: i, waves: waves)
                );
            instanceMesh.vertices = animatedVertices;
            instanceMesh.RecalculateNormals();
            instanceMesh.RecalculateBounds();
            animatedRenderer.localBounds = instanceMesh.bounds;
            HalyardAttachment.localPosition = Vector3.zero;
            SheetAttachment.localPosition = Vector3.zero;
            if (supported && FishermansStaysailGeometry.IsFurled(unroll: Sail.currentUnroll))
            {
                var aft = FishermansStaysailFrameGeometry.FurledAftPoint(
                    fore: rigging.ForePoint,
                    aft: rigging.AftPoint,
                    mastAxis: rigging.ForeAxis,
                    width: clothTransform.TransformVector(Vector3.forward * -Corners[0].z).magnitude
                );
                HalyardAttachment.position = aft;
                SheetAttachment.position = aft;
            }
            if (supported)
                rigging.UpdateHalyard(HalyardAttachment);
        }

        private Vector4 UpdateFlutter(bool supported)
        {
            bool active = SailFlutter.CanAnimate(
                sailing: supported && GameState.playing && !GameState.currentShipyard,
                preview: false,
                loading: GameState.currentlyLoading,
                updatingOrder: GameState.shipyardUpdatingOrder,
                sunk: Sail.damage && Sail.damage.sunk
            );
            if (!active)
                flutterStrength = 0;
            else if (Time.deltaTime > 0)
            {
                float target = SailFlutter.Strength(
                    capturedWind: Sail.GetCapturedWindFraction(),
                    windSpeed: Sail.apparentWind.magnitude,
                    shadow: Sail.GetCurrentShadowMult()
                );
                flutterStrength = SailFlutter.SmoothStrength(
                    current: flutterStrength,
                    target: target,
                    deltaTime: Time.deltaTime
                );
                flutterTime += Time.deltaTime;
            }
            float deployment = FishermansStaysailFlutter.Deployment(unroll: Sail.currentUnroll);
            flutterAudio.SetFlutter(
                strength: flutterStrength,
                deployment: deployment,
                supported: supported
            );
            return SailFlutter.Waves(
                time: flutterTime,
                phase: flutterPhase,
                strength: flutterStrength * deployment
            );
        }

        private void LateUpdate()
        {
            using (
                PerformanceProfile.Measure(
                    target: ProfileTarget.Rig,
                    family: ProfileFamily.Staysail
                )
            )
            {
                if (!Sail || Bones == null || Bones.Length != FishermansStaysailGeometry.BoneCount)
                {
                    if (flutterAudio)
                        flutterAudio.Silence();
                    return;
                }
                bool supported = RefreshFrame();
                if (Shadow)
                {
                    var scale = Sail.cloth.transform.parent;
                    Shadow.localPosition = scale.localPosition;
                    Shadow.localRotation = scale.localRotation;
                    Shadow.localScale = scale.localScale;
                }
                using (PerformanceProfile.Measure(target: ProfileTarget.Shape))
                {
                    if (!cutInitialized)
                    {
                        flutterAudio.Silence();
                        return;
                    }
                    PoseAnimation(supported: supported);
                }

                Sail.cloth.enabled = false;
                bool visible = supported && !GameState.currentlyLoading;
                bool furled = FishermansStaysailGeometry.IsFurled(unroll: Sail.currentUnroll);
                animatedRenderer.enabled = visible && !furled;
                Reefing.DrawBundle(
                    foreHead: supported ? rigging.ForePoint : Bones[0].position,
                    aftHead: HalyardAttachment.position,
                    mastAxis: supported ? rigging.ForeAxis : Sail.cloth.transform.right,
                    scale: Sail.cloth.transform.parent.localScale.x,
                    material: animatedRenderer.sharedMaterial,
                    visible: visible && furled
                );
            }
        }
    }
}
