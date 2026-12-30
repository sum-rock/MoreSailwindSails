// Routes native control ropes and fits the authored lines and hoops to the rendered cloth.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Sails.Utils.Fitting;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;
using Struck = MoreSailwindSails.Sails.TopsailGaff.Bakes.TopsailGaffStruckBakedAsset;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffRopes
    {
        private readonly TopsailGaffRig rig;
        internal readonly TopsailGaffMastFittings MastFittings;
        private Vector3[] lastCloth;
        private readonly SailConnections connections;
        private readonly BoundRope sheet;
        private readonly BoundRope halyard;
        private readonly RoutedRope ringtailHalyard;
        private readonly RoutedRope forwardHalyard;
        private readonly RoutedRope ringtailClewTie;
        private readonly LocalRopeRoute[] routes;
        private readonly List<RoutedRope> details = new List<RoutedRope>();
        private readonly LocalRopeRoute[] seizings;

        internal TopsailGaffRopes(TopsailGaffRig rig, SailConnections connections)
        {
            this.rig = rig;
            MastFittings = new TopsailGaffMastFittings(rig: rig);
            this.connections = connections;
            var reefRope = connections.reefController.GetComponent<RopeEffect>();
            var layout = TopsailGaffRigging.Layout;
            sheet = Bind(line: layout.Sheet, prepare: PlaceSheetBlock);
            halyard = Bind(line: layout.Halyard);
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
            routes = new LocalRopeRoute[rig.Data.Routes.Length];
            for (int i = 0; i < routes.Length; i++)
            {
                var route = rig.Data.Routes[i];
                routes[i] = Detail(
                    name: route.Name,
                    count: route.Points.Length,
                    width: route.Width
                );
            }
            seizings = new LocalRopeRoute[rig.Hoops.Length];
            for (int i = 0; i < seizings.Length; i++)
                seizings[i] = Detail(name: "Hoop seizing " + i, count: 2, width: 0.018f);
        }

        private LocalRopeRoute Detail(string name, int count, float width)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent: rig.Frame, worldPositionStays: false);
            var line = root.AddComponent<LineRenderer>();
            line.sharedMaterial = rig.Cord;
            line.generateLightingData = true;
            line.positionCount = count;
            line.numCornerVertices = 2;
            lines.Add(item: (line, width));
            var rope = RoutedRope.AttachLocal(line: line);
            details.Add(item: rope);
            return rope.Local;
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

        private BoundRope Bind(RopeDefinition line, Action<bool> prepare = null)
        {
            var source =
                line.Material == "Angle"
                    ? connections.angleControllerMid
                    : connections.reefController;
            bool angle = line.Visibility == "AngleBound";
            return new BoundRope(
                rope: Create(
                    parent: rig.transform,
                    name: line.Name,
                    source: source.GetComponent<RopeEffect>(),
                    count: line.Anchors.Length
                ),
                definition: line,
                resolve: Resolve,
                visible: () =>
                    rig.ClothGeometry != null
                    && Bound(
                        controller: angle
                            ? connections.angleControllerMid
                            : connections.reefController
                    ),
                prepare: prepare
            );
        }

        private Func<Vector3> Resolve(string anchor, int index)
        {
            switch (anchor)
            {
                case "AngleController":
                    return () => connections.angleControllerMid.transform.position;
                case "ReefController":
                    return () => connections.reefController.transform.position;
                case "MastGuide":
                    return () =>
                        Guide(
                            node: connections.mastReefAttachment,
                            start: connections.reefController.transform.position,
                            end: rig.HalyardRoute.position
                        );
                case "HalyardRoute":
                    return () => rig.HalyardRoute.position;
                case "HalyardTie":
                    return () => rig.HalyardTie.position;
                case "SheetBlock":
                case "Boom":
                    var parent = anchor == "Boom" ? rig.Boom : rig.SheetBlock;
                    var point = rig.Data.SheetPath[index];
                    return () => parent.TransformPoint(position: point);
                default:
                    throw new ArgumentException($"Unknown gaff anchor '{anchor}'.");
            }
        }

        private void PlaceSheetBlock(bool visible)
        {
            rig.SheetBlock.gameObject.SetActive(value: visible);
            if (visible)
                rig.SheetBlock.position = Guide(
                    node: connections.midRopeAttachment,
                    start: connections.angleControllerMid.transform.position,
                    end: rig.SheetLineAttachment.position
                );
        }

        internal void Draw()
        {
            // The sail can swing past the fixed pins even with no cloth flutter.
            if (lastCloth != null && rig.Mast && MastFittings.Refresh())
                DrawDetails(cloth: lastCloth, geometry: rig.ClothGeometry);
            foreach (var detail in details)
                detail.RefreshLocal();
            var geometry = rig.ClothGeometry;
            sheet.Draw();
            halyard.Draw();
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
        }

        internal void DrawDetails(Vector3[] cloth, TopsailGaffClothGeometry geometry)
        {
            bool struck = rig.IsStruck;
            var paths = struck ? Struck.Routes : rig.Data.Routes;
            // Keep the detail lines in the mast frame so ship motion needs no vertex updates.
            var spar = MastMeasurement.RelativeMatrix(
                node: struck ? rig.StruckFittings : rig.GaffSpar,
                parent: rig.Frame
            );
            lastCloth = cloth;
            MastFittings.Refresh();
            var pins = MastMeasurement.RelativeMatrix(node: rig.PinRails, parent: rig.Frame);
            var sail = MastMeasurement.RelativeMatrix(node: rig.AssemblyRoot, parent: rig.Frame);
            for (int i = 0; i < routes.Length; i++)
            {
                var path = paths[i];
                var line = routes[i];
                line.Visible = struck || path.Corner < 0 || geometry.TopsailVisible;
                if (!line.Visible)
                    continue;
                for (int j = 0; j < path.Points.Length; j++)
                {
                    var anchor = path.Anchors[j];
                    var point =
                        anchor == 'C'
                            ? sail.MultiplyPoint3x4(
                                point: cloth[rig.Data.TopsailVertexStart + path.Corner]
                            )
                        : anchor == 'M' ? MastFittings.Lead(route: i, point: path.Points[j])
                        : (anchor == 'P' ? pins : spar).MultiplyPoint3x4(point: path.Points[j]);
                    line.SetPosition(index: j, position: point);
                }
            }
            for (int i = 0; i < seizings.Length; i++)
            {
                int index = rig.Data.HoopVertices[i];
                var hoop = rig.Hoops[i];
                var line = seizings[i];
                line.Visible = !struck && index < geometry.VisibleVertexCount;
                hoop.gameObject.SetActive(value: line.Visible);
                if (!line.Visible)
                    continue;
                var point = sail.MultiplyPoint3x4(point: cloth[index]);
                if (index < rig.Data.TopsailVertexStart)
                {
                    hoop.localPosition = Vector3.up * point.y;
                    hoop.localScale = rig.BoomJaws.localScale;
                }
                else
                    MastFittings.Place(node: hoop, height: point.y, verticalScale: 0);
                var direction = Vector3
                    .ProjectOnPlane(
                        vector: point - hoop.localPosition,
                        planeNormal: hoop.localRotation * Vector3.up
                    )
                    .normalized;
                line.SetPosition(
                    index: 0,
                    position: hoop.localPosition + direction * (0.177f * hoop.localScale.x)
                );
                line.SetPosition(index: 1, position: point);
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
