// Draws the family-owned halyard route with native rope materials.
using System;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailRopes
    {
        private readonly LooseFootedSpritsailRig rig;
        private readonly BoundRope halyard;
        private Transform winch;
        private Transform guide;
        internal readonly bool UsesGuide;

        internal LooseFootedSpritsailRopes(
            LooseFootedSpritsailRig rig,
            LooseFootedSpritsailLayout layout,
            RopeEffect source
        )
        {
            this.rig = rig;
            UsesGuide = layout.UsesGuide;
            var line = layout.Halyard;
            halyard = new BoundRope(
                rope: Create(
                    parent: rig.transform,
                    name: line.Name,
                    source: source,
                    count: line.Anchors.Length
                ),
                definition: line,
                resolve: Resolve,
                visible: () => winch && (!UsesGuide || guide),
                prepare: null
            );
        }

        private Func<Vector3> Resolve(string anchor, int index)
        {
            switch (anchor)
            {
                case "ReefController":
                    return () => winch.position;
                case "MastGuide":
                    return () => guide.position;
                case "ReefAttachment":
                    return () => rig.ReefLineAttachment.position;
                default:
                    throw new ArgumentException($"Unknown halyard anchor {anchor} at {index}.");
            }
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
            this.winch = winch;
            this.guide = guide;
            halyard.Draw();
        }

        internal void Hide() => Draw(winch: null, guide: null);
    }
}
