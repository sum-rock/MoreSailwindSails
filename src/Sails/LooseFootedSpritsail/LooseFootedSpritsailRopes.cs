// Draws the family-owned halyard route and three sliding luff ties with native rope materials.
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailRopes
    {
        private readonly LooseFootedSpritsailRig rig;
        private readonly RoutedRope halyard;
        private readonly RoutedRope[] ties = new RoutedRope[3];

        internal LooseFootedSpritsailRopes(LooseFootedSpritsailRig rig, RopeEffect source)
        {
            this.rig = rig;
            halyard = Create(
                parent: rig.transform,
                name: "Spritsail halyard",
                source: source,
                count: 3
            );
            for (int i = 0; i < ties.Length; i++)
                ties[i] = Create(
                    parent: rig.transform,
                    name: "Spritsail luff tie " + i,
                    source: source,
                    count: LuffTie.PointCount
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

        internal void Draw(Transform winch, Transform guide)
        {
            bool routed = winch && guide;
            if (routed)
            {
                halyard.SetPosition(index: 0, position: winch.position);
                halyard.SetPosition(index: 1, position: guide.position);
                halyard.SetPosition(index: 2, position: rig.ReefLineAttachment.position);
            }
            halyard.SetVisible(visible: routed);
            var geometry = rig.ClothGeometry;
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
                    : i == 1 ? geometry.SnotterTie
                    : geometry.Tack;
                ties[i].DrawLuffTie(anchor: rig.Frame, corner: corner);
            }
        }

        internal void Hide()
        {
            halyard.SetVisible(visible: false);
            foreach (var tie in ties)
                tie.SetVisible(visible: false);
        }
    }
}
