// Fit a stay while keeping the authored seams and corner patches pinned to the cloth.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailMeshFitting
    {
        // Sail frame: +X up, -Z toward the fore mast; corners: head fore/aft, foot fore/aft.
        // The caller supplies fresh arrays owned exclusively by this fitted instance.
        internal static FishermansStaysailMeshData Fit(
            FishermansStaysailMeshData data,
            float width,
            float headSlope
        )
        {
            FishermansStaysailGeometry.ValidateWidth(width: width);
            if (
                float.IsNaN(headSlope)
                || float.IsInfinity(headSlope)
                || headSlope < 0
                || headSlope > 80
            )
                throw new ArgumentException(
                    "Expected a finite stay slope between 0 and 80 degrees."
                );
            float rise = width * (float)Math.Tan(headSlope * Math.PI / 180);
            int columns = FishermansStaysailGeometry.Columns;
            int rows = FishermansStaysailGeometry.Rows;
            float headDelta = rise - data.Vertices[columns].x * width;
            if (
                data.Vertices[rows * (columns + 1)].x >= 0
                || data.Vertices[data.Vertices.Length - 1].x * width >= rise
            )
                throw new ArgumentException("Stay slope leaves no positive luff or leech.");
            // Retarget the authored marker by its height between the foot and head.
            // The fitted cut stays in the same plane, so its authored axes are retained.
            float along = data.Center.z + 1;
            float foot = Mathf.Lerp(
                data.Vertices[rows * (columns + 1)].x,
                data.Vertices[data.Vertices.Length - 1].x,
                along
            );
            float head = data.Vertices[columns].x * along;
            float markerHeight = (data.Center.x - foot) / (head - foot);
            data.Center = data.Center * width + new Vector3(headDelta * along * markerHeight, 0, 0);
            for (int row = 0; row <= rows; row++)
            for (int col = 0; col <= columns; col++)
            {
                int i = row * (columns + 1) + col;
                float u = (float)col / columns,
                    v = (float)row / rows;
                var point = data.Vertices[i] * width;
                point.x += headDelta * u * (1 - v);
                data.Vertices[i] = point;
            }
            data.Corners = new[]
            {
                data.Vertices[0],
                data.Vertices[columns],
                data.Vertices[rows * (columns + 1)],
                data.Vertices[data.Vertices.Length - 1],
            };
            return FishermansStaysailGeometry.Finish(width: width, data: data);
        }
    }
}
