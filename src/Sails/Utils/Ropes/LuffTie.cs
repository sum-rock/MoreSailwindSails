// Keeps a sliding mast loop in fitting-frame coordinates, independent of boat motion.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Ropes
{
    internal sealed class LuffTie
    {
        private const int Segments = 16;
        internal const int PointCount = Segments + 3;
        private static readonly Vector3[] circle = Circle();
        internal readonly Vector3[] Points = new Vector3[PointCount];
        private bool initialized;

        private static Vector3[] Circle()
        {
            // Circumscribe the mast so the straight segments clear its surface.
            var ring = new Vector3[Segments];
            float radius = 1 / Mathf.Cos(f: Mathf.PI / Segments);
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (2 * Mathf.PI / Segments);
                ring[i] = new Vector3(
                    x: Mathf.Sin(f: angle) * radius,
                    y: 0,
                    z: -Mathf.Cos(f: angle) * radius
                );
            }
            return ring;
        }

        internal bool Update(Vector3 corner)
        {
            if (initialized && Points[0].Equals(corner))
                return false;
            float radius = Mathf.Max(a: 0.01f, b: -corner.z);
            Points[0] = Points[PointCount - 1] = corner;
            for (int i = 0; i < Segments; i++)
            {
                Points[i + 1] = circle[i] * radius;
                Points[i + 1].y = corner.y;
            }
            Points[Segments + 1] = Points[1];
            initialized = true;
            return true;
        }

        // Only rigid motion preserves both world-space diameter and triangle winding.
        internal static bool IsRigid(Matrix4x4 motion)
        {
            Vector3 x = motion.GetColumn(0);
            Vector3 y = motion.GetColumn(1);
            Vector3 z = motion.GetColumn(2);
            return Mathf.Abs(x.sqrMagnitude - 1) < 1e-5f
                && Mathf.Abs(y.sqrMagnitude - 1) < 1e-5f
                && Mathf.Abs(Vector3.Dot(lhs: x, rhs: y)) < 1e-5f
                && (Vector3.Cross(lhs: x, rhs: y) - z).sqrMagnitude < 1e-10f;
        }
    }
}
