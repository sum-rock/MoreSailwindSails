// Places rigid Blender groups and their rope endpoints in the moving sail frame.
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailFittings
    {
        private readonly LooseFootedSpritsailRig rig;
        private readonly MastFittingSections sections = new MastFittingSections();
        private readonly Matrix4x4[] frames;
        private readonly SpritsailRoute[] routes;
        private readonly RoutedRope[] ropes;
        private readonly LineRenderer[] lines;
        private float radius,
            vertical,
            scale,
            throat;
        private Quaternion swing,
            lastRotation;
        private bool lastStruck;
        private int lastRevision = -1;

        internal LooseFootedSpritsailFittings(LooseFootedSpritsailRig rig)
        {
            this.rig = rig;
            frames = new Matrix4x4[rig.Data.Fittings.Length];
            routes = rig.Data.VisibleRoutes(showReefingRopes: Plugin.ShowReefingRopes);
            ropes = new RoutedRope[routes.Length];
            lines = new LineRenderer[ropes.Length];
            for (int i = 0; i < ropes.Length; i++)
            {
                var path = routes[i];
                var obj = new GameObject(name: path.Name);
                obj.transform.SetParent(parent: rig.Frame, worldPositionStays: false);
                var line = lines[i] = obj.AddComponent<LineRenderer>();
                line.sharedMaterial =
                    path.Material == LooseFootedSpritsailMaterial.Hemp ? rig.Hemp : rig.Cord;
                line.positionCount = path.Points.Length;
                line.loop = path.Closed;
                line.generateLightingData = true;
                line.numCornerVertices = 2;
                ropes[i] = RoutedRope.AttachLocal(line: line);
            }
        }

        internal void Fit(Vector3 origin, float radius, float height, float scale)
        {
            sections.Fit(origin: origin);
            this.radius = radius;
            vertical = rig.BaseScale * height;
            this.scale = scale;
            throat = LooseFootedSpritsailFittingGeometry
                .Corner(data: rig.Data, index: rig.Data.Throat)
                .y;
            for (int i = 0; i < lines.Length; i++)
                lines[i].startWidth = lines[i].endWidth = routes[i].Width * scale;
        }

        internal void Refresh(LooseFootedSpritsailCloth cloth)
        {
            var rotation = rig.transform.localRotation;
            bool struck = rig.IsStruck;
            if (
                sections.Refresh(vessel: rig.Boat, lower: rig.Mast, frame: rig.Frame)
                || rotation != lastRotation
                || struck != lastStruck
                || lastRevision != cloth.Revision
            )
            {
                lastRotation = rotation;
                lastStruck = struck;
                lastRevision = cloth.Revision;
                var frame = rig.Frame.localRotation;
                swing = Quaternion.Inverse(frame) * Quaternion.Inverse(rotation) * frame;
                Pose(cloth: cloth.VisualVertices, struck: struck);
            }
            // Graphics settings can change even while the boat and cloth are still.
            foreach (var rope in ropes)
                rope.RefreshLocal();
        }

        private void Pose(Vector3[] cloth, bool struck)
        {
            bool top = !struck && rig.ClothGeometry.TopsailVisible;
            float ceiling = sections.Highest;
            // The baker orders hounds from low to high. Reserve clearance from the top down.
            int hoop = 3;
            for (int i = rig.Fittings.Length - 1; i >= 0; i--)
            {
                var part = rig.Data.Fittings[i];
                var node = rig.Fittings[i];
                if (!node)
                    continue;
                bool permanent =
                    part.Kind == SpritsailMount.Collar || part.Kind == SpritsailMount.Truck;
                bool active = permanent || (!struck && (!part.Topsail || top));
                if (node.gameObject.activeSelf != active)
                    node.gameObject.SetActive(value: active);
                if (!active)
                    continue;

                var previous = frames[i];
                var mesh = part.Mesh;
                float height = (mesh.RestTransform.m13 - throat) * vertical;
                switch (part.Kind)
                {
                    case SpritsailMount.Sprit:
                        frames[i] = rig.ClothGeometry.Sprit;
                        continue;
                    case SpritsailMount.Yard:
                        frames[i] = MastMeasurement.RelativeMatrix(
                            node: rig.Spar,
                            parent: rig.Frame
                        );
                        continue;
                    case SpritsailMount.Collar:
                        continue;
                    case SpritsailMount.Corner:
                        frames[i] = Matrix4x4.TRS(
                            pos: cloth[part.Vertex],
                            q: Quaternion.identity,
                            s: Vector3.one * scale
                        );
                        break;
                    default:
                        if (part.Kind == SpritsailMount.Truck)
                            height = sections.Highest - mesh.BoundsMax.y * scale;
                        if (part.Kind == SpritsailMount.Block)
                        {
                            height = Mathf.Min(height, ceiling - mesh.BoundsMax.y * scale);
                            ceiling = height + mesh.BoundsMin.y * scale;
                        }
                        if (part.Kind == SpritsailMount.TopHoop)
                        {
                            int head = rig.Data.TopsailVertexStart;
                            float rest =
                                (
                                    LooseFootedSpritsailFittingGeometry
                                        .Corner(data: rig.Data, index: head)
                                        .y - throat
                                ) * vertical;
                            height += (cloth[head].y - rest) * (hoop-- * .25f);
                        }
                        frames[i] = Seat(height: height, kind: part.Kind);
                        break;
                }
                if (!previous.Equals(frames[i]))
                    Apply(node: node, pose: frames[i]);
            }
            for (int i = 0; i < rig.Stowed.Length; i++)
            {
                var node = rig.Stowed[i];
                if (node.gameObject.activeSelf != struck)
                    node.gameObject.SetActive(value: struck);
                if (!struck)
                    continue;
                var part = rig.Data.Struck.Fittings[i];
                if (part.Kind == SpritsailMount.Bundle)
                    continue;
                var pose = Seat(
                    height: rig.ClothGeometry.Pivot.y
                        + (part.Mesh.RestTransform.m13 - rig.Data.Struck.Mesh.RestTransform.m13)
                            * scale,
                    kind: part.Kind
                );
                Apply(node: node, pose: pose);
            }
            for (int i = 0; i < ropes.Length; i++)
            {
                var route = routes[i];
                var local = ropes[i].Local;
                local.Visible = !struck && (!route.Topsail || top);
                if (local.Visible)
                    for (int j = 0; j < route.Points.Length; j++)
                        local.SetPosition(
                            index: j,
                            position: route.Point(
                                index: j,
                                fittings: frames,
                                cloth: cloth,
                                scale: scale
                            )
                        );
            }
        }

        private Matrix4x4 Seat(float height, SpritsailMount kind)
        {
            var seat = sections.Seat(height: height, swing: swing, baseRadius: radius);
            bool fixedRail = kind == SpritsailMount.Rail || kind == SpritsailMount.Lead;
            var rotation =
                Quaternion.FromToRotation(Vector3.up, seat.axis)
                * (fixedRail ? swing : Quaternion.identity);
            // Conjugate the rotation by the optional shipyard reflection.
            if (rig.Flipped)
                rotation = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
            float radial = seat.radius / rig.Data.MastRadius;
            return Matrix4x4.TRS(
                pos: Vector3.Scale(a: seat.center, b: rig.MirrorScale),
                q: rotation,
                s: new Vector3(radial, scale, radial)
            );
        }

        private static void Apply(Transform node, Matrix4x4 pose)
        {
            node.localPosition = pose.GetColumn(3);
            node.localRotation = pose.rotation;
            node.localScale = pose.lossyScale;
        }
    }
}
