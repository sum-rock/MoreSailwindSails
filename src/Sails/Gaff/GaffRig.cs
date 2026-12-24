// Fits the sail in a neutral mast frame while allowing the native hinge to drive sailing motion.
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Utils.Profiling;
using UnityEngine;
using Struck = MoreSailwindSails.Sails.Gaff.Bakes.GaffStruckBakedAsset;

namespace MoreSailwindSails.Sails.Gaff
{
    [DefaultExecutionOrder(100)]
    internal sealed class GaffRig : MonoBehaviour
    {
        [SerializeField]
        internal Sail Sail;

        [SerializeField]
        internal SailFlutterAudio FlutterAudio;

        [SerializeField]
        internal Transform ScaleRoot;

        [SerializeField]
        internal Transform Frame;

        [SerializeField]
        internal Transform AssemblyRoot;

        [SerializeField]
        internal Transform GaffSpar;

        [SerializeField]
        internal Transform StruckGaffSpar;

        [SerializeField]
        internal Transform BoomJaws;

        [SerializeField]
        internal Transform GaffJaws;

        [SerializeField]
        internal Transform StruckGaffJaws;

        [SerializeField]
        internal MeshRenderer StruckRenderer;

        [SerializeField]
        internal Transform Boom;

        [SerializeField]
        internal Transform RingtailRoot;

        [SerializeField]
        internal Transform RingtailBoom;

        [SerializeField]
        internal Transform RingtailLashings;

        [SerializeField]
        internal Transform RingtailClub;

        [SerializeField]
        internal Transform RingtailClubTies;

        [SerializeField]
        internal int StruckClothMaterialIndex;
        internal bool IsStruck => Sail.currentUnroll <= 0.001f;

        [SerializeField]
        internal Transform HalyardRoute;

        [SerializeField]
        internal Transform HalyardTie;

        [SerializeField]
        internal Transform SheetLineAttachment;

        [SerializeField]
        internal MeshRenderer ColorReference;

        [SerializeField]
        internal Material TemplateMaterial;

        [SerializeField]
        internal BoxCollider CollisionBox;

        [SerializeField]
        internal float DefaultScale;

        [SerializeField]
        internal float AuthoredLuff;

        [SerializeField]
        internal float AuthoredArea;
        private float fittedScale;
        private float MastScale => fittedScale > 0 ? fittedScale : DefaultScale;
        private float BaseScale => MastScale * GaffFittingGeometry.NominalScale;
        internal float BaseLuff => AuthoredLuff * BaseScale;
        internal float BaseArea => AuthoredArea * BaseScale * BaseScale;
        internal GaffAssetData Data;
        internal float BaseRise => GaffFittingGeometry.TopsailRise(data: Data, scale: BaseScale);
        internal float TopsailRise => BaseRise * ScaleRoot.localScale.y;
        private Rigidbody body;
        private HingeJoint hinge;
        private GaffRopes ropes;
        private Transform lastParent;
        private Mast mast;
        private Rigidbody mastBody;
        private Collider mastCollider;
        private MeshFilter mastFilter;
        private Mesh mastMesh;
        private Vector3[] mastVertices;
        private int[] mastTriangles;
        private SkinnedMeshRenderer clothRenderer;
        private ShipyardSailColChecker checker;
        private GaffCloth clothMotion;
        internal GaffClothGeometry ClothGeometry => clothMotion?.Geometry;
        private bool dirty = true;
        private bool warnedRadius;
        private Vector3 lastScale;
        private float lastRadius;
        private float lastInstallHeight;
        private Vector3 neutralPosition;
        private Matrix4x4 neutralWorld;
        private Matrix4x4 sailFrame;
        private int sensorVertexCount;
        private bool fitted;
        private int fittedFrame;

        internal Mast Mast => mast;
        internal BoatRefs Boat { get; private set; }
        internal bool SailingReady { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            hinge = GetComponent<HingeJoint>();
            var connections = Sail.GetComponent<SailConnections>();
            Data = GaffPrefab.GetAsset(prefabIndex: Sail.prefabIndex);
            ropes = new GaffRopes(rig: this, connections: connections);
            checker = connections.colChecker;
            clothRenderer = Sail.cloth.GetComponent<SkinnedMeshRenderer>();
            clothMotion = new GaffCloth(rig: this, renderer: clothRenderer);
        }

        private void OnEnable()
        {
            SailingReady = false;
            dirty = true;
            Refresh();
        }

