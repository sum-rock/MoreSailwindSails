// Represents an active mast capsule in world coordinates during stay fitting.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Stays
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
            Dictionary<T, StayShaftGeometry> shafts,
            ref Vector3 point,
            Vector3 fittingEnd,
            Vector3 up
        )
            where T : class
        {
            T best = null;
            var contact = point;
            float distance = float.PositiveInfinity;
            foreach (var shaft in shafts)
            {
                if (!shaft.Value.Upright(up))
                    continue;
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
            Dictionary<T, StayShaftGeometry> shafts,
            ref Vector3 forePoint,
            ref Vector3 aftPoint,
            Vector3 foreFittingEnd,
            Vector3 aftFittingEnd,
            Vector3 up,
            HashSet<T> sections,
            out T fore,
            out T aft,
            out Vector3 bottom
        )
            where T : class
        {
            fore = Support(shafts, ref forePoint, foreFittingEnd, up);
            aft = Support(shafts, ref aftPoint, aftFittingEnd, up);
            bottom = default;
            if (fore == null || aft == null || fore == aft)
                return false;
            var forward = shafts[fore];
            if (
                Vector3.ProjectOnPlane(aftPoint - forePoint, forward.Top - forward.Bottom).magnitude
                < 0.25f
            )
                return false;
            bottom = CollectSections(shafts, fore, up, sections);
            return !sections.Contains(aft);
        }

        internal static Vector3 CollectSections<T>(
            Dictionary<T, StayShaftGeometry> shafts,
            T fore,
            Vector3 up,
            HashSet<T> sections
        )
        {
            var pending = new Queue<T>();
            pending.Enqueue(fore);
            sections.Add(fore);
            var bottom = shafts[fore].Bottom;
            while (pending.Count > 0)
            {
                var current = shafts[pending.Dequeue()];
                foreach (var item in shafts)
                {
                    if (
                        sections.Contains(item.Key)
                        || !item.Value.Upright(up)
                        || !current.Connected(item.Value, up)
                    )
                        continue;
                    sections.Add(item.Key);
                    pending.Enqueue(item.Key);
                    if (Vector3.Dot(item.Value.Bottom - bottom, up) < 0)
                        bottom = item.Value.Bottom;
                }
            }
            return bottom;
        }

        internal bool Connected(StayShaftGeometry other, Vector3 up)
        {
            var a = Top - Bottom;
            var b = other.Top - other.Bottom;
            float h = Vector3.Dot(a, up),
                k = Vector3.Dot(b, up);
            if (h <= 0 || k <= 0 || Vector3.Dot(a.normalized, b.normalized) < 0.9f)
                return false;
            float offset = Vector3.Dot(other.Bottom - Bottom, up);
            float overlap = Math.Max(0, offset);
            float radius = Radius + other.Radius;
            if (overlap > Math.Min(h, offset + k) + radius)
                return false;
            return (
                    Bottom + a * (overlap / h) - other.Bottom - b * ((overlap - offset) / k)
                ).sqrMagnitude
                <= radius * radius;
        }
    }
}
