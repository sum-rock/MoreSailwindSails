// Draws the halyard tail and sliding luff ties with the native rope material.
using MoreSailwindSails.Visuals;
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff
{
    internal sealed class GaffRopes
    {
        private readonly GaffRig rig;
        private readonly RopeEffect reefRope;
        private readonly RoutedRope halyardTail;
        private readonly RoutedRope[] ties = new RoutedRope[3];

        internal GaffRopes(GaffRig rig, RopeEffect source)
        {
            this.rig = rig;
            reefRope = source;
            halyardTail = Create(
                parent: rig.transform,
                name: "Gaff halyard tail",
                source: source,
                count: 2
            );
            for (int i = 0; i < ties.Length; i++)
                ties[i] = Create(
                    parent: rig.transform,
                    name: "Gaff luff tie " + i,
                    source: source,
                    count: 19
                );
        }

        private static RoutedRope Create(
            Transform parent,
            string name,
            RopeEffect source,
            int count
        )
        {
            var root = new GameObject(name: name);
            root.transform.SetParent(parent: parent, worldPositionStays: false);
            var line = root.AddComponent<LineRenderer>();
            var original = source.GetComponent<LineRenderer>();
            line.sharedMaterials = original.sharedMaterials;
            line.startColor = original.startColor;
            line.endColor = original.endColor;
            line.startWidth = line.endWidth = source.ropeWidth;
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
            bool drawHalyard = geometry != null && reefRope && reefRope.isActiveAndEnabled;
            if (drawHalyard)
            {
                halyardTail.SetPosition(index: 0, position: rig.HalyardRoute.position);
                halyardTail.SetPosition(index: 1, position: rig.HalyardTie.position);
            }
            halyardTail.SetVisible(visible: drawHalyard);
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
                float radius = Mathf.Max(a: 0.01f, b: -corner.z);
                ties[i].SetPosition(index: 0, position: rig.Frame.TransformPoint(position: corner));
                // Circumscribe the mast so straight rope segments do not cut through its surface.
                float ringRadius = radius / Mathf.Cos(f: Mathf.PI / 16);
                for (int segment = 0; segment <= 16; segment++)
                {
                    float angle = segment * Mathf.PI / 8;
                    var point = new Vector3(
                        x: Mathf.Sin(f: angle) * ringRadius,
                        y: corner.y,
                        z: -Mathf.Cos(f: angle) * ringRadius
                    );
                    ties[i]
                        .SetPosition(
                            index: segment + 1,
                            position: rig.Frame.TransformPoint(position: point)
                        );
                }
                ties[i]
                    .SetPosition(index: 18, position: rig.Frame.TransformPoint(position: corner));
                ties[i].SetVisible(visible: true);
            }
        }
    }
}
