// Adds wind-driven visual motion while leaving authored attachments and trim intact.
using System;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailFlutter
    {
        private readonly Vector4[] weights;

        internal FishermansStaysailFlutter(float width)
        {
            FishermansStaysailGeometry.ValidateWidth(width: width);
            int columns = FishermansStaysailGeometry.Columns;
            int rows = FishermansStaysailGeometry.Rows;
            weights = new Vector4[(columns + 1) * (rows + 1)];
            for (int row = 0; row <= rows; row++)
            for (int col = 0; col <= columns; col++)
            {
                float u = (float)col / columns;
                float v = (float)row / rows;
                float mask = Clamp01(value: 4 * u * (1 - u) + 4 * u * u * v * (1 - v));
                weights[row * (columns + 1) + col] = SailFlutter.Weights(
                    u: u,
                    v: v,
                    width: width,
                    mask: mask
                );
            }
        }

        internal Vector3 VisualVertex(Vector3 authored, int index, Vector4 waves)
        {
            authored.y += SailFlutter.Displacement(weights: weights[index], waves: waves);
            return authored;
        }

        internal static float Deployment(float unroll) =>
            Finite(value: unroll)
                ? Clamp01(value: unroll) * SmoothStep(value: (unroll - 0.1f) / 0.15f)
                : 0;

        private static float SmoothStep(float value)
        {
            float t = Clamp01(value: value);
            return t * t * (3 - 2 * t);
        }

        private static float Clamp01(float value) => Math.Max(0, Math.Min(1, value));

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
