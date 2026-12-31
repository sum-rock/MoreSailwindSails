// Interpolates authored sheet/reef surfaces and retargets them to the fitted stay.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailAnimation
    {
        private readonly FishermansStaysailAnimationData data;
        private readonly float width,
            headDelta;
        private readonly Vector3[] middleCorrection,
            blendedIn,
            blendedOut;
        private Vector3[] inside,
            outside;
        private float lastReef = -1;
        private float lastEase,
            lastSide;
        internal readonly Vector3[] Vertices;
        internal int[] CornerIndices => data.CornerIndices;

        internal FishermansStaysailAnimation(
            FishermansStaysailAnimationData data,
            float width,
            float headSlope
        )
        {
            FishermansStaysailGeometry.ValidateWidth(width: width);
            this.data = data;
            this.width = width;
            headDelta =
                (float)Math.Tan(headSlope * Math.PI / 180) - (float)Math.Tan(20 * Math.PI / 180);
            Vertices = new Vector3[data.Sheet[0].Length];
            middleCorrection = new Vector3[Vertices.Length];
            blendedIn = new Vector3[Vertices.Length];
            blendedOut = new Vector3[Vertices.Length];
            for (int i = 0; i < Vertices.Length; i++)
                middleCorrection[i] =
                    data.Sheet[1][i] - (data.Sheet[0][i] + data.Sheet[2][i]) * 0.5f;
        }

        internal void Pose(float deployment, float ease, float side)
        {
            float reef = 1 - Mathf.Clamp01(deployment);
            ease = Mathf.Clamp01(ease);
            // The rig applies flutter and attachment transforms separately every frame.
            if (reef != lastReef)
                UpdateReef(reef: reef);
            else if (ease == lastEase && side == lastSide)
                return;
            lastReef = reef;
            lastEase = ease;
            lastSide = side;
            float middle = (1 - Math.Abs(2 * ease - 1)) * Mathf.Clamp01(1 - reef / 0.25f);
            for (int i = 0; i < Vertices.Length; i++)
            {
                var point = Vector3.Lerp(a: inside[i], b: outside[i], t: ease);
                point += middleCorrection[i] * middle;
                // Follow gathered cloth up the fitted head slope; the source's
                // lower edge follows this cut and its head rises toward the aft mast.
                float along = Mathf.Clamp01(point.z + 1);
                float foot = Mathf.Lerp(data.FootFore, data.FootAft, along);
                float height = Mathf.Clamp01(
                    (point.x - foot) / (along * (float)Math.Tan(20 * Math.PI / 180) - foot)
                );
                point.x += headDelta * along * height;
                point.y *= Math.Max(-1, Math.Min(1, side));
                Vertices[i] = point * width;
            }
        }

        private void UpdateReef(float reef)
        {
            int left = 0;
            while (left < data.ReefFractions.Length - 2 && reef > data.ReefFractions[left + 1])
                left++;
            int right = left + 1;
            float blend = Mathf.Clamp01(
                (reef - data.ReefFractions[left])
                    / (data.ReefFractions[right] - data.ReefFractions[left])
            );
            if (blend == 0 || blend == 1)
            {
                int sample = blend == 0 ? left : right;
                inside = data.ReefIn[sample];
                outside = data.ReefOut[sample];
                return;
            }
            for (int i = 0; i < Vertices.Length; i++)
            {
                blendedIn[i] = Vector3.Lerp(
                    a: data.ReefIn[left][i],
                    b: data.ReefIn[right][i],
                    t: blend
                );
                blendedOut[i] = Vector3.Lerp(
                    a: data.ReefOut[left][i],
                    b: data.ReefOut[right][i],
                    t: blend
                );
            }
            inside = blendedIn;
            outside = blendedOut;
        }

        internal static float SheetEase(float angle, float minimum, float maximum)
        {
            float limit = angle < 0 ? -minimum : maximum;
            return limit > 0.001f ? Mathf.Clamp01(Math.Abs(angle) / limit) : 0;
        }
    }

    // Read-only baked samples shared by all instances of one cut.
    internal sealed class FishermansStaysailAnimationData
    {
        internal float FootFore,
            FootAft;
        internal int[] CornerIndices;
        internal float[] ReefFractions;
        internal Vector3[][] Sheet,
            ReefIn,
            ReefOut;
    }
}
