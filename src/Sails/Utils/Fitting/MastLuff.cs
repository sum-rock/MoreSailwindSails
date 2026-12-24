// A deployed luff on a physical mast section, with both endpoints in world space.
using System;
using MoreSailwindSails.Boats.Rigging;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Fitting
{
    internal readonly struct MastLuff<T>
        where T : class
    {
        internal readonly T Section;
        internal readonly Vector3 Head;
        internal readonly Vector3 Foot;

        internal MastLuff(T section, Vector3 head, Vector3 foot)
        {
            Section = section;
            Head = head;
            Foot = foot;
        }

        // Only the head moves when a topsail extends above the main luff.
        internal static MastLuff<T> FromMast(
            T section,
            Matrix4x4 mastFrame,
            float throat,
            float luff,
            float rise
        ) =>
            new MastLuff<T>(
                section: section,
                head: mastFrame.MultiplyPoint3x4(point: Vector3.forward * (throat + rise)),
                foot: mastFrame.MultiplyPoint3x4(point: Vector3.forward * (throat - luff))
            );

        internal bool SharesMast(MastLuff<T> other, MastSectionHierarchy<T> hierarchy) =>
            Equals(Section, other.Section)
            || hierarchy.AreConnected(first: Section, second: other.Section);

        // Touching endpoints count as overlap, including on raked masts.
        internal bool Overlaps(MastLuff<T> other, Vector3 axis)
        {
            float bottom = Vector3.Dot(lhs: Foot - Head, rhs: axis);
            float otherTop = Vector3.Dot(lhs: other.Head - Head, rhs: axis);
            float otherBottom = Vector3.Dot(lhs: other.Foot - Head, rhs: axis);
            return Math.Max(Math.Min(0, bottom), Math.Min(otherTop, otherBottom))
                <= Math.Min(Math.Max(0, bottom), Math.Max(otherTop, otherBottom));
        }
    }
}