        private void OnDisable()
        {
            if (FlutterAudio)
                FlutterAudio.Silence();
            SailingReady = false;
        }

        private void LateUpdate()
        {
            using (
                var profile = PerformanceProfile.Measure(
                    target: ProfileTarget.Rig,
                    family: ProfileFamily.Unspecified
                )
            )
            {
                Refresh();
                clothMotion.Refresh();
                UpdateWindCenter();
                clothMotion.Render();
                ropes.Draw();
            }
        }

        internal bool PrepareSailing()
        {
            using (
                var profile = PerformanceProfile.Measure(
                    target: ProfileTarget.Rig,
                    family: ProfileFamily.Unspecified
                )
            )
            {
                SailingReady = false;
                Refresh();
                UpdateBodyMotion();
                clothMotion.Refresh();
                UpdateWindCenter();
                // A closed sail must stop wind torque as well as propulsion, without resetting azimuth.
                if (Sail.IsInstalled() && Sail.currentUnroll <= 0.001f)
                {
                    GaffPhysics.Clear(sail: Sail);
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
                    && GaffFittingGeometry.Finite(value: Sail.minAngle)
                    && GaffFittingGeometry.Finite(value: Sail.maxAngle)
                    && Sail.minAngle < Sail.maxAngle;
                if (!ready)
                {
                    GaffPhysics.Clear(sail: Sail);
                    return false;
                }
                SailingReady = true;
                return true;
            }
        }

        // Native power applies currentUnroll later; use the projected area of the visible cloth.
        internal float ReefPowerMultiplier =>
            Data != null && Data.HasTopsail && clothMotion?.Geometry != null
                ? (
                    Sail.currentUnroll > 0.0001f
                        ? clothMotion.Geometry.AreaFraction / Sail.currentUnroll
                        : 0
                )
                : 1;

        // Each visible panel range has a fixed sensor pose. Refit only on a
        // change of sail plan or when fitting invalidates the previous range.
        private void UpdateWindCenter()
        {
            if (!fitted || sensorVertexCount == ClothGeometry.VisibleVertexCount)
                return;
            var center = GaffSailingGeometry.FitWindCenter(
                authored: ClothGeometry.WindCenter,
                sail: sailFrame,
                resizeScale: lastScale
            );
            Sail.windcenter.localPosition = center.Position;
            Sail.windcenter.localRotation = center.Rotation;
            sensorVertexCount = ClothGeometry.VisibleVertexCount;
        }

        private void UpdateBodyMotion()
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

        private void ResetToNeutral()
        {
            if (mast)
            {
                transform.localPosition = neutralPosition;
                transform.localRotation = Quaternion.identity;
            }
        }

        internal void Refresh()
        {
            if (!Sail || !Frame || !ScaleRoot || !isActiveAndEnabled)
                return;
            if (transform.parent != lastParent)
            {
                lastParent = transform.parent;
                fittedScale = 0;
                mast = lastParent ? lastParent.GetComponent<Mast>() : null;
                mastBody = mast ? mast.shipRigidbody : null;
                Boat = mast ? mast.GetComponentInParent<BoatRefs>() : null;
                fitted = false;
                mastFilter = mast ? mast.GetComponent<MeshFilter>() : null;
                mastCollider = mast ? mast.GetComponent<Collider>() : null;
                if (mast && !mastCollider && mast.mastCols != null)
                    foreach (var capsule in mast.mastCols)
                        if (capsule)
                        {
                            mastCollider = capsule;
                            break;
                        }
                dirty = true;
                warnedRadius = false;
            }
            if (!mast || Data == null)
                return;
            var mesh = mastFilter ? mastFilter.sharedMesh : null;
            if (mesh != mastMesh)
            {
                mastMesh = mesh;
                mastVertices = mesh && mesh.isReadable ? mesh.vertices : null;
                mastTriangles = mesh && mesh.isReadable ? mesh.triangles : null;
                dirty = true;
            }
            if (mast.shipRigidbody != mastBody)
            {
                mastBody = mast.shipRigidbody;
                Boat = mast.GetComponentInParent<BoatRefs>();
                dirty = true;
            }
            if (hinge.connectedBody != Sail.shipRigidbody)
                dirty = true;
            float installHeight = Sail.GetCurrentInstallHeight();
            if (installHeight != lastInstallHeight)
                dirty = true;
            lastInstallHeight = installHeight;
            var nextPosition = new Vector3(x: 0, y: 0, z: installHeight - mast.mastHeight);
            if (nextPosition != neutralPosition)
                dirty = true;
            neutralPosition = nextPosition;
            neutralWorld =
                mast.transform.localToWorldMatrix * Matrix4x4.Translate(vector: neutralPosition);
            MeasureMast(out var center, out var axis, out float radius);
            var boat = Boat ? Boat.transform : mast.transform.parent;
            var aft = boat
                ? Quaternion.Inverse(
                    rotation: RelativeMatrix(node: mast.transform, parent: boat).rotation
                ) * Vector3.back
                : Vector3.up;
            aft = Vector3.ProjectOnPlane(vector: aft, planeNormal: axis);
            if (aft.sqrMagnitude < 1e-6f)
                aft = Vector3.ProjectOnPlane(vector: Vector3.up, planeNormal: axis);
            if (aft.sqrMagnitude < 1e-6f)
                aft = Vector3.ProjectOnPlane(vector: Vector3.right, planeNormal: axis);
            var rotation = Quaternion.LookRotation(forward: -aft.normalized, upwards: axis);
            float height = GaffFittingGeometry.ClampScale(value: ScaleRoot.localScale.y);
            float width = GaffFittingGeometry.ClampScale(value: ScaleRoot.localScale.z);
            if (
                (Frame.localPosition - center).sqrMagnitude > 1e-10f
                || Quaternion.Angle(a: Frame.localRotation, b: rotation) > 0.01f
            )
                dirty = true;
            Frame.localPosition = center;
            Frame.localRotation = rotation;
            Frame.localScale = Vector3.one;
            // Cancel the serialized size-reference transform at the renderer. The fitted
            // assembly supplies the shared scale for the cloth and spars.
            var cloth = Sail.cloth.transform;
            cloth.localPosition = Vector3.zero;
            cloth.localRotation = Quaternion.identity;
            var referenceScale = ScaleRoot.localScale;
            cloth.localScale = new Vector3(
                x: 1 / referenceScale.x,
                y: 1 / referenceScale.y,
                z: 1 / referenceScale.z
            );
            Sail.cloth.enabled = false;
            if (
                !dirty
                && referenceScale.Equals(lastScale)
                && Mathf.Abs(f: radius - lastRadius) < 0.00001f
            )
                return;
            // A fitting change establishes a new hinge rest pose. Normal refreshes never
            // write the sail body's transform, so wind and sheets retain their live angle.
            ResetToNeutral();
            hinge.autoConfigureConnectedAnchor = false;
            hinge.anchor = center;
            hinge.axis = axis;
            hinge.useLimits = true;
            hinge.useSpring = hinge.useMotor = false;
            hinge.connectedBody = Sail.shipRigidbody;
            var pivot = neutralWorld.MultiplyPoint3x4(point: center);
            hinge.connectedAnchor = Sail.shipRigidbody
                ? Sail.shipRigidbody.transform.InverseTransformPoint(position: pivot)
                : pivot;
            body.centerOfMass = center;
            body.inertiaTensor = Vector3.one * body.mass;
            body.inertiaTensorRotation = Quaternion.identity;
            UpdateBodyMotion();
            fittedFrame = Time.frameCount;
            lastRadius = radius;
            float throat = GaffFittingGeometry.Corner(data: Data, index: Data.Throat).y;
            float verticalScale = GaffFittingGeometry.NominalScale * height;
            float boomOffset = (Data.BoomJaws.RestTransform.m13 - throat) * verticalScale;
            float gaffOffset = (Struck.Jaws.RestTransform.m13 - throat) * verticalScale;
            MeasureJawSeats(
                boomOffset: boomOffset,
                gaffOffset: gaffOffset,
                fallback: lastRadius,
                boomRadius: out radius,
                gaffRadius: out float gaffJawRadius
            );
            fittedScale = radius / GaffFittingGeometry.ReferenceRadius(data: Data);
            var pose = GaffFittingGeometry.Pose(
                data: Data,
                height: height,
                width: width,
                mastRadius: radius
            );
            AssemblyRoot.localPosition = pose.GetColumn(3);
            AssemblyRoot.localScale = pose.lossyScale;
            BoomJaws.localPosition = Vector3.up * (boomOffset * fittedScale);
            BoomJaws.localScale = GaffFittingGeometry.JawScale(data: Data, radius: radius);
            StruckGaffJaws.localPosition = Vector3.up * (gaffOffset * fittedScale);
            var upperScale = GaffFittingGeometry.JawScale(data: Data, radius: gaffJawRadius);
            StruckGaffJaws.localScale = GaffJaws.localScale = upperScale;
            FitSpar(
                node: Boom,
                spar: Data.Boom.RestTransform,
                jaws: BoomJaws,
                reach: Data.BoomJaws.RestTransform.m23 - Data.Boom.RestTransform.m23
            );
            FitSpar(
                node: StruckGaffSpar,
                spar: Struck.Shaft.RestTransform,
                jaws: StruckGaffJaws,
                reach: Struck.Jaws.RestTransform.m23 - Struck.Shaft.RestTransform.m23
            );
            sailFrame = Matrix4x4.TRS(pos: center, q: rotation, s: Vector3.one) * pose;
            sensorVertexCount = 0;
            // Mast taper and jaw seating can move the two supports independently.
            // Measure their offsets in assembly space before sampling the ringtail.
            var boomOffsetFromRest = Vector3.zero;
            var gaffOffsetFromRest = Vector3.zero;
            if (Data.HasRingtail)
            {
                boomOffsetFromRest =
                    Boom.localPosition - (Vector3)Data.Boom.RestTransform.GetColumn(3);
                RingtailLashings.localPosition = Boom.localPosition;
                PositionGaff(spar: Data.GaffSpar.RestTransform);
                var anchor = Data.ReefPoses[0].Ringtail.Value.HalyardStart;
                var localAnchor = Data.GaffSpar.RestTransform.inverse.MultiplyPoint3x4(
                    point: anchor
                );
                gaffOffsetFromRest =
                    RelativeMatrix(node: GaffSpar, parent: AssemblyRoot)
                        .MultiplyPoint3x4(point: localAnchor) - anchor;
            }
            clothMotion.Fit(
                rest: pose,
                boomOffset: boomOffsetFromRest,
                gaffOffset: gaffOffsetFromRest
            );
            RefreshCollision(pose: pose, boomOffset: boomOffsetFromRest);
            Sail.sailArea = BaseArea * height * width;
            lastScale = referenceScale;
            dirty = false;
            fitted = true;
            clothMotion.Refresh();
            // Shipyard previews need the fitted center before sailing physics is enabled.
            UpdateWindCenter();
        }

        private void FitSpar(Transform node, Matrix4x4 spar, Transform jaws, float reach)
        {
            float mastScale = jaws.localScale.z;
            node.localPosition = GaffFittingGeometry.SparPosition(
                spar: spar,
                assemblyOffset: AssemblyRoot.localPosition.z,
                assemblyWidth: AssemblyRoot.localScale.z,
                reach: reach * mastScale
            );
            node.localRotation = spar.rotation;
            node.localScale = GaffFittingGeometry.SparScale(
                spar: spar,
                mastScale: mastScale,
                baseScale: MastScale
            );
        }

        internal void PositionRingtail(GaffRingtailPose? pose)
        {
            if (!RingtailRoot)
                return;
            RingtailRoot.gameObject.SetActive(value: pose.HasValue);
            if (!pose.HasValue)
                return;
            var sample = pose.Value;
            RingtailClubTies.gameObject.SetActive(value: sample.ClubTiesVisible);
            SetLocalPose(node: RingtailClub, matrix: sample.ClubTransform);
            SetLocalPose(node: RingtailBoom, matrix: sample.BoomTransform);
        }

        internal static void SetLocalPose(Transform node, Matrix4x4 matrix)
        {
            node.localPosition = matrix.GetColumn(3);
            node.localRotation = matrix.rotation;
            node.localScale = matrix.lossyScale;
        }

        internal void PositionGaff(Matrix4x4 spar)
        {
            FitSpar(node: GaffSpar, spar: spar, jaws: GaffJaws, reach: Data.GaffJawReach);
            GaffJaws.localRotation = GaffSpar.localRotation;
            GaffJaws.localPosition = GaffFittingGeometry.GaffJawPosition(
                heelHeight: AssemblyRoot.localPosition.y
                    + GaffSpar.localPosition.y * AssemblyRoot.localScale.y,
                rotation: GaffSpar.localRotation,
                reach: Data.GaffJawReach * GaffJaws.localScale.z
            );
        }

        // Reuse a single probe for unreadable meshes, including replacement masts.
        private void MeasureJawSeats(
            float boomOffset,
            float gaffOffset,
            float fallback,
            out float boomRadius,
            out float gaffRadius
        )
        {
            boomRadius = gaffRadius = fallback;
            if (!mastMesh)
                return;
            var axis = Frame.localRotation * Vector3.up;
            var origin = neutralPosition + Frame.localPosition;
            float reference = GaffFittingGeometry.ReferenceRadius(data: Data);
            float reach = mastMesh.bounds.extents.magnitude + fallback;
            GameObject probe = null;
            MeshCollider surface = null;
            try
            {
                if (mastVertices == null)
                {
                    probe = new GameObject(name: "Gaff mast measurement");
                    surface = probe.AddComponent<MeshCollider>();
                    surface.sharedMesh = mastMesh;
                }
                boomRadius = GaffFittingGeometry.BoomRadius(
                    initial: reference * DefaultScale,
                    fallback: fallback,
                    heightPerRadius: boomOffset / reference,
                    sample: Sample
                );
                float upper = Sample(gaffOffset * boomRadius / reference);
                gaffRadius =
                    GaffFittingGeometry.Finite(value: upper) && upper > 0 ? upper : boomRadius;
            }
            finally
            {
                if (probe)
                {
                    probe.SetActive(value: false);
                    Destroy(obj: probe);
                }
            }

            float Sample(float height)
            {
                var center = origin + axis * height;
                return surface
                    ? SurfaceRadius(surface: surface, center: center, reach: reach)
                    : GaffFittingGeometry.MastRadius(
                        vertices: mastVertices,
                        triangles: mastTriangles,
                        matrix: Matrix4x4.identity,
                        center: center,
                        axis: axis
                    );
            }
        }

        private float SurfaceRadius(MeshCollider surface, Vector3 center, float reach)
        {
            float measured = 0;
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16;
                var direction =
                    Frame.localRotation
                    * new Vector3(x: Mathf.Cos(f: angle), y: 0, z: Mathf.Sin(f: angle));
                var ray = new Ray(origin: center + direction * reach, direction: -direction);
                if (surface.Raycast(ray: ray, hitInfo: out var hit, maxDistance: reach))
                    measured = Mathf.Max(a: measured, b: (hit.point - center).magnitude);
            }
            return measured;
        }

