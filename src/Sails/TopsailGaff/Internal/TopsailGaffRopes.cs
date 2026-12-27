// Draws the sheet, halyard and sliding luff ties with the native rope materials.
using System.Collections.Generic;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffRopes
    {
        private readonly TopsailGaffRig rig;
        private readonly SailConnections connections;
        private readonly RoutedRope sheet;
        private readonly RoutedRope halyard;
        private readonly RoutedRope ringtailHalyard;
        private readonly RoutedRope forwardHalyard;
        private readonly RoutedRope ringtailClewTie;
        private readonly RoutedRope[] ties = new RoutedRope[3];

        internal TopsailGaffRopes(TopsailGaffRig rig, SailConnections connections)
        {
            this.rig = rig;
            this.connections = connections;
            var reefRope = connections.reefController.GetComponent<RopeEffect>();
            sheet = Create(
                parent: rig.transform,
                name: "Gaff sheet",
                source: connections.angleControllerMid.GetComponent<RopeEffect>(),
                count: 3
            );
            halyard = Create(
                parent: rig.transform,
                name: "Gaff halyard",
                source: reefRope,
                count: 4
            );
            if (rig.Data.HasRingtail)
            {
                ringtailHalyard = Create(
                    parent: rig.transform,
                    name: "Ringtail halyard",
                    source: reefRope,
                    count: 2
                );
                if (rig.Data.ForwardHalyard.HasValue)
                    forwardHalyard = Create(
                        parent: rig.transform,
                        name: "Ringtail forward halyard",
                        source: reefRope,
                        count: 2
                    );
                ringtailClewTie = Create(
                    parent: rig.transform,
                    name: "Ringtail clew tie",
                    source: reefRope,
                    count: 2
                );
            }
            for (int i = 0; i < ties.Length; i++)
                ties[i] = Create(
                    parent: rig.transform,
                    name: "Gaff luff tie " + i,
                    source: reefRope,
                    count: LuffTie.PointCount
                );
        }

        private readonly List<(LineRenderer line, float width)> lines =
            new List<(LineRenderer, float)>();

        internal void Resize(float scale)
        {
            foreach (var (line, width) in lines)
                line.startWidth = line.endWidth = width * scale;
        }

        private RoutedRope Create(Transform parent, string name, RopeEffect source, int count)
        {
            var root = new GameObject(name: name);
            root.transform.SetParent(parent: parent, worldPositionStays: false);
            var line = root.AddComponent<LineRenderer>();
            var original = source.GetComponent<LineRenderer>();
            line.sharedMaterials = original.sharedMaterials;
            line.startColor = original.startColor;
            line.endColor = original.endColor;
            lines.Add(item: (line, source.ropeWidth));
            line.textureMode = LineTextureMode.Tile;
            line.useWorldSpace = true;
            line.numCornerVertices = line.numCapVertices = 2;
            line.shadowCastingMode = original.shadowCastingMode;
            line.receiveShadows = original.receiveShadows;
            line.positionCount = count;
            return RoutedRope.Attach(line: line);
        }

        internal void Draw()
        {
            var geometry = rig.ClothGeometry;
            bool drawSheet = geometry != null && Bound(controller: connections.angleControllerMid);
            if (drawSheet)
            {
                var start = connections.angleControllerMid.transform.position;
                var end = rig.SheetLineAttachment.position;
                sheet.SetPosition(index: 0, position: start);
                sheet.SetPosition(
                    index: 1,
                    position: Guide(node: connections.midRopeAttachment, start: start, end: end)
                );
                sheet.SetPosition(index: 2, position: end);
            }
            sheet.SetVisible(visible: drawSheet);

            bool drawHalyard = geometry != null && Bound(controller: connections.reefController);
            if (drawHalyard)
            {
                var start = connections.reefController.transform.position;
                var route = rig.HalyardRoute.position;
                halyard.SetPosition(index: 0, position: start);
                halyard.SetPosition(
                    index: 1,
                    position: Guide(node: connections.mastReefAttachment, start: start, end: route)
                );
                halyard.SetPosition(index: 2, position: route);
                halyard.SetPosition(index: 3, position: rig.HalyardTie.position);
            }
            halyard.SetVisible(visible: drawHalyard);
            if (ringtailHalyard)
            {
                var sample = geometry?.Ringtail;
                if (sample.HasValue)
                {
                    var pose = sample.Value;
                    DrawLine(line: ringtailHalyard, start: pose.HalyardStart, end: pose.HalyardEnd);
                    if (forwardHalyard)
                    {
                        var anchors = rig.Data.ForwardHalyard.Value;
                        forwardHalyard.SetPosition(
                            index: 0,
                            position: rig.GaffSpar.TransformPoint(position: anchors.Gaff)
                        );
                        forwardHalyard.SetPosition(
                            index: 1,
                            position: rig.RingtailClub.TransformPoint(position: anchors.Club)
                        );
                    }
                    DrawLine(line: ringtailClewTie, start: pose.ClewTieStart, end: pose.ClewTieEnd);
                }
                ringtailHalyard.SetVisible(visible: sample.HasValue);
                if (forwardHalyard)
                    forwardHalyard.SetVisible(visible: sample.HasValue);
                ringtailClewTie.SetVisible(visible: sample.HasValue);
            }
            if (geometry == null)
                return;
            for (int i = 0; i < ties.Length; i++)
            {
                if (rig.IsStruck)
                {
                    ties[i].SetVisible(visible: false);
                    continue;
                }
                var corner =
                    i == 0 ? geometry.Throat
                    : i == 1 ? geometry.MiddleLuffTie
                    : geometry.Tack;
                ties[i].DrawLuffTie(anchor: rig.Frame, corner: corner);
            }
        }

        private void DrawLine(RoutedRope line, Vector3 start, Vector3 end)
        {
            line.SetPosition(index: 0, position: rig.AssemblyRoot.TransformPoint(position: start));
            line.SetPosition(index: 1, position: rig.AssemblyRoot.TransformPoint(position: end));
        }

        // The mast moves each native controller out of the sail when binding its winch.
        private bool Bound(RopeController controller) =>
            rig.Mast
            && controller
            && controller.gameObject.activeInHierarchy
            && !controller.transform.IsChildOf(parent: rig.transform);

        private static Vector3 Guide(Transform node, Vector3 start, Vector3 end) =>
            node ? node.position : Vector3.Lerp(a: start, b: end, t: 0.5f);
    }
}
