using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Ropes
{
    // Switches between flat lines and tubes for live world routes and cached local details.
    // Meshes are allocated lazily per live instance, never shared through prefab cloning.
    internal sealed class RoutedRope : MonoBehaviour
    {
        [SerializeField]
        private LineRenderer Line;
        internal LocalRopeRoute Local { get; private set; }
        private Mesh mesh;
        private MeshRenderer tube;
        private Vector3[] points;
        private Vector3[] vertices;
        private Vector3[] normals;
        private static bool warnedMissingMaterial;
        private LuffTie tie;
        private Vector3[] worldPoints;
        private Matrix4x4 worldToAnchor,
            anchorToTube;
        private float cachedWidth;
        private bool posedTube;

        internal void DrawLuffTie(Transform anchor, Vector3 corner)
        {
            if (!anchor || !Line || !isActiveAndEnabled)
            {
                SetVisible(visible: false);
                return;
            }
            if (tie == null)
            {
                tie = new LuffTie();
                worldPoints = new Vector3[LuffTie.PointCount];
            }
            var toWorld = anchor.localToWorldMatrix;
            if (
                tie.Update(corner: corner)
                || !posedTube
                || !tube
                || !Settings.clothRopes
                || cachedWidth != Width
                || !LuffTie.IsRigid(motion: toWorld * worldToAnchor)
            )
            {
                // Flat lines need current world points every frame, including material retries.
                for (int i = 0; i < worldPoints.Length; i++)
                    worldPoints[i] = toWorld.MultiplyPoint3x4(point: tie.Points[i]);
                Line.SetPositions(positions: worldPoints);
                SetVisible(visible: true);
                if (!posedTube)
                    return;
                cachedWidth = Width;
                worldToAnchor = anchor.worldToLocalMatrix;
                anchorToTube = worldToAnchor * tube.transform.localToWorldMatrix;
                tube.enabled = false;
            }
            Graphics.DrawMesh(
                mesh: mesh,
                matrix: toWorld * anchorToTube,
                material: tube.sharedMaterial,
                layer: gameObject.layer,
                camera: null,
                submeshIndex: 0,
                properties: null,
                castShadows: tube.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows: tube.receiveShadows,
                useLightProbes: true
            );
        }

        internal float Width => Line.startWidth;

        internal static RoutedRope Attach(LineRenderer line)
        {
            var rope = line.gameObject.AddComponent<RoutedRope>();
            rope.Line = line;
            line.enabled = false;
            return rope;
        }

        // Local routes use the line's own material and a fixed topology in both modes.
        internal static RoutedRope AttachLocal(LineRenderer line)
        {
            line.useWorldSpace = false;
            var rope = Attach(line: line);
            rope.Local = new LocalRopeRoute(count: line.positionCount, closed: line.loop);
            return rope;
        }

        internal void RefreshLocal()
        {
            if (isActiveAndEnabled && Local.Refresh(useTubes: Settings.clothRopes, width: Width))
                SetVisible(visible: Local.Visible);
        }

        internal void SetPosition(int index, Vector3 position)
        {
            Line.SetPosition(index: index, position: position);
        }

        internal void SetPositions(Vector3[] positions)
        {
            Line.SetPositions(positions: positions);
        }

        internal void SetVisible(bool visible)
        {
            posedTube = false;
            if (Line)
                Line.enabled = false;
            if (tube)
                tube.enabled = false;
            if (!visible || !Line || !isActiveAndEnabled)
                return;
            if (!Settings.clothRopes || !EnsureTube())
            {
                if (Local != null)
                    Line.SetPositions(positions: Local.Points);
                Line.enabled = true;
                return;
            }

            if (Local != null && Local.TubeCurrent)
            {
                tube.enabled = true;
                return;
            }
            int count = Line.positionCount;
            if (count < 2)
                return;
            bool resize = points == null || points.Length != count;
            if (resize)
            {
                points = Local?.Points ?? new Vector3[count];
                vertices = new Vector3[count * RoutedRopeGeometry.Sides];
                normals = new Vector3[vertices.Length];
            }
            if (Local == null)
                Line.GetPositions(positions: points);
            if (
                !RoutedRopeGeometry.Pose(
                    points: points,
                    diameter: Width,
                    vertices: vertices,
                    normals: normals,
                    closed: Local?.Closed ?? false
                )
            )
                return;

            if (Local != null)
            {
                // Pose returns vertices relative to the first point. The parent supplies motion.
                tube.transform.localPosition = points[0];
            }
            else
            {
                // Compensate for the complete parent transform, including nonuniform sail scaling.
                // The line's coordinates and diameter are world-space, as in the native fallback.
                var worldToLocal = tube.transform.worldToLocalMatrix;
                var normalToLocal = tube.transform.localToWorldMatrix.transpose;
                var origin = points[0];
                for (int i = 0; i < vertices.Length; i++)
                {
                    vertices[i] = worldToLocal.MultiplyPoint3x4(point: origin + vertices[i]);
                    normals[i] = normalToLocal.MultiplyVector(vector: normals[i]).normalized;
                }
            }
            // A failed pose may already have resized the buffers. Decide topology from
            // the last uploaded mesh so a later successful retry still installs indices.
            bool topologyChanged = mesh.vertexCount != vertices.Length;
            if (topologyChanged)
                mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            if (topologyChanged)
                mesh.triangles = RoutedRopeGeometry.Triangles(
                    count: count,
                    closed: Local?.Closed ?? false
                );
            mesh.RecalculateBounds();
            if (Local != null)
                Local.TubeCurrent = true;
            tube.enabled = true;
            posedTube = true;
        }

        private bool EnsureTube()
        {
            if (tube)
                return true;
            Renderer renderer = Line;
            if (Local == null)
            {
                var directory = RefsDirectory.instance;
                var prefab = directory ? directory.clothRopePrefab : null;
                var native = prefab ? prefab.GetComponent<ClothRope>() : null;
                renderer = native ? native.skinned : null;
            }
            if (!renderer || !renderer.sharedMaterial)
            {
                Local?.Hide(); // Retry on the next refresh while the material is unavailable.
                if (!warnedMissingMaterial)
                {
                    warnedMissingMaterial = true;
                    Plugin.Log.LogWarning(
                        data: "Custom 3D rope material unavailable; retaining flat rope visuals and retrying."
                    );
                }
                return false;
            }
            var root = new GameObject(name: name + " 3D rope");
            root.layer = gameObject.layer;
            root.transform.SetParent(parent: transform, worldPositionStays: false);
            mesh = new Mesh { name = name + " rope surface" };
            mesh.MarkDynamic();
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            tube = root.AddComponent<MeshRenderer>();
            tube.sharedMaterial = renderer.sharedMaterial;
            tube.shadowCastingMode = renderer.shadowCastingMode;
            tube.receiveShadows = renderer.receiveShadows;
            tube.enabled = false;
            return true;
        }

        private void OnDisable()
        {
            Local?.Hide();
            SetVisible(visible: false);
        }

        private void OnDestroy()
        {
            if (mesh)
                Destroy(obj: mesh);
        }
    }
}
