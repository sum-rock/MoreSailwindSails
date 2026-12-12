// Prepares the physical pose separately from the once-per-frame visual cloth upload.
using HarmonyLib;
using MoreSailwindSails.Utils.Profiling;
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff
{
    internal sealed class GaffCloth
    {
        private static readonly System.Func<Sail, Vector3, float> windAngle =
            AccessTools.MethodDelegate<System.Func<Sail, Vector3, float>>(
                AccessTools.Method(type: typeof(Sail), name: "GetWindAngle")
            );
        private readonly GaffRig rig;
        private readonly SkinnedMeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly Vector3[] localVertices;
        private readonly int[] mainTriangles;
        private bool topsailVisible = true;
        private Matrix4x4 inverseRestCloth;
        private int windFrame = -1;
        private int renderFrame = -1;
        private readonly float phase;
        private double flutterTime;
        private float flutterStrength;
        private float foldSide = 1;
        private float lastFoldSide = 1;
        private float foldTarget = 1;
        private Vector4 lastFlutter;
        private bool visualDirty = true;
        private Vector3 apparentWind;
        private float lastSet = -1;
        internal GaffClothGeometry Geometry { get; private set; }

        internal GaffCloth(GaffRig rig, SkinnedMeshRenderer renderer)
        {
            this.rig = rig;
            this.renderer = renderer;
            mesh = Object.Instantiate(original: renderer.sharedMesh);
            mesh.name = "Gaff instance cloth";
            mesh.MarkDynamic();
            renderer.sharedMesh = mesh;
            localVertices = new Vector3[mesh.vertexCount];
            if (rig.Data.HasTopsail)
            {
                mainTriangles = new int[rig.Data.TopsailTriangleStart];
                System.Array.Copy(
                    rig.Data.Sail.SubmeshTriangles[0],
                    mainTriangles,
                    mainTriangles.Length
                );
            }
            phase = (rig.GetInstanceID() & 1023) * (2 * Mathf.PI / 1024);
        }

        internal void Fit(GaffPose rest)
        {
            inverseRestCloth = rest.Sail.inverse;
            Geometry = new GaffClothGeometry(data: rig.Data, rest: rest);
            lastSet = -1;
        }

        internal void Refresh()
        {
            using (
                var profile = PerformanceProfile.Measure(
                    target: ProfileTarget.Shape,
                    family: ProfileFamily.Unspecified
                )
            )
            {
                if (Geometry == null)
                    return;
                bool struck = rig.IsStruck;
                renderer.enabled = !struck;
                rig.BoomRenderer.enabled = !struck;
                rig.StruckRenderer.enabled = struck;
                rig.BoomJaws.gameObject.SetActive(value: !struck);
                rig.StruckJaws.gameObject.SetActive(value: struck);
                if (struck)
                {
                    if (rig.GaffSpar)
                        rig.GaffSpar.gameObject.SetActive(value: false);
                    Geometry.Pose(deployment: 0);
                    rig.HalyardRoute.position = rig.Struck.TransformPoint(
                        position: rig.Data.StruckHalyardRoute
                    );
                    rig.HalyardTie.position = rig.Struck.TransformPoint(
                        position: rig.Data.StruckHalyardTie
                    );
                    rig.SheetLineAttachment.position = rig.Struck.TransformPoint(
                        position: rig.Data.StruckSheetLineAttachment
                    );
                    lastSet = -1;
                    return;
                }
                float set = Mathf.Clamp01(value: rig.Sail.currentUnroll);
                if (windFrame != Time.frameCount)
                {
                    windFrame = Time.frameCount;
                    apparentWind =
                        Wind.currentWind
                        - (rig.Sail.shipRigidbody ? rig.Sail.shipRigidbody.velocity : Vector3.zero);
                }
                if (set == lastSet)
                    return;
                lastSet = set;
                Geometry.Pose(deployment: set);
                if (rig.GaffSpar)
                {
                    rig.GaffSpar.gameObject.SetActive(value: true);
                    var spar =
                        rig.Data.Sail.RestTransform.inverse
                        * Geometry.GaffSparPose(deployment: set);
                    rig.GaffSpar.localPosition = spar.GetColumn(3);
                    rig.GaffSpar.localRotation = spar.rotation;
                    rig.GaffSpar.localScale = spar.lossyScale;
                }
                rig.HalyardRoute.position = rig.GaffSpar.TransformPoint(
                    position: rig.Data.HalyardRoute
                );
                rig.Boom.localPosition = Geometry.Pivot;
                rig.Boom.localRotation = Geometry.Boom.rotation;
                rig.Boom.localScale = Geometry.Boom.lossyScale;
                rig.HalyardTie.localPosition = rig.Data.HalyardTie;
                rig.SheetLineAttachment.localPosition = rig.Data.SheetLineAttachment;
                visualDirty = true;
            }
        }

        internal void Render()
        {
            using (
                var profile = PerformanceProfile.Measure(
                    target: ProfileTarget.Shape,
                    family: ProfileFamily.Unspecified
                )
            )
            {
                if (Geometry == null || rig.IsStruck)
                {
                    rig.FlutterAudio.Silence();
                    return;
                }
                if (renderFrame == Time.frameCount)
                    return;
                renderFrame = Time.frameCount;
                if (Time.deltaTime <= 0 && !visualDirty)
                {
                    rig.FlutterAudio.Silence();
                    return;
                }
                bool preview = GameState.currentShipyard && rig.Mast && rig.Boat;
                bool active = GaffFlutter.CanAnimate(
                    sailing: rig.SailingReady && GameState.playing,
                    preview: preview,
                    loading: GameState.currentlyLoading,
                    updatingOrder: GameState.shipyardUpdatingOrder,
                    sunk: rig.Sail.damage && rig.Sail.damage.sunk
                );
                if (active)
                {
                    float shadow = rig.Sail.GetCurrentShadowMult();
                    float pressure = GaffClothGeometry.WindLoad(
                        wind: apparentWind,
                        normal: -rig.Frame.TransformVector(vector: Vector3.right).normalized
                    );
                    if (pressure != 0)
                        foldTarget = pressure < 0 ? -1 : 1;
                    foldSide = GaffFlutter.FoldSide(
                        current: foldSide,
                        pressure: foldTarget,
                        deltaTime: Time.deltaTime
                    );
                    // Preview physics clears the native wind caches. Read the native angle
                    // from the fitted sensor and visual wind without calculating propulsion.
                    float target = GaffFlutter.Strength(
                        capturedWind: preview
                            ? windAngle(rig.Sail, apparentWind) / 90 * shadow
                            : rig.Sail.GetCapturedWindFraction(),
                        windSpeed: preview
                            ? apparentWind.magnitude
                            : rig.Sail.apparentWind.magnitude,
                        shadow: shadow
                    );
                    flutterStrength = GaffFlutter.SmoothStrength(
                        current: flutterStrength,
                        target: target,
                        deltaTime: Time.deltaTime
                    );
                    flutterTime += Time.deltaTime;
                }
                else
                    flutterStrength = 0;
                rig.FlutterAudio.SetFlutter(
                    strength: flutterStrength,
                    deployment: lastSet,
                    supported: rig.SailingReady
                );
                var flutter = GaffFlutter.Waves(
                    time: flutterTime,
                    phase: phase,
                    strength: flutterStrength * lastSet
                );
                if (
                    !visualDirty
                    && foldSide == lastFoldSide
                    && flutter.x == lastFlutter.x
                    && flutter.y == lastFlutter.y
                    && flutter.z == lastFlutter.z
                    && flutter.w == lastFlutter.w
                )
                    return;
                visualDirty = false;
                lastFlutter = flutter;
                lastFoldSide = foldSide;
                var frameToRenderer =
                    renderer.transform.worldToLocalMatrix * rig.Frame.localToWorldMatrix;
                var bounds = new Bounds();
                for (int i = 0; i < localVertices.Length; i++)
                {
                    var point = Geometry.VisualVertex(
                        index: i,
                        flutter: flutter,
                        foldSide: foldSide
                    );
                    localVertices[i] = inverseRestCloth.MultiplyPoint3x4(point: point);
                    var renderedPoint = frameToRenderer.MultiplyPoint3x4(point: point);
                    if (i == 0)
                        bounds = new Bounds(center: renderedPoint, size: Vector3.zero);
                    else
                        bounds.Encapsulate(point: renderedPoint);
                }
                if (mainTriangles != null && topsailVisible != Geometry.TopsailVisible)
                {
                    topsailVisible = Geometry.TopsailVisible;
                    mesh.SetTriangles(
                        triangles: topsailVisible
                            ? rig.Data.Sail.SubmeshTriangles[0]
                            : mainTriangles,
                        submesh: 0
                    );
                }
                mesh.vertices = localVertices;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                UpdateBounds(bounds: bounds);
            }
        }

        private void UpdateBounds(Bounds bounds)
        {
            bounds.Expand(amount: 0.05f);
            renderer.localBounds = bounds;
        }

        internal void Release() => Object.Destroy(obj: mesh);
    }
}
