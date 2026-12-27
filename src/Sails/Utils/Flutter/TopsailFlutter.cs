// Precomputes topsail motion from the fitted foot, mast and optional spar edge.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Flutter
{
    internal static class TopsailFlutter
    {
        internal static void SetWeights(
            Vector3[] vertices,
            Matrix4x4 rest,
            int start,
            Vector4[] weights,
            int sparJunction = -1,
            int end = -1
        )
        {
            if (end < 0)
                end = vertices.Length;
            Vector3 Fitted(int index) => rest.MultiplyPoint3x4(point: vertices[index]);
            var lower = Fitted(index: start);
            var aft = lower;
            var head = lower;
            for (int i = start + 1; i < end; i++)
            {
                var point = Fitted(index: i);
                if (point.y < lower.y)
                    lower = point;
                if (point.z < aft.z)
                    aft = point;
                if (point.y > head.y)
                    head = point;
            }
            float width = lower.z - aft.z;
            float rise = head.y - lower.y;
            if (width <= 0 || rise <= 0)
                return;

            var junction = sparJunction < 0 ? head : Fitted(index: sparJunction);
            for (int i = start; i < end; i++)
            {
                var point = Fitted(index: i);
                // Follow the luff up the mast and then along the spar, if present.
                var from = point.y <= junction.y ? lower : junction;
                var to = point.y <= junction.y ? junction : head;
                float luff = from.z + (to.z - from.z) * ((point.y - from.y) / (to.y - from.y));
                float u = Mathf.Clamp01(value: (luff - point.z) / (luff - aft.z));
                float foot = lower.y + (aft.y - lower.y) * ((lower.z - point.z) / width);
                float lift = Mathf.Clamp01(value: (point.y - foot) / rise);
                // The topsail is free above its foot, opposite the mainsail.
                weights[i] = SailFlutter.PanelWeights(u: u, v: 1 - lift, width: width);
            }
        }
    }
}
