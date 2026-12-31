// Preserves native controller identities while replacing the jib visuals and sheet endpoints.
using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    internal static class LooseFootedDonor
    {
        internal static LooseFootedRigging ConfigureControls(LooseFootedRig rig, Sail sail)
        {
            var clone = sail.gameObject;
            rig.Sail = sail;
            var rigging = clone.AddComponent<LooseFootedRigging>();
            rigging.Rig = rig;
            var connections = sail.GetComponent<SailConnections>();
            rigging.Connections = connections;
            rigging.AngleMaster = clone.GetComponent<JibAngleMaster>();
            if (!rigging.Left || !rigging.Right || !rigging.Reef || !rigging.AngleMaster)
                throw new InvalidOperationException(
                    "Expected native jib sheet and reef controllers."
                );
            rigging.AngleMaster.sailHinge = clone.GetComponent<HingeJoint>();
            rigging.AngleMaster.enabled = false;
            rigging.Left.gameObject.SetActive(value: false);
            rigging.Right.gameObject.SetActive(value: false);
            rigging.Reef.gameObject.SetActive(value: false);
            rigging.Reef.sail = sail;
            rigging.Reef.reverseReefing = false;
            rigging.Reef.enabled = true;
            rigging.Reef.GetComponent<RopeEffect>().enabled = false;
            return rigging;
        }

        internal static void ApplyCanvas(Mesh mesh, Vector2[] canvas)
        {
            var panelUv = new Vector2[canvas.Length];
            for (int i = 0; i < panelUv.Length; i++)
                panelUv[i] = new Vector2(x: canvas[i].x, y: canvas[i].y / CanvasPanel.Height);
            mesh.uv = panelUv;
            mesh.RecalculateTangents();
        }

        internal static void BindCloth(LooseFootedRig rig, Mesh clothMesh, Vector2[] canvas)
        {
            ApplyCanvas(mesh: clothMesh, canvas: canvas);
            var sail = rig.Sail;
            var clothMaterial = rig.TemplateMaterial;
            var weights = new BoneWeight[clothMesh.vertexCount];
            for (int i = 0; i < weights.Length; i++)
                weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
            clothMesh.boneWeights = weights;
            clothMesh.bindposes = new[] { Matrix4x4.identity };
            var renderer = sail.cloth.GetComponent<SkinnedMeshRenderer>();
            sail.cloth.enabled = false;
            Object.DestroyImmediate(obj: sail.cloth);
            renderer.sharedMesh = clothMesh;
            renderer.bones = new[] { rig.ClothBone };
            renderer.rootBone = rig.ClothBone;
            renderer.sharedMaterial = clothMaterial;
            renderer.enabled = true;
            renderer.updateWhenOffscreen = true;
            sail.cloth = renderer.gameObject.AddComponent<Cloth>();
            sail.cloth.enabled = false;
            sail.cloth.coefficients = new ClothSkinningCoefficient[clothMesh.vertexCount];
        }

        internal static Material ConfigureCanvas(
            LooseFootedRig rig,
            LooseFootedAssets assets,
            Sail donor,
            PrefabsDirectory directory,
            CanvasPanel panel
        )
        {
            var sail = rig.Sail;
            var clothMaterial = assets.Own(
                material: new Material(
                    donor.cloth.GetComponent<SkinnedMeshRenderer>().sharedMaterial
                )
            );
            clothMaterial.name = sail.sailName + " Plain Cloth";
            rig.Canvas = assets.Canvas(panel: panel);
            clothMaterial.mainTexture = rig.Canvas;
            clothMaterial.mainTextureScale = Vector2.one;
            clothMaterial.mainTextureOffset = Vector2.zero;
            clothMaterial.color = directory.sailColors[11];
            sail.activeColor = 11;
            rig.TemplateMaterial = clothMaterial;
            rig.Frame = NewNode(name: "Mast fitting frame", parent: sail.transform);
            rig.ClothBone = NewNode(name: "Neutral cloth", parent: rig.Frame);
            return clothMaterial;
        }

        internal static void StripDonor(Sail sail)
        {
            foreach (var renderer in sail.GetComponentsInChildren<Renderer>(includeInactive: true))
                renderer.enabled = false;
            foreach (var collider in sail.GetComponentsInChildren<Collider>(includeInactive: true))
                collider.enabled = false;
            foreach (var animator in sail.GetComponentsInChildren<Animator>(includeInactive: true))
                animator.enabled = false;
            foreach (var wind in sail.GetComponentsInChildren<WindCloth>(includeInactive: true))
                wind.enabled = false;
            foreach (
                var sound in sail.GetComponentsInChildren<SailFlapAudio>(includeInactive: true)
            )
                Object.DestroyImmediate(obj: sound);
            foreach (var sound in sail.GetComponentsInChildren<AudioSource>(includeInactive: true))
                sound.enabled = false;
            var reef = sail.GetComponent<ReefEffectAnimUniversal>();
            reef.enabled = false;
            var connections = sail.GetComponent<SailConnections>();
            if (connections.angleControllerMid)
                Object.DestroyImmediate(obj: connections.angleControllerMid.gameObject);
            foreach (
                var attachment in new[]
                {
                    connections.midRopeAttachment,
                    connections.mastReefAttachment,
                    connections.mastReefAttExtension,
                }
            )
                if (attachment)
                    Object.DestroyImmediate(obj: attachment.gameObject);
            // Keep native controller identities for mast binding, save/load and SailInfo.
            connections.angleControllerMid = null;
            connections.midRopeAttachment =
                connections.mastReefAttachment =
                connections.mastReefAttExtension =
                    null;
            if (connections.colChecker)
                Object.DestroyImmediate(obj: connections.colChecker.gameObject);
            var shadow = sail.GetComponentInChildren<SailShadowCol>(includeInactive: true);
            if (shadow)
                shadow.gameObject.SetActive(value: false);
            var body = sail.GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
        }

        internal static void ConfigureSheet(
            RopeControllerSailAngleJib controller,
            LooseFootedRigging rigging
        )
        {
            controller.jibAngleMaster = rigging.AngleMaster;
            // Only initialize the prefab. Native winch loading restores the player's trim.
            controller.currentLength = rigging.Rig.Family.InitialSheetLength(
                donorLength: controller.currentLength
            );
            controller.enabled = true;
            var rope = controller.GetComponent<RopeEffect>();
            // RopeEffect rotates its endpoint to draw slack. Give each sheet its own
            // endpoint at the clew so neither changes the other's rope frame.
            var sheet = rigging.Rig.Layout.Sheet;
            rope.attachment = NewNode(
                name: controller.side + " " + sheet.Name,
                parent: rigging.Rig.SheetLineAttachment
            );
            rope.sheet = false;
            rope.jibSheet = true;
            rope.enabled = true;
            rope.currentRopeLength = rope.totalRopeLength = 1;
        }

        internal static Transform NewNode(string name, Transform parent)
        {
            var node = new GameObject(name: name).transform;
            node.SetParent(parent: parent, worldPositionStays: false);
            return node;
        }
    }
}
