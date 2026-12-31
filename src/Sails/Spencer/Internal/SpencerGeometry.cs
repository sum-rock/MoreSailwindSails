// Interpolates the free foot and sliding hanks without moving the raised gaff.
using System;
using MoreSailwindSails.Sails.Utils.Fitting;
using UnityEngine;

namespace MoreSailwindSails.Sails.Spencer
{
    internal sealed class SpencerGeometry
    {
        internal const int Columns = 17;
        internal const int Throat = 0,
            Peak = 16,
            Tack = 255,
            Clew = 271;
        internal readonly Vector3[] Vertices,
            Hanks;
        internal Vector3 WindCenter { get; private set; }
        internal float AreaFraction { get; private set; }
        private readonly SpencerAssetData data;
        private readonly float setArea,
            bundleArea;

        internal SpencerGeometry(SpencerAssetData data)
        {
            this.data = data;
            Vertices = new Vector3[data.Sail.Vertices.Length];
            Hanks = new Vector3[data.Poses[0].Hanks.Length];
            setArea = Projected(data.Poses[0].Vertices);
            bundleArea = Projected(data.Struck.Pose.Vertices);
        }

        // A seized eye can turn about the cross-pin, but cannot slide along it.
        internal static Vector3 SpliceDirection(Vector3 pin, Vector3 lead)
        {
            var direction = lead - pin;
            direction.x = 0;
            return direction.sqrMagnitude > 1e-8f ? direction.normalized : Vector3.up;
        }

        internal static float BaseScale(SpencerAssetData data, float height) =>
            // The swivel and foot of the standing jackstay bound the installation.
            MastFittingGeometry.BaseScale(
                throat: 0,
                tack: data.Deck.BoundsMin.y - data.DeckDrop,
                referenceLuff: height
            );

        // Keep the upper line through every hank. Only the run below the
        // lowest deployed hank changes direction toward an offset mast foot.
        internal static (Vector3 head, Vector3 hank, Vector3 foot, float hardwareScale) JackstayFit(
            SpencerAssetData data,
            Vector3 swivel,
            Vector3 deck,
            float verticalScale,
            float baseScale
        )
        {
            var head =
                swivel
                + Vector3.up
                    * ((data.LineFoot + data.Jackstay.BoundsMax.y - data.DeckDrop) * verticalScale);
            var hanks = data.Poses[0].Hanks;
            var hank = swivel + Vector3.up * (hanks[hanks.Length - 1].y * verticalScale);
            // Short installations can leave less room than the full deadeye assembly.
            float room = hank.y - deck.y;
            float hardwareScale = Math.Min(
                baseScale,
                Math.Max(0, room) / (data.DeckDrop + hanks[hanks.Length - 1].y)
            );
            return (head, hank, deck + Vector3.up * (data.LineFoot * hardwareScale), hardwareScale);
        }

        internal static (float truss, float bracket, float peak) CollarRadii(
            SpencerAssetData data,
            float verticalScale,
            Func<float, float> sample
        ) =>
            (
                sample(0),
                sample((data.Bracket.BoundsMin.y + data.Bracket.BoundsMax.y) * .5f * verticalScale),
                sample(data.SupportHeight * verticalScale)
            );

        internal static Vector3 CollarScale(float radius, float reference, float verticalScale) =>
            new Vector3(x: radius / reference, y: verticalScale, z: radius / reference);

        internal static float Area(SpencerPart sail)
        {
            float area = 0;
            var indices = sail.Triangles[0];
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = sail.Vertices[indices[i]];
                area +=
                    Vector3
                        .Cross(
                            lhs: sail.Vertices[indices[i + 1]] - a,
                            rhs: sail.Vertices[indices[i + 2]] - a
                        )
                        .magnitude * .5f;
            }
            return area;
        }

        // Signed projection cancels folded-back triangles. The lashed bundle carries no drive.
        private float Projected(Vector3[] vertices)
        {
            float area = 0;
            var indices = data.Sail.Triangles[0];
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = vertices[indices[i]];
                area += Vector3
                    .Cross(lhs: vertices[indices[i + 1]] - a, rhs: vertices[indices[i + 2]] - a)
                    .x;
            }
            return Math.Abs(area) * .5f;
        }

        // Reverse the deployed camber on the opposite tack without flattening gathered folds.
        internal Vector3 VisualVertex(int index, float deployment, float side, float flutter)
        {
            var point = Vertices[index];
            if (index >= Columns && index % Columns != 0 && index != Clew)
                point.x += data.Sail.Vertices[index].x * (side - 1) * deployment + flutter;
            return point;
        }

        internal void Pose(float deployment)
        {
            float reef = 2 * (1 - Mathf.Clamp01(deployment));
            int index = reef >= 1 ? 1 : 0;
            float blend = reef - index;
            var a = data.Poses[index];
            var b = index == 0 ? data.Poses[1] : data.Struck.Pose;
            for (int i = 0; i < Vertices.Length; i++)
                Vertices[i] = Vector3.Lerp(a: a.Vertices[i], b: b.Vertices[i], t: blend);
            for (int i = 0; i < Hanks.Length; i++)
                Hanks[i] = Vector3.Lerp(a: a.Hanks[i], b: b.Hanks[i], t: blend);
            WindCenter = Vector3.Lerp(
                a: data.Wind[index],
                b: index == 0 ? data.Wind[1] : (Vertices[Throat] + Vertices[Peak]) * .5f,
                t: blend
            );
            AreaFraction =
                deployment <= .001f
                    ? 0
                    : Mathf.Clamp01((Projected(Vertices) - bundleArea) / (setArea - bundleArea));
        }
    }
}
