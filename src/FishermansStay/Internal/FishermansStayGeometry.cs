using System;
using UnityEngine;

namespace MoreSailwindSails.FishermansStay
{
    internal static class FishermansStayGeometry
    {
        internal const int MountCapacity = 256;
        internal const float PreferredAngle = 70f;

        // Keep the native guide's radial position, moving only its mast-axis height.
        internal static Vector3 AlignGuideHeight(Vector3 guide, Vector3 head, Vector3 mastAxis) =>
            guide + mastAxis.normalized * Vector3.Dot(head - guide, mastAxis.normalized);

        internal static float Span(Vector3 aft, Vector3 fore)
        {
            float span = (aft - fore).magnitude;
            if (float.IsNaN(span) || float.IsInfinity(span) || span < 0.25f)
                throw new ArgumentException("Stay endpoints must be finite and on separate masts.");
            return span;
        }

        // The mount origin is aft. Map the donor's actual Z range to [-span, 0].
        internal static Vector3 RopeScale(float span, float length, Vector3 transverse)
        {
            if (!(length > 0) || float.IsInfinity(length))
                throw new ArgumentException("Donor stay has no usable length.");
            return new Vector3(transverse.x, transverse.y, span / length);
        }

        internal static Vector3 RopeOffset(Vector3 center, float maxZ, Vector3 scale) =>
            new Vector3(-center.x * scale.x, -center.y * scale.y, -maxZ * scale.z);

        // Scale every dimension together so each turn keeps its round cross-section.
        internal static Vector3 CollarScale(float radius, FishermansStayCollarFrame frame) =>
            Vector3.one * (radius / frame.InnerRadius);

        // Lowered masthead seats were measured with 5 cm of clearance above center.
        // Keep taller coils on the wood without moving the stay or the sail attachment.
        internal static Vector3 CollarCenter(
            Vector3 point,
            Vector3 offset,
            Vector3 axis,
            float halfHeight
        )
        {
            var center = point + offset;
            return Vector3.Dot(offset, axis) < 0
                ? center - axis * Math.Max(0, halfHeight - 0.05f)
                : center;
        }

        internal static Vector3 FrameUp(Vector3 donorUp, Vector3 donorRight, Vector3 forward)
        {
            var up = Vector3.ProjectOnPlane(donorUp, forward);
            // A steep donor can have its up axis nearly parallel to the new stay.
            if (up.sqrMagnitude < 0.001f)
                up = Vector3.Cross(forward, donorRight);
            return up.normalized;
        }

        // Validation only: endpoints are authored in stay configuration, never generated
        // from a runtime mast search. Accept physical masthead fallback angles.
        internal static bool OnSpar(
            Vector3 point,
            Vector3 center,
            int direction,
            float height,
            float radius
        )
        {
            var delta = point - center;
            float along =
                direction == 0 ? delta.x
                : direction == 1 ? delta.y
                : delta.z;
            float radial = delta.sqrMagnitude - along * along;
            return Math.Abs(along) <= height * 0.5f + 0.02f
                && radial <= (radius + 0.02f) * (radius + 0.02f);
        }
    }
}