        private void MeasureMast(out Vector3 center, out Vector3 axis, out float radius)
        {
            axis = Vector3.forward;
            center = Vector3.zero;
            radius = 0;
            if (mastCollider)
            {
                var matrix =
                    Matrix4x4.Translate(vector: -neutralPosition)
                    * RelativeMatrix(node: mastCollider.transform, parent: mast.transform);
                var capsule = mastCollider as CapsuleCollider;
                var box = mastCollider as BoxCollider;
                if (capsule)
                {
                    var localAxis =
                        capsule.direction == 0 ? Vector3.right
                        : capsule.direction == 1 ? Vector3.up
                        : Vector3.forward;
                    axis = matrix.MultiplyVector(vector: localAxis).normalized;
                    var a = capsule.direction == 0 ? Vector3.up : Vector3.right;
                    var b = capsule.direction == 2 ? Vector3.up : Vector3.forward;
                    radius =
                        capsule.radius
                        * Mathf.Max(
                            a: matrix.MultiplyVector(vector: a).magnitude,
                            b: matrix.MultiplyVector(vector: b).magnitude
                        );
                    center = matrix.MultiplyPoint3x4(point: capsule.center);
                }
                else if (box)
                {
                    // Native mast transforms use local Z as their installation axis.
                    center = matrix.MultiplyPoint3x4(point: box.center);
                    radius =
                        Mathf.Max(
                            a: matrix.MultiplyVector(vector: Vector3.right * box.size.x).magnitude,
                            b: matrix.MultiplyVector(vector: Vector3.up * box.size.y).magnitude
                        ) / 2;
                }
            }
            if (!GaffFittingGeometry.Finite(value: radius) || radius <= 0)
            {
                radius = GaffFittingGeometry.ReferenceRadius(data: Data) * DefaultScale;
                if (!warnedRadius)
                {
                    Plugin.Log.LogWarning(
                        $"{Sail.sailName}: no usable mast collider on {mast.name}; using the authored mast radius."
                    );
                    warnedRadius = true;
                }
            }
            if (Vector3.Dot(lhs: axis, rhs: Vector3.forward) < 0)
                axis = -axis;
            // Closest point of the collider centerline to the native installation origin.
            center -= axis * Vector3.Dot(lhs: center, rhs: axis);
        }

