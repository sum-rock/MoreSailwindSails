// Defines staysail fitting limits and collision strips.
using System;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailInstallationGeometry
    {
        internal const float HeadClearance = 0.15f;
        internal const float AftClearance = 0.15f;

        internal static float LuffRoom(Vector3 forePoint, Vector3 supportBottom, Vector3 axis) =>
            Vector3.Dot(lhs: forePoint - supportBottom, rhs: axis) - HeadClearance;

        // A stay is saved as a mount. Its height is the zero-drop position, even for an oversized sail.
        internal static float MinimumHeight(float mountHeight, float room, float luff) =>
            mountHeight - Math.Max(0, room - luff);

        internal static float HeadSlope(Vector3 stay, Vector3 mastAxis)
        {
            float along = Vector3.Dot(stay, mastAxis.normalized);
            float span = Vector3.ProjectOnPlane(stay, mastAxis).magnitude;
            if (
                !MastFittingGeometry.Finite(value: along)
                || !MastFittingGeometry.Finite(value: span)
                || span < 0.25f
            )
                throw new ArgumentException("Invalid stay frame.");
            // The luff runs down the mast, so the interior angle is 90 degrees plus this slope.
            return Mathf.Clamp((float)(Math.Atan2(along, span) * 180 / Math.PI), 0f, 30f);
        }

        internal static string FitError(float width, float luff, float drop, float room, float span)
        {
            if (
                !MastFittingGeometry.Finite(value: width)
                || !MastFittingGeometry.Finite(value: luff)
                || !MastFittingGeometry.Finite(value: drop)
                || !MastFittingGeometry.Finite(value: room)
                || !MastFittingGeometry.Finite(value: span)
                || width <= 0
                || luff <= 0
                || span <= 0
            )
                return "(INVALID STAYSAIL SUPPORT GEOMETRY)";
            if (drop < -0.001f)
                return "(SAIL HEAD ABOVE STAY)";
            if (luff > room + 0.02f)
                return "(LUFF EXCEEDS SUPPORTED FORWARD MAST)";
            if (width > span - AftClearance)
                return "(SAIL TOO WIDE FOR MAST PAIR)";
            return null;
        }

        internal static bool CollisionStrip(
            Vector3[] corners,
            int column,
            float clearance,
            out Vector3 center,
            out Vector3 size
        )
        {
            float width = -corners[0].z;
            float step = width / FishermansStaysailGeometry.Columns;
            float start = Math.Max((column + 0.05f) * step, clearance);
            float end = (column + 0.95f) * step;
            float u = (start + end) / (2 * width);
            // Inscribe in both sloping edges instead of filling the billow envelope.
            float top = Math.Min(
                Vector3.Lerp(corners[0], corners[1], start / width).x,
                Vector3.Lerp(corners[0], corners[1], end / width).x
            );
            float bottom = Math.Max(
                Vector3.Lerp(corners[2], corners[3], start / width).x,
                Vector3.Lerp(corners[2], corners[3], end / width).x
            );
            center = new Vector3((top + bottom) * 0.5f, 0, -width * (1 - u));
            size = new Vector3(
                Math.Max(0.01f, top - bottom - 0.1f),
                0.05f,
                Math.Max(0.001f, end - start)
            );
            // Do not inflate a clipped sliver beyond the cut's interior.
            return end - start >= 0.001f && top - bottom >= 0.11f;
        }
    }
}
