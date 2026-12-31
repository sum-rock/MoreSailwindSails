// Scales the set pose and the flat-cut mounting dimensions for a fitted Flying Sail.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailGeometry
    {
        internal const int Columns = 24;
        internal const int Rows = 32;
        internal const float ForeDepthRatio = 2f;
        internal static readonly float EdgeSlope = (float)Math.Tan(20 * Math.PI / 180);

        // Sail mount frame: +X is up, -Z points toward the forward mast.
        // Corner order: top fore, top aft, bottom fore, bottom aft.
        internal static FishermansFlyingSailMeshData Create(
            FishermansFlyingSailMeshData data,
            float width
        )
        {
            if (float.IsNaN(width) || float.IsInfinity(width) || width < 0.25f || width > 100f)
                throw new ArgumentException(
                    "Expected a finite sail width between 0.25 and 100 metres."
                );
            for (int i = 0; i < data.Vertices.Length; i++)
                data.Vertices[i] *= width;
            for (int i = 0; i < data.Corners.Length; i++)
                data.Corners[i] *= width;
            return data;
        }
    }
}
