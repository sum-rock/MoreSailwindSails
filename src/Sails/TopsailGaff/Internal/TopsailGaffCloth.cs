// Prepares the physical pose separately from the once-per-frame visual cloth upload.
using HarmonyLib;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffCloth
    {
        private static readonly System.Func<Sail, Vector3, float> windAngle =
            AccessTools.MethodDelegate<System.Func<Sail, Vector3, float>>(
                AccessTools.Method(type: typeof(Sail), name: "GetWindAngle")
            );
        private readonly TopsailGaffRig rig;
        private readonly SkinnedMeshRenderer renderer;
        private readonly Mesh mesh;
        private readonly Transform[] reefBones;
        private readonly Vector3[] reefOffsets;
        private readonly Vector3[] localVertices;
        private readonly TopsailGaffRopes ropes;
        private readonly int[] mainTriangles;
        private readonly int[] mainTopTriangles;
        private int[] visibleTriangles;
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
        internal TopsailGaffClothGeometry Geometry { get; private set; }

        internal TopsailGaffCloth(
            TopsailGaffRig rig,
            SkinnedMeshRenderer renderer,
            TopsailGaffRopes ropes
        )
        {
            this.rig = rig;
            this.ropes = ropes;
            this.renderer = renderer;
            if (rig.ReefGear)
            {
                reefBones = rig.ReefGear.bones;
                reefOffsets = new Vector3[rig.Data.ReefAnchors.Length];
            }
            mesh = Object.Instantiate(original: renderer.sharedMesh);
            mesh.name = "Gaff instance cloth";
            mesh.MarkDynamic();
            renderer.sharedMesh = mesh;
            localVertices = new Vector3[mesh.vertexCount];
            visibleTriangles = rig.Data.Sail.SubmeshTriangles[0];
            if (rig.Data.HasTopsail)
                mainTriangles = Prefix(length: rig.Data.TopsailTriangleStart);
            if (rig.Data.HasRingtail)
                mainTopTriangles = Prefix(length: rig.Data.RingtailTriangleStart);

            int[] Prefix(int length)
            {
                var indices = new int[length];
                System.Array.Copy(visibleTriangles, indices, length);
                return indices;
            }
            phase = (rig.GetInstanceID() & 1023) * (2 * Mathf.PI / 1024);
        }

        internal void Fit(Matrix4x4 rest, Vector3 boomOffset, Vector3 gaffOffset)
        {
            inverseRestCloth = rest.inverse;
            Geometry = new TopsailGaffClothGeometry(
                data: rig.Data,
                rest: rest,
                boomOffset: boomOffset,
                gaffOffset: gaffOffset
            );
            lastSet = -1;
        }

        internal void Refresh()
        {
            if (Geometry == null)
                return;
            bool struck = rig.IsStruck;
            renderer.enabled = !struck;
            if (struck && rig.ReefGear)
                rig.ReefGear.enabled = false;
            rig.StruckGaffSpar.gameObject.SetActive(value: struck);
            rig.GaffSpar.gameObject.SetActive(value: !struck);
            rig.StruckRenderer.enabled = struck;
            rig.StowedHoops.gameObject.SetActive(value: struck);
            rig.GaffJaws.gameObject.SetActive(value: !struck);
            rig.StruckGaffJaws.gameObject.SetActive(value: struck);
            if (struck)
            {
                if (lastSet != 0)
                {
                    Geometry.Pose(deployment: 0);
                    ropes.DrawDetails(cloth: localVertices, geometry: Geometry);
                    lastSet = 0;
                }
                rig.PositionRingtail(pose: null);
                rig.HalyardRoute.position = rig.StruckGaffSpar.TransformPoint(
                    position: rig.Data.StruckHalyardRoute
                );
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
            rig.TopBlock.gameObject.SetActive(value: Geometry.TopsailVisible);
            rig.PositionRingtail(pose: Geometry.Ringtail);
            rig.PositionGaff(spar: Geometry.GaffSparPose(deployment: set));
            rig.HalyardRoute.position = rig.GaffSpar.TransformPoint(
                position: rig.Data.HalyardRoute
            );
            visualDirty = true;
        }

        internal void Render()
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
            bool active = SailFlutter.CanAnimate(
                sailing: rig.SailingReady && GameState.playing,
                preview: preview,
                loading: GameState.currentlyLoading,
                updatingOrder: GameState.shipyardUpdatingOrder,
                sunk: rig.Sail.damage && rig.Sail.damage.sunk
            );
            if (active)
            {
                float shadow = rig.Sail.GetCurrentShadowMult();
                float pressure = SailBillow.WindLoad(
                    wind: apparentWind,
                    normal: -rig.Frame.TransformVector(vector: Vector3.right).normalized
                );
                if (pressure != 0)
                    foldTarget = pressure < 0 ? -1 : 1;
                foldSide = SailBillow.FoldSide(
                    current: foldSide,
                    pressure: foldTarget,
                    deltaTime: Time.deltaTime
                );
                // Preview physics clears the native wind caches. Read the native angle
                // from the fitted sensor and visual wind without calculating propulsion.
                float target = SailFlutter.Strength(
                    capturedWind: preview
                        ? windAngle(rig.Sail, apparentWind) / 90 * shadow
                        : rig.Sail.GetCapturedWindFraction(),
                    windSpeed: preview ? apparentWind.magnitude : rig.Sail.apparentWind.magnitude,
                    shadow: shadow
                );
                flutterStrength = SailFlutter.SmoothStrength(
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
            var flutter = SailFlutter.Waves(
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
            for (int i = 0; i < Geometry.VisibleVertexCount; i++)
            {
                var point = Geometry.VisualVertex(index: i, flutter: flutter, foldSide: foldSide);
                localVertices[i] = inverseRestCloth.MultiplyPoint3x4(point: point);
                var renderedPoint = frameToRenderer.MultiplyPoint3x4(point: point);
                if (i == 0)
                    bounds = new Bounds(center: renderedPoint, size: Vector3.zero);
                else
                    bounds.Encapsulate(point: renderedPoint);
            }
            if (visibleTriangles.Length != Geometry.VisibleTriangleCount)
            {
                visibleTriangles =
                    !Geometry.TopsailVisible ? mainTriangles
                    : Geometry.Ringtail.HasValue ? rig.Data.Sail.SubmeshTriangles[0]
                    : mainTopTriangles ?? rig.Data.Sail.SubmeshTriangles[0];
                mesh.SetTriangles(triangles: visibleTriangles, submesh: 0);
            }
            ropes.DrawDetails(cloth: localVertices, geometry: Geometry);
            mesh.vertices = localVertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            UpdateBounds(bounds: bounds);
            if (rig.ReefGear)
                UpdateReefGear();
        }

        // Clones share a single immutable mesh. Only cloth-local displacements
        // drive the bones. The existing boom transform supplies the last bone.
        private void UpdateReefGear()
        {
            var data = rig.Data;
            bool moved = false;
            for (int i = 0; i < reefOffsets.Length; i++)
            {
                int anchor = data.ReefAnchors[i];
                var offset = localVertices[anchor] - data.Sail.Vertices[anchor];
                if (reefOffsets[i].Equals(offset))
                    continue;
                reefOffsets[i] = offset;
                reefBones[i].localPosition = offset;
                moved = true;
            }
            if (moved || !rig.ReefGear.enabled)
            {
                var bounds = mesh.bounds;
                bounds.Expand(amount: 1f);
                rig.ReefGear.localBounds = bounds;
                rig.ReefGear.enabled = true;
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
