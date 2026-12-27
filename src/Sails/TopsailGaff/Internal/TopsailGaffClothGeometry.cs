// Interpolates the fitted gaff and cloth through the authored reefing poses.
using System;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffClothGeometry
    {
        private readonly TopsailGaffAssetData data;
        private readonly Matrix4x4 rest;
        private readonly Vector3 boomOffset;
        private readonly Vector3 gaffOffset;
        private readonly Vector2[] coordinates;
        private readonly Vector4[] flutterWeights;
        private readonly float[] authoredDepth;
        private readonly Vector3 throat,
            tack,
            peak,
            clew;
        private readonly float footLength;
        internal readonly Vector3[] Vertices;
        internal bool TopsailVisible { get; private set; }
        internal TopsailGaffRingtailPose? Ringtail { get; private set; }
        internal int VisibleTriangleCount =>
            !TopsailVisible && data.HasTopsail ? data.TopsailTriangleStart
            : data.HasRingtail && !Ringtail.HasValue ? data.RingtailTriangleStart
            : data.Sail.SubmeshTriangles[0].Length;
        internal int VisibleVertexCount =>
            !TopsailVisible && data.HasTopsail ? data.TopsailVertexStart
            : data.HasRingtail && !Ringtail.HasValue ? data.RingtailVertexStart
            : Vertices.Length;
        internal TopsailGaffWindCenter WindCenter =>
            !TopsailVisible ? data.WindCenterMain ?? data.WindCenter
            : Ringtail.HasValue ? data.WindCenter
            : data.WindCenterMainTop ?? data.WindCenter;
        internal float AreaFraction { get; private set; } = 1;
        private float deployedArea;
        internal Vector3 Throat => Vertices[data.Throat];
        internal Vector3 Tack => Vertices[data.Tack];
        internal Vector3 Peak => Vertices[data.Peak];
        internal Vector3 Clew => Vertices[data.Clew];
        internal Vector3 MiddleLuffTie => Vector3.Lerp(a: Throat, b: Tack, t: 0.5f);

        internal TopsailGaffClothGeometry(
            TopsailGaffAssetData data,
            Matrix4x4 rest,
            Vector3 boomOffset = default,
            Vector3 gaffOffset = default
        )
        {
            this.data = data;
            this.rest = rest;
            this.boomOffset = boomOffset;
            this.gaffOffset = gaffOffset;
            Vertices = new Vector3[data.Sail.Vertices.Length];
            coordinates = new Vector2[Vertices.Length];
            flutterWeights = new Vector4[Vertices.Length];
            authoredDepth = new float[Vertices.Length];
            // Work in the fitted assembly frame: +Y runs up the mast, -Z runs aft
            // across the sail, and X measures billow out of its neutral plane.
            throat = rest.MultiplyPoint3x4(point: data.Sail.Vertices[data.Throat]);
            tack = rest.MultiplyPoint3x4(point: data.Sail.Vertices[data.Tack]);
            peak = rest.MultiplyPoint3x4(point: data.Sail.Vertices[data.Peak]);
            clew = rest.MultiplyPoint3x4(point: data.Sail.Vertices[data.Clew]);
            footLength = (clew - tack).magnitude;
            // These are cloth-shaping coordinates, not texture UVs: u goes from luff
            // to leech, and v goes from foot to head at that u. Interpolating each row's
            // top and bottom accounts for the trapezoid's sloping head.
            for (int i = 0; i < Vertices.Length; i++)
            {
                if (data.HasRingtail && i >= data.RingtailVertexStart)
                {
                    // The ringtail's authored UVs run from tack to clew and foot to club.
                    var uv = data.Sail.UV[i];
                    coordinates[i] = uv;
                    flutterWeights[i] = SailFlutter.PanelWeights(
                        u: uv.x,
                        v: uv.y,
                        width: (data.RingtailBoom.BoundsMax.z - data.RingtailBoom.BoundsMin.z)
                            * rest.m22
                    );
                    continue;
                }
                var vertex = rest.MultiplyPoint3x4(point: data.Sail.Vertices[i]);
                float u = Mathf.Clamp01(value: (vertex.z - tack.z) / (clew.z - tack.z));
                float bottom = tack.y + (clew.y - tack.y) * u;
                float top = throat.y + (peak.y - throat.y) * u;
                coordinates[i] = new Vector2(
                    x: u,
                    y: Mathf.Clamp01(value: (vertex.y - bottom) / (top - bottom))
                );
                if (data.HasTopsail && i >= data.TopsailVertexStart)
                    continue;
                flutterWeights[i] = SailFlutter.PanelWeights(
                    u: u,
                    v: coordinates[i].y,
                    width: footLength
                );
            }
            Pose(deployment: 1);
            if (data.HasTopsail)
            {
                TopsailFlutter.SetWeights(
                    vertices: data.Sail.Vertices,
                    rest: rest,
                    start: data.TopsailVertexStart,
                    weights: flutterWeights,
                    end: data.HasRingtail ? data.RingtailVertexStart : Vertices.Length
                );
                deployedArea = ProjectedArea();
                AreaFraction = 1;
            }
        }

        // Read a visual position without modifying corners, edge budgets or aerodynamic inputs.
        internal Vector3 VisualVertex(int index, Vector4 flutter, float foldSide = 1)
        {
            var point = Vertices[index];
            // Mirror only authored depth relative to the attachment surface. Hardware,
            // physical geometry and visual flutter stay unchanged.
            point.x += authoredDepth[index] * (foldSide - 1);
            point.x += SailFlutter.Displacement(weights: flutterWeights[index], waves: flutter);
            return point;
        }

        internal void Pose(float deployment)
        {
            float set = Mathf.Clamp01(value: deployment);
            TopsailVisible = data.HasTopsail && set > 1 - data.TopsailStrikeFraction;
            Samples(deployment: set, out int left, out int right, out float blend);
            Ringtail = null;
            Vector3 clubOffset = Vector3.zero;
            if (data.HasRingtail && set > 1 - data.RingtailStrikeFraction)
            {
                var sample = SampleRingtail(left: left, right: right, blend: blend);
                // As the club comes down, transition from the gaff seat to the boom seat.
                float lift = Mathf.Clamp01(
                    value: sample.ClubTransform.m13 / data.RingtailClub.RestTransform.m13
                );
                clubOffset = Vector3.Lerp(a: boomOffset, b: gaffOffset, t: lift);
                sample.ClubTransform.SetColumn(
                    3,
                    sample.ClubTransform.GetColumn(3) + (Vector4)clubOffset
                );
                sample.BoomTransform.SetColumn(
                    3,
                    sample.BoomTransform.GetColumn(3) + (Vector4)boomOffset
                );
                sample.HalyardStart += gaffOffset;
                sample.HalyardEnd += clubOffset;
                sample.ClewTieStart += boomOffset;
                sample.ClewTieEnd += boomOffset;
                Ringtail = sample;
            }
            var posedPeak = Sample(index: data.Peak, left: left, right: right, blend: blend);
            var sampledTack = Sample(index: data.Tack, left: left, right: right, blend: blend);
            var sampledThroat = Sample(index: data.Throat, left: left, right: right, blend: blend);
            var sampledClew = Sample(index: data.Clew, left: left, right: right, blend: blend);
            for (int i = 0; i < Vertices.Length; i++)
            {
                float u = coordinates[i].x;
                float v = coordinates[i].y;
                var point = Sample(index: i, left: left, right: right, blend: blend);
                float attachmentDepth = Vector3
                    .Lerp(
                        a: Vector3.Lerp(a: sampledTack, b: sampledThroat, t: v),
                        b: Vector3.Lerp(a: sampledClew, b: posedPeak, t: v),
                        t: u
                    )
                    .x;
                if (data.HasRingtail && i >= data.RingtailVertexStart && Ringtail.HasValue)
                {
                    point += rest.MultiplyVector(
                        vector: Vector3.Lerp(a: boomOffset, b: clubOffset, t: v)
                    );
                    var rig = Ringtail.Value;
                    attachmentDepth =
                        rest.m00
                        * Mathf.Lerp(a: rig.BoomTransform.m03, b: rig.ClubTransform.m03, t: v);
                }
                authoredDepth[i] = point.x - attachmentDepth;
                Vertices[i] = point;
            }
            Vertices[data.Peak] = posedPeak;
            if (data.HasTopsail && deployedArea > 0)
                AreaFraction = Mathf.Clamp01(value: ProjectedArea() / deployedArea);
            authoredDepth[data.Tack] =
                authoredDepth[data.Throat] =
                authoredDepth[data.Peak] =
                authoredDepth[data.Clew] =
                    0;
        }

        // Project visible panels onto the rig plane so folds do not add sail area.
        private float ProjectedArea()
        {
            float area = 0;
            var triangles = data.Sail.SubmeshTriangles[0];
            int count = VisibleTriangleCount;
            for (int i = 0; i < count; i += 3)
            {
                var a = Vertices[triangles[i]];
                var b = Vertices[triangles[i + 1]];
                var c = Vertices[triangles[i + 2]];
                float weight = Math.Abs(Vector3.Cross(lhs: b - a, rhs: c - a).x) / 2;
                area += weight;
            }
            return area;
        }

        internal Matrix4x4 GaffSparPose(float deployment)
        {
            Samples(deployment: deployment, out int left, out int right, out float blend);
            return InterpolateSpar(
                a: data.ReefPoses[left].GaffSparTransform,
                b: data.ReefPoses[right].GaffSparTransform,
                blend: blend
            );
        }

        private TopsailGaffRingtailPose SampleRingtail(int left, int right, float blend)
        {
            var a = data.ReefPoses[left].Ringtail.Value;
            var b = data.ReefPoses[right].Ringtail ?? a;
            return new TopsailGaffRingtailPose
            {
                ClubTransform = InterpolateSpar(
                    a: a.ClubTransform,
                    b: b.ClubTransform,
                    blend: blend
                ),
                BoomTransform = InterpolateSpar(
                    a: a.BoomTransform,
                    b: b.BoomTransform,
                    blend: blend
                ),
                ClubTiesVisible = blend <= 0 ? a.ClubTiesVisible : b.ClubTiesVisible,
                HalyardStart = Vector3.Lerp(a: a.HalyardStart, b: b.HalyardStart, t: blend),
                HalyardEnd = Vector3.Lerp(a: a.HalyardEnd, b: b.HalyardEnd, t: blend),
                ClewTieStart = Vector3.Lerp(a: a.ClewTieStart, b: b.ClewTieStart, t: blend),
                ClewTieEnd = Vector3.Lerp(a: a.ClewTieEnd, b: b.ClewTieEnd, t: blend),
            };
        }

        private static Matrix4x4 InterpolateSpar(Matrix4x4 a, Matrix4x4 b, float blend)
        {
            return TopsailGaffTransform.TRS(
                pos: Vector3.Lerp(a: a.GetColumn(3), b: b.GetColumn(3), t: blend),
                q: TopsailGaffTransform.InterpolateRotation(
                    a: TopsailGaffTransform.Rotation(matrix: a),
                    b: TopsailGaffTransform.Rotation(matrix: b),
                    t: blend
                ),
                s: Vector3.Lerp(
                    a: TopsailGaffTransform.Scale(matrix: a),
                    b: TopsailGaffTransform.Scale(matrix: b),
                    t: blend
                )
            );
        }

        private void Samples(float deployment, out int left, out int right, out float blend)
        {
            if (data.ReefFractions != null)
            {
                float reef = 1 - Mathf.Clamp01(value: deployment);
                left = 0;
                while (left < data.ReefFractions.Length - 2 && reef > data.ReefFractions[left + 1])
                    left++;
                right = left + 1;
                blend = Mathf.Clamp01(
                    value: (reef - data.ReefFractions[left])
                        / (data.ReefFractions[right] - data.ReefFractions[left])
                );
                return;
            }
            float sample = (1 - Mathf.Clamp01(value: deployment)) * (data.ReefPoses.Length - 1);
            left = (int)sample;
            right = Math.Min(left + 1, data.ReefPoses.Length - 1);
            blend = sample - left;
        }

        private Vector3 Sample(int index, int left, int right, float blend) =>
            rest.MultiplyPoint3x4(
                point: Vector3.Lerp(
                    a: data.ReefPoses[left].Vertices[index],
                    b: data.ReefPoses[right].Vertices[index],
                    t: blend
                )
            );
    }
}
