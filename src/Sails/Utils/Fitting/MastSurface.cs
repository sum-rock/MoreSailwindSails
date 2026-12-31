// Samples visible shaft radii at fitted hardware heights, sharing one probe per refit.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal sealed class MastSurface
    {
        private Mesh mesh;
        private Vector3[] vertices;
        private int[] triangles;

        internal bool Update(Mesh source)
        {
            if (source == mesh)
                return false;
            mesh = source;
            vertices = mesh && mesh.isReadable ? mesh.vertices : null;
            triangles = mesh && mesh.isReadable ? mesh.triangles : null;
            return true;
        }

        internal T Measure<T>(
            Vector3 origin,
            Quaternion rotation,
            float fallback,
            System.Func<System.Func<float, float>, T> fit
        )
        {
            var axis = rotation * Vector3.up;
            float reach = mesh ? mesh.bounds.extents.magnitude + fallback : 0;
            MeshCollider surface = null;
            try
            {
                if (mesh && vertices == null)
                {
                    surface = new GameObject(name: "Mast measurement").AddComponent<MeshCollider>();
                    surface.sharedMesh = mesh;
                }
                return fit(Sample);
            }
            finally
            {
                if (surface)
                {
                    surface.gameObject.SetActive(value: false);
                    Object.Destroy(obj: surface.gameObject);
                }
            }

            float Sample(float height)
            {
                if (!mesh)
                    return fallback;
                var center = origin + axis * height;
                float radius = surface
                    ? SurfaceRadius(
                        surface: surface,
                        center: center,
                        reach: reach,
                        rotation: rotation
                    )
                    : MastFittingGeometry.MastRadius(
                        vertices: vertices,
                        triangles: triangles,
                        matrix: Matrix4x4.identity,
                        center: center,
                        axis: axis
                    );
                return MastFittingGeometry.Finite(value: radius) && radius > 0 ? radius : fallback;
            }
        }

        private static float SurfaceRadius(
            MeshCollider surface,
            Vector3 center,
            float reach,
            Quaternion rotation
        )
        {
            float measured = 0;
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16;
                var direction =
                    rotation * new Vector3(x: Mathf.Cos(f: angle), y: 0, z: Mathf.Sin(f: angle));
                var ray = new Ray(origin: center + direction * reach, direction: -direction);
                if (surface.Raycast(ray: ray, hitInfo: out var hit, maxDistance: reach))
                    measured = Mathf.Max(a: measured, b: (hit.point - center).magnitude);
            }
            return measured;
        }
    }
}