        // Compose local transforms instead of cancelling world matrices. At sea, floating
        // point drift in that cancellation would repeatedly refit and stop a moving hinge.
        private static Matrix4x4 RelativeMatrix(Transform node, Transform parent)
        {
            var matrix = Matrix4x4.identity;
            var current = node;
            while (current && current != parent)
            {
                matrix =
                    Matrix4x4.TRS(
                        pos: current.localPosition,
                        q: current.localRotation,
                        s: current.localScale
                    ) * matrix;
                current = current.parent;
            }
            return current == parent ? matrix : parent.worldToLocalMatrix * node.localToWorldMatrix;
        }

        private void RefreshCollision(Matrix4x4 pose, Vector3 boomOffset)
        {
            // Only the fitted boom obstructs other installations.
            var bounds = GaffFittingGeometry.BoomBounds(
                boom: Data.Boom,
                assembly: pose,
                position: Boom.localPosition,
                localScale: Boom.localScale
            );
            if (Data.HasRingtail)
            {
                // Reserve the full extension even while the preview is reefed.
                var extension = Data.RingtailBoom;
                bounds.Encapsulate(
                    bounds: GaffFittingGeometry.BoomBounds(
                        boom: extension,
                        assembly: pose,
                        position: (Vector3)extension.RestTransform.GetColumn(3) + boomOffset,
                        localScale: extension.RestTransform.lossyScale
                    )
                );
            }
            var box = CollisionBox;
            box.enabled = true;
            box.transform.localPosition = Frame.localPosition + Frame.localRotation * bounds.center;
            box.transform.localRotation = Frame.localRotation * Boom.localRotation;
            box.center = Vector3.zero;
            box.size = bounds.size;
        }

