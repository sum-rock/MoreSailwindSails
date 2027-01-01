// Borrows only the native winch controllers, then wires their external references locally.
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.Utils.Prefabs
{
    internal static class SailControllers
    {
        // Brig Jib 110 sheets start at length 1, with left/right stops +16/-16
        // and padding 1. The Flying Sail zeros the stops. Loose-footed families
        // apply configured trim and separate clews only on the template.
        // Full Gaff 15 keeps its two-sided center limit, padding 3, slack multiplier
        // 80 and reverse reef. Both donors supply resistance, weight, wind pull,
        // rope dimensions and line styling. All external rig links are replaced.
        private static T Clone<T>(Sail donor, RopeController original, Sail sail)
            where T : RopeController
        {
            if (!(original is T) || original.transform.parent != donor.transform)
                throw new InvalidOperationException(
                    $"Expected a separate {typeof(T).Name} on sail {donor.prefabIndex}."
                );
            var node = Object.Instantiate(
                original: original.gameObject,
                parent: sail.transform,
                worldPositionStays: false
            );
            node.name = original.name;
            var controller = node.GetComponent<T>();
            var effect = node.GetComponent<RopeEffect>();
            var line = node.GetComponent<LineRenderer>();
            // Both native controllers are leaves with a disabled mesh marker in
            // addition to their working line renderer. Drop any unexpected additions.
            var marker = node.GetComponent<MeshRenderer>();
            var filter = node.GetComponent<MeshFilter>();
            string path = $"{donor.prefabIndex} {donor.name}/{node.name}";
            for (int i = node.transform.childCount - 1; i >= 0; i--)
            {
                var child = node.transform.GetChild(i);
                Plugin.Log.LogWarning($"Unexpected controller child {path}/{child.name}");
                Object.DestroyImmediate(obj: child.gameObject);
            }
            foreach (var component in node.GetComponents<Component>())
            {
                if (
                    component
                    && (
                        component == node.transform
                        || component == controller
                        || component == effect
                        || component == line
                        || component == marker
                        || component == filter
                    )
                )
                    continue;
                Plugin.Log.LogWarning(
                    $"Unexpected controller component at {path}: {component?.GetType().Name ?? "missing script"}"
                );
                if (component)
                    Object.DestroyImmediate(obj: component);
            }
            if (marker)
            {
                marker.enabled = false;
                marker.probeAnchor = null;
                marker.lightProbeProxyVolumeOverride = null;
            }
            if (!effect || !line)
                throw new InvalidOperationException(
                    $"Missing rope effect or line renderer at {path}."
                );
            effect.attachment = null;
            line.positionCount = 0;
            // ClothRope indexes these samples before the first visual refresh.
            for (int i = 0; i < effect.allRopeSections.Count; i++)
                effect.allRopeSections[i] = Vector3.zero;
            line.probeAnchor = null;
            line.lightProbeProxyVolumeOverride = null;
            return controller;
        }

        private static SailConnections Reef(Sail sail, Sail donor)
        {
            var connections = sail.GetComponent<SailConnections>();
            var reef = Clone<RopeControllerSailReef>(
                donor: donor,
                original: donor.GetComponent<SailConnections>().reefController,
                sail: sail
            );
            reef.sail = sail;
            connections.reefController = reef;
            return connections;
        }

        internal static void Paired(Sail sail, Sail donor)
        {
            var connections = Reef(sail: sail, donor: donor);
            var source = donor.GetComponent<SailConnections>();
            var master = sail.GetComponent<JibAngleMaster>();
            var left = Clone<RopeControllerSailAngleJib>(
                donor: donor,
                original: source.angleControllerLeft,
                sail: sail
            );
            var right = Clone<RopeControllerSailAngleJib>(
                donor: donor,
                original: source.angleControllerRight,
                sail: sail
            );
            left.jibAngleMaster = right.jibAngleMaster = master;
            connections.angleControllerLeft = left;
            connections.angleControllerRight = right;
        }

        // Fisherman's sails share a clew and use two independent halyard guides.
        internal static Transform BindJib(
            SailConnections connections,
            Sail donor,
            Transform clew,
            Transform head
        )
        {
            var sheet = SailPrefab.NewNode(name: "Sheet attachment", parent: clew);
            connections.angleControllerLeft.GetComponent<RopeEffect>().attachment = sheet;
            connections.angleControllerRight.GetComponent<RopeEffect>().attachment = sheet;
            var source = donor.GetComponent<SailConnections>();
            var upper = Guide(
                parent: connections.transform,
                source: source.mastReefAttExtension,
                end: head
            );
            var guide = Guide(
                parent: connections.transform,
                source: source.mastReefAttachment,
                end: upper
            );
            connections.mastReefAttachment = guide;
            connections.mastReefAttExtension = upper;
            connections.reefController.GetComponent<RopeEffect>().attachment = guide;
            return sheet;
        }

        private static Transform Guide(Transform parent, Transform source, Transform end)
        {
            var node = SailPrefab.NewNode(name: source.name, parent: parent);
            var original = source.GetComponent<RopeEffect>();
            var rope = node.gameObject.AddComponent<RopeEffect>();
            rope.attachment = end;
            rope.sheet = original.sheet;
            for (int i = 0; i < original.allRopeSections.Count; i++)
                rope.allRopeSections.Add(Vector3.zero);
            rope.ropeWidth = original.ropeWidth;
            rope.curveRate = original.curveRate;
            rope.totalRopeLength = original.totalRopeLength;
            rope.currentRopeLength = original.currentRopeLength;
            var line = node.GetComponent<LineRenderer>();
            var style = source.GetComponent<LineRenderer>();
            line.sharedMaterials = style.sharedMaterials;
            line.startColor = style.startColor;
            line.endColor = style.endColor;
            line.shadowCastingMode = style.shadowCastingMode;
            line.receiveShadows = style.receiveShadows;
            line.textureMode = style.textureMode;
            line.positionCount = 0;
            line.enabled = false;
            return node;
        }

        internal static void Center(Sail sail, Sail donor, Transform sheet, Transform halyard)
        {
            var connections = Reef(sail: sail, donor: donor);
            var source = donor.GetComponent<SailConnections>();
            var mid = Clone<RopeControllerSailAngle>(
                donor: donor,
                original: source.angleControllerMid,
                sail: sail
            );
            mid.sailHinge = sail.GetComponent<HingeJoint>();
            mid.linkedLengthRope = null;
            mid.extraRopes = Array.Empty<RopeEffect>();
            connections.angleControllerMid = mid;
            // Mast positions these guides. TopsailGaffRopes draws both routes.
            connections.midRopeAttachment = Guide(
                parent: sail.transform,
                source: source.midRopeAttachment,
                end: sheet
            );
            connections.mastReefAttachment = Guide(
                parent: sail.transform,
                source: source.mastReefAttachment,
                end: halyard
            );
            mid.GetComponent<RopeEffect>().attachment = connections.midRopeAttachment;
            connections.reefController.GetComponent<RopeEffect>().attachment =
                connections.mastReefAttachment;
            foreach (var rope in sail.GetComponentsInChildren<RopeEffect>(includeInactive: true))
            {
                rope.enabled = false;
                rope.GetComponent<LineRenderer>().enabled = false;
            }
        }

        internal static void Validate(Sail sail)
        {
            var connections = sail.GetComponent<SailConnections>();
            var hinge = sail.GetComponent<HingeJoint>();
            var master = sail.GetComponent<JibAngleMaster>();
            if (
                connections.sail != sail
                || !hinge
                || hinge.connectedBody
                || !connections.colChecker
                || !(connections.reefController is RopeControllerSailReef reef)
                || reef.sail != sail
            )
                throw new InvalidOperationException(
                    $"Invalid sail or reef binding on {sail.name}."
                );
            RequireLocal(reef);
            RequireLocal(connections.colChecker);
            RequireLocal(sail.cloth);
            RequireLocal(sail.windcenter);
            if (connections.midRopeAttachment)
                RequireLocal(connections.midRopeAttachment);
            if (connections.mastReefAttachment)
                RequireLocal(connections.mastReefAttachment);
            if (connections.mastReefAttExtension)
                RequireLocal(connections.mastReefAttExtension);
            if (master)
            {
                if (
                    connections.angleControllerMid
                    || master.sailHinge != hinge
                    || !(connections.angleControllerLeft is RopeControllerSailAngleJib left)
                    || left.jibAngleMaster != master
                    || !(connections.angleControllerRight is RopeControllerSailAngleJib right)
                    || right.jibAngleMaster != master
                    || left.side != RopeControllerSailAngleJib.JibWinch.left
                    || right.side != RopeControllerSailAngleJib.JibWinch.right
                )
                    throw new InvalidOperationException($"Invalid paired sheets on {sail.name}.");
                RequireLocal(left);
                RequireLocal(right);
            }
            else
            {
                if (
                    connections.angleControllerLeft
                    || connections.angleControllerRight
                    || !(connections.angleControllerMid is RopeControllerSailAngle mid)
                    || mid.sailHinge != hinge
                    || mid.linkedLengthRope
                    || mid.extraRopes.Length != 0
                )
                    throw new InvalidOperationException($"Invalid center sheet on {sail.name}.");
                RequireLocal(mid);
            }
            foreach (var rope in sail.GetComponentsInChildren<RopeEffect>(includeInactive: true))
                RequireLocal(rope.attachment);

            void RequireLocal(Component component)
            {
                if (!component || !component.transform.IsChildOf(sail.transform))
                    throw new InvalidOperationException(
                        $"Missing or external rig reference on {sail.name}."
                    );
            }
        }
    }
}
