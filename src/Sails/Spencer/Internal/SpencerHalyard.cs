// Reeve the native reef control through the mast and gaff blocks to the rising clew.
using MoreSailwindSails.Sails.Utils.LooseFooted;
using MoreSailwindSails.Sails.Utils.Ropes;
using UnityEngine;

namespace MoreSailwindSails.Sails.Spencer
{
    internal sealed class SpencerHalyard : ILooseFootedHalyard
    {
        private readonly SpencerRig rig;
        private readonly RoutedRope fall;
        private readonly LineRenderer line;
        private readonly float width;
        private readonly Vector3[] points = new Vector3[SpencerSheave.PointCount];
        private readonly RoutedRope mastPendant,
            gaffPendant;

        internal SpencerHalyard(SpencerRig rig, RopeEffect source)
        {
            this.rig = rig;
            fall = LooseFootedRopes.Create(
                parent: rig.Frame,
                name: rig.Layout.Halyard.Name,
                source: source,
                count: points.Length
            );
            line = fall.GetComponent<LineRenderer>();
            width = source.ropeWidth;
            mastPendant = Pendant(name: "Mast block pendant");
            gaffPendant = Pendant(name: "Gaff block pendant");
        }

        private RoutedRope Pendant(string name)
        {
            var root = new GameObject(name: name);
            root.transform.SetParent(parent: rig.Frame, worldPositionStays: false);
            var cord = root.AddComponent<LineRenderer>();
            cord.positionCount = 2;
            cord.sharedMaterial = rig.Cord;
            cord.generateLightingData = true;
            cord.startWidth = cord.endWidth = .022f * rig.BaseScale;
            return RoutedRope.AttachLocal(line: cord);
        }

        public void Draw(Transform winch, Transform guide)
        {
            if (!winch || !guide || !rig.Fitted)
            {
                Hide();
                return;
            }
            var data = rig.Data;
            var size = rig.ClothBone.localScale;
            float scale = Mathf.Min(a: size.y, b: size.z);
            float diameter = Mathf.Min(a: width, b: data.SheaveRadius * .6f * scale);
            line.startWidth = line.endWidth = diameter;
            var frame = rig.Frame;
            var lead = frame.InverseTransformPoint(position: guide.position);
            // Keep the upper pendant in mast space as the gaff swings.
            var offset = rig.FixedFrame.TransformVector(vector: Vector3.down + Vector3.back);
            var mast =
                lead
                + frame.InverseTransformVector(vector: offset) * data.Block.BoundsMax.y * scale;
            var gaff = Vector3.Scale(a: data.BlockCenter, b: size);
            var blocks = SpencerSheave.Route(
                points: points,
                winch: frame.InverseTransformPoint(position: winch.position),
                mast: mast,
                gaff: gaff,
                clew: rig.ClewRing.localPosition,
                radius: data.SheaveRadius * scale + diameter * .5f
            );
            Place(
                block: rig.MastBlock,
                center: mast,
                pose: blocks.mast,
                scale: scale,
                eye: lead,
                pendant: mastPendant
            );
            Place(
                block: rig.GaffBlock,
                center: gaff,
                pose: blocks.gaff,
                scale: scale,
                eye: Vector3.Scale(a: rig.ReefLineAttachment.localPosition, b: size),
                pendant: gaffPendant
            );
            var world = frame.localToWorldMatrix;
            for (int i = 0; i < points.Length; i++)
                points[i] = world.MultiplyPoint3x4(point: points[i]);
            fall.SetPositions(positions: points);
            fall.SetVisible(visible: true);
        }

        private void Place(
            Transform block,
            Vector3 center,
            SpencerSheave pose,
            float scale,
            Vector3 eye,
            RoutedRope pendant
        )
        {
            if (!block.gameObject.activeSelf)
                block.gameObject.SetActive(value: true);
            block.localPosition = center;
            block.localRotation = Quaternion.LookRotation(forward: pose.Forward, upwards: pose.Up);
            block.localScale = Vector3.one * scale;
            // Suspend the mast block from the crown of its strop. The spar
            // takes its short pendant on the inboard end of the gaff block pin.
            var axle = block.localRotation * Vector3.right;
            float side = Vector3.Dot(lhs: eye - center, rhs: axle) < 0 ? -1 : 1;
            var reach = rig.Data.Block.BoundsMax;
            var attachment = block == rig.MastBlock ? pose.Up * reach.y : axle * (side * reach.x);
            pendant.Local.SetPosition(index: 0, position: eye);
            pendant.Local.SetPosition(index: 1, position: center + attachment * scale);
            pendant.Local.Visible = true;
            pendant.RefreshLocal();
        }

        public void Hide()
        {
            if (fall)
                fall.SetVisible(visible: false);
            if (rig && rig.MastBlock && rig.MastBlock.gameObject.activeSelf)
                rig.MastBlock.gameObject.SetActive(value: false);
            if (rig && rig.GaffBlock && rig.GaffBlock.gameObject.activeSelf)
                rig.GaffBlock.gameObject.SetActive(value: false);
            HidePendant(mastPendant);
            HidePendant(gaffPendant);
        }

        private static void HidePendant(RoutedRope pendant)
        {
            if (!pendant)
                return;
            pendant.Local.Visible = false;
            pendant.RefreshLocal();
        }
    }
}
