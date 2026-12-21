// Computes wind-driven visual flutter without changing the sail's physical pose.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Flutter
{
    internal static class SailFlutter
    {
        internal static bool CanAnimate(
            bool sailing,
            bool preview,
            bool loading,
            bool updatingOrder,
            bool sunk
        ) => (sailing || preview) && !loading && !updatingOrder && !sunk;

        internal static float Strength(float capturedWind, float windSpeed, float shadow)
        {
            if (!Finite(value: capturedWind) || !Finite(value: windSpeed) || !Finite(value: shadow))
                return 0;
            float filled = Clamp01(value: (capturedWind - 0.15f) / 0.2f);
            filled = filled * filled * (3 - 2 * filled);
            return (1 - filled) * Clamp01(value: windSpeed * Clamp01(value: shadow) / 2);
        }

        internal static float SmoothStrength(float current, float target, float deltaTime)
        {
            // Cap elapsed time so a long frame cannot snap the cloth into place.
            float blend = 1 - (float)Math.Exp(-3 * Math.Max(0, Math.Min(0.1f, deltaTime)));
            float next = current + (target - current) * blend;
            // Reach exact rest so inactive flutter does not keep uploading the mesh.
            return deltaTime > 0 && Math.Abs(next - target) < 0.0001f ? target : next;
        }

        internal static Vector4 PanelWeights(float u, float v, float width) =>
            Weights(u: u, v: v, width: width, mask: 4 * u * (1 - u) * (1 - v));

        internal static Vector4 Weights(float u, float v, float width, float mask)
        {
            float amplitude = Math.Min(width * 0.04f, 0.35f) * mask;
            double first = 2 * Math.PI * (1.25 * u + 0.35 * v);
            double second = 2 * Math.PI * (2 * u - 0.65 * v);
            // sin(time - space) lets the vertex loop use multiply/add only.
            return new Vector4(
                x: amplitude * 0.65f * (float)Math.Cos(first),
                y: -amplitude * 0.65f * (float)Math.Sin(first),
                z: amplitude * 0.35f * (float)Math.Cos(second),
                w: -amplitude * 0.35f * (float)Math.Sin(second)
            );
        }

        internal static Vector4 Waves(double time, float phase, float strength)
        {
            double first = 2 * Math.PI * 1.2 * time + phase;
            double second = 2 * Math.PI * 2.1 * time + phase * 1.73;
            return new Vector4(
                x: (float)Math.Sin(first) * strength,
                y: (float)Math.Cos(first) * strength,
                z: (float)Math.Sin(second) * strength,
                w: (float)Math.Cos(second) * strength
            );
        }

        internal static float Displacement(Vector4 weights, Vector4 waves) =>
            weights.x * waves.x + weights.y * waves.y + weights.z * waves.z + weights.w * waves.w;

        private static float Clamp01(float value) => Math.Max(0, Math.Min(1, value));

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
