// Represents an active mast capsule in world coordinates during stay fitting.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Boats.Rigging
{
    internal readonly struct StayShaftGeometry
    {
        internal readonly Vector3 Bottom,
            Top;
        internal readonly float Radius;

        internal StayShaftGeometry(Vector3 bottom, Vector3 top, float radius)
        {
            Bottom = bottom;
            Top = top;
            Radius = radius;
        }

        internal bool Upright(Vector3 up)
        {
            // Sailwind can represent a bowsprit as a Mast with its own capsule.
            var axis = (Top - Bottom).normalized;
            return Vector3.Dot(axis, up) > Vector3.ProjectOnPlane(axis, up).magnitude;
        }

        internal float EndpointDistance(Vector3 point)
        {
            var axis = (Top - Bottom).normalized;
            var offset = point - Bottom;
            float height = Vector3.Dot(offset, axis);
            // Native rope tips can extend just past the shaft collider's end cap.
            float cap = Radius * 1.5f;
            float radial = (offset - axis * height).magnitude;
            return
                height >= -cap
                && height <= (Top - Bottom).magnitude + cap
                && radial <= Radius + 0.05f
                ? radial
                : float.PositiveInfinity;
        }

        // Installed lower stays sometimes continue around the spar past its collider.
        // Follow only the last shaft diameter toward the fitting span to find that contact.
        private Vector3 Contact(Vector3 tip, Vector3 fittingEnd)
        {
            if (!float.IsPositiveInfinity(EndpointDistance(tip)))
                return tip;
            var segment = Vector3.ClampMagnitude(fittingEnd - tip, 2 * Radius + 0.05f);
            var axis = (Top - Bottom).normalized;
            var cross = Vector3.ProjectOnPlane(segment, axis);
            if (cross.sqrMagnitude < 0.000001f)
                return tip;
            float t = Mathf.Clamp01(Vector3.Dot(Bottom - tip, cross) / cross.sqrMagnitude);
            return tip + t * segment;
        }

        private static T Support<T>(
            IReadOnlyDictionary<T, StayShaftGeometry> shafts,
            ref Vector3 point,
            Vector3 fittingEnd
        )
            where T : class
        {
            T best = null;
            var contact = point;
            float distance = float.PositiveInfinity;
            foreach (var shaft in shafts)
            {
                var candidatePoint = shaft.Value.Contact(point, fittingEnd);
                float candidate =
                    shaft.Value.EndpointDistance(candidatePoint)
                    + (candidatePoint - point).magnitude;
                if (candidate < distance)
                {
                    best = shaft.Key;
                    distance = candidate;
                    contact = candidatePoint;
                }
            }
            point = contact;
            return best;
        }

        internal static bool TryResolve<T>(
            IReadOnlyDictionary<T, StayShaftGeometry> shafts,
            MastSectionHierarchy<T> hierarchy,
            ref Vector3 forePoint,
            ref Vector3 aftPoint,
            Vector3 foreFittingEnd,
            Vector3 aftFittingEnd,
            HashSet<T> sections,
            out T fore,
            out T aft,
            out Vector3 bottom
        )
            where T : class
        {
            fore = Support(shafts, ref forePoint, foreFittingEnd);
            aft = Support(shafts, ref aftPoint, aftFittingEnd);
            bottom = default;
            if (fore == null || aft == null || fore == aft)
                return false;
            var forward = shafts[fore];
            if (
                Vector3.ProjectOnPlane(aftPoint - forePoint, forward.Top - forward.Bottom).magnitude
                < 0.25f
            )
                return false;
            if (hierarchy.AreConnected(first: fore, second: aft))
                return false;
            sections.UnionWith(hierarchy.ConnectedSections(section: fore));
            bottom = shafts[hierarchy.BaseOf(section: fore)].Bottom;
            return true;
        }
    }
}
