// Measures shaft colliders in the neutral installation frame.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal static class MastMeasurement
    {
        internal static Vector3 CapsuleAxis(CapsuleCollider collider) =>
            collider.direction == 0 ? Vector3.right
            : collider.direction == 1 ? Vector3.up
            : Vector3.forward;

        internal static float CapsuleRadius(CapsuleCollider collider, Matrix4x4 matrix)
        {
            var a = collider.direction == 0 ? Vector3.up : Vector3.right;
            var b = collider.direction == 2 ? Vector3.up : Vector3.forward;
            return collider.radius
                * Mathf.Max(
                    a: matrix.MultiplyVector(vector: a).magnitude,
                    b: matrix.MultiplyVector(vector: b).magnitude
                );
        }

        internal static Quaternion Rotation(Transform mast, Transform boat, Vector3 axis)
        {
            if (!boat)
                boat = mast.parent;
            var aft = boat
                ? Quaternion.Inverse(rotation: RelativeMatrix(node: mast, parent: boat).rotation)
                    * Vector3.back
                : Vector3.up;
            aft = Vector3.ProjectOnPlane(vector: aft, planeNormal: axis);
            if (aft.sqrMagnitude < 1e-6f)
                aft = Vector3.ProjectOnPlane(vector: Vector3.up, planeNormal: axis);
            if (aft.sqrMagnitude < 1e-6f)
                aft = Vector3.ProjectOnPlane(vector: Vector3.right, planeNormal: axis);
            return Quaternion.LookRotation(forward: -aft.normalized, upwards: axis);
        }

        internal static void Measure(
            Collider mastCollider,
            Transform mast,
            Vector3 neutralPosition,
            out Vector3 center,
            out Vector3 axis,
            out float radius
        )
        {
            axis = Vector3.forward;
            center = Vector3.zero;
            radius = 0;
            if (mastCollider)
            {
                var matrix =
                    Matrix4x4.Translate(vector: -neutralPosition)
                    * RelativeMatrix(node: mastCollider.transform, parent: mast);
                var capsule = mastCollider as CapsuleCollider;
                var box = mastCollider as BoxCollider;
                if (capsule)
                {
                    axis = matrix.MultiplyVector(vector: CapsuleAxis(collider: capsule)).normalized;
                    radius = CapsuleRadius(collider: capsule, matrix: matrix);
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
            if (Vector3.Dot(lhs: axis, rhs: Vector3.forward) < 0)
                axis = -axis;
            // Closest point of the collider centerline to the native installation origin.
            center -= axis * Vector3.Dot(lhs: center, rhs: axis);
        }

        // Compose local transforms instead of cancelling world matrices. At sea, floating
        // point drift in that cancellation would repeatedly refit and stop a moving hinge.
        internal static Matrix4x4 RelativeMatrix(Transform node, Transform parent)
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
    }
}
