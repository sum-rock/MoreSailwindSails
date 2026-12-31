// Resolves wind pressure and fold direction for gaff and spritsail cloth.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Flutter
{
    internal static class SailBillow
    {
        internal static Vector3 ForceDirection(Vector3 wind, Vector3 normal) =>
            Vector3.Dot(lhs: wind, rhs: normal) >= 0 ? normal : -normal;

        internal static float WindLoad(Vector3 wind, Vector3 normal)
        {
            float pressure = Vector3.Dot(lhs: wind, rhs: normal);
            return Math.Abs(pressure) < 0.6f ? 0 : Math.Max(-1, Math.Min(1, pressure / 8));
        }

        // Positive local X airflow comes from port; WindLoad uses the -X normal.
        // Its existing deadband supplies zero near head-to-wind: retain the last tack.
        internal static float FoldSide(float current, float pressure, float deltaTime)
        {
            float target =
                pressure < 0 ? -1
                : pressure > 0 ? 1
                : current;
            return SailFlutter.SmoothStrength(
                current: current,
                target: target,
                deltaTime: deltaTime
            );
        }
    }
}
