// Samples the three normalized Blender channels into an instance-owned vertex buffer.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal sealed class FishermansFlyingSailAnimation
    {
        internal readonly Vector3[][] Sheet,
            ReefIn,
            ReefOut;
        internal readonly FishermansFlyingSailTravel Travel;
        private readonly float[] SheetAngles;

        internal FishermansFlyingSailAnimation(
            Vector3[][] sheet,
            Vector3[][] reefIn,
            Vector3[][] reefOut
        )
        {
            Sheet = sheet;
            ReefIn = reefIn;
            ReefOut = reefOut;
            SheetAngles = MeasureSheetAngles();
            Travel = new FishermansFlyingSailTravel(
                maximumAngle: SheetAngles[SheetAngles.Length - 1]
            );
        }

        // The throat-to-peak heading measures rotation about the mast.
        private float[] MeasureSheetAngles()
        {
            var angles = new float[Sheet.Length];
            float initial = 0;
            for (int i = 0; i < Sheet.Length; i++)
            {
                var head = Sheet[i][FishermansFlyingSailGeometry.Columns] - Sheet[i][0];
                float heading = (float)(System.Math.Atan2(head.y, head.z) * 180 / System.Math.PI);
                if (i == 0)
                    initial = heading;
                angles[i] = System.Math.Abs(heading - initial);
            }
            return angles;
        }

        internal float SheetEase(float angle)
        {
            float travel = System.Math.Abs(angle);
            for (int i = 1; i < SheetAngles.Length; i++)
                if (travel <= SheetAngles[i])
                    return (i - 1 + Mathf.InverseLerp(SheetAngles[i - 1], SheetAngles[i], travel))
                        / (SheetAngles.Length - 1);
            return 1;
        }

        internal void Pose(
            Vector3[] vertices,
            float deployment,
            float ease,
            float side,
            float width
        )
        {
            float sheet = Mathf.Clamp01(ease) * (Sheet.Length - 1);
            int s = System.Math.Min((int)sheet, Sheet.Length - 2);
            float reef = (1 - Mathf.Clamp01(deployment)) * (ReefIn.Length - 1);
            int r = System.Math.Min((int)reef, ReefIn.Length - 2);
            for (int i = 0; i < vertices.Length; i++)
            {
                var start =
                    r == 0
                        ? Vector3.Lerp(Sheet[s][i], Sheet[s + 1][i], sheet - s)
                        : Vector3.Lerp(ReefIn[r][i], ReefOut[r][i], ease);
                var end = Vector3.Lerp(ReefIn[r + 1][i], ReefOut[r + 1][i], ease);
                var point = Vector3.Lerp(start, end, reef - r);
                point.y *= side;
                vertices[i] = point * width;
            }
        }
    }
}