        internal void PlacePreview(float requestedHeight, float mastHeight, float supportHeight)
        {
            GaffFittingGeometry.PlacePreview(
                requestedHeight: requestedHeight,
                mastHeight: mastHeight,
                supportHeight: supportHeight,
                luff: Sail.GetScaledHeight(),
                rise: TopsailRise,
                place: height =>
                {
                    Sail.ChangeInstallHeight(changeValue: height - Sail.GetCurrentInstallHeight());
                    Sail.UpdateInstallPosition();
                    return (Sail.GetScaledHeight(), TopsailRise);
                }
            );
        }

        internal void ChangeScale(float height, float width)
        {
            var old = ScaleRoot.localScale;
            float y = GaffFittingGeometry.ClampScale(value: old.y + height);
            float z = GaffFittingGeometry.ClampScale(value: old.z + width);
            ScaleRoot.localScale = new Vector3(x: y, y: y, z: z);
            dirty = true;
            Refresh();
            Sail.SetSailArea();
            if (GameState.currentShipyard && ShipyardUI.instance)
                ShipyardUI.instance.UpdateDescriptionText();
        }

        internal void SyncColor()
        {
            var renderer = Sail.cloth.GetComponent<SkinnedMeshRenderer>();
            var material = renderer.sharedMaterial;
            material.mainTexture = Texture2D.whiteTexture;
            var previous = ColorReference.sharedMaterial;
            if (previous && previous != material && previous != TemplateMaterial)
                Destroy(obj: previous);
            ColorReference.sharedMaterial = material;
            var materials = StruckRenderer.sharedMaterials;
            // Save loading recolors inactive clones before Awake initializes Data.
            materials[StruckClothMaterialIndex] = material;
            StruckRenderer.sharedMaterials = materials;
        }

        internal void PositionCollisionChecker(ShipyardSailColChecker target, float angle)
        {
            Refresh();
            if (!mast)
                return;
            var root = target.transform;
            var walk = mast.walkColMast;
            var axis = Frame.localRotation * Vector3.up;
            var travel = GaffSailingGeometry.PivotRotation(
                center: Frame.localPosition,
                axis: axis,
                degrees: angle
            );
            var position = neutralPosition + travel.MultiplyPoint3x4(point: Vector3.zero);
            var rotation = travel.rotation;
            if (walk && root.parent == walk)
            {
                root.position = walk.TransformPoint(position: position);
                root.rotation = walk.rotation * rotation;
            }
            else
            {
                root.position = mast.transform.TransformPoint(position: position);
                root.rotation = mast.transform.rotation * rotation;
            }
            root.localScale = Vector3.one;
        }

        private void OnDestroy()
        {
            clothMotion?.Release();
            if (checker && !checker.transform.IsChildOf(parent: transform))
                Destroy(obj: checker.gameObject);
            if (
                clothRenderer
                && clothRenderer.sharedMaterial
                && clothRenderer.sharedMaterial != TemplateMaterial
            )
                Destroy(obj: clothRenderer.sharedMaterial);
        }
    }
}
