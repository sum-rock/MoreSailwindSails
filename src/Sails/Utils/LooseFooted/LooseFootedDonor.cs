// Configures paired sheet trim, authored endpoints and cloth for loose-footed sails.
using System;
using MoreSailwindSails.Sails.Utils.Prefabs;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;
using static MoreSailwindSails.Sails.Utils.Prefabs.SailPrefab;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    internal static class LooseFootedDonor
    {
        internal static LooseFootedRigging ConfigureControls(LooseFootedRig rig, Sail sail)
        {
            rig.Sail = sail;
            var rigging = sail.gameObject.AddComponent<LooseFootedRigging>();
            rigging.Rig = rig;
            var connections = sail.GetComponent<SailConnections>();
            rigging.Connections = connections;
            rigging.AngleMaster = sail.GetComponent<JibAngleMaster>();
            if (!rigging.Left || !rigging.Right || !rigging.Reef || !rigging.AngleMaster)
                throw new InvalidOperationException(
                    "Expected native jib sheet and reef controllers."
                );
            rigging.AngleMaster.enabled = false;
            rigging.Left.gameObject.SetActive(value: false);
            rigging.Right.gameObject.SetActive(value: false);
            rigging.Reef.gameObject.SetActive(value: false);
            rigging.Reef.reverseReefing = false;
            rigging.Reef.enabled = true;
            rigging.Reef.GetComponent<RopeEffect>().enabled = false;
            rigging.Reef.GetComponent<LineRenderer>().enabled = false;
            return rigging;
        }

        internal static Material ConfigureCanvas(
            LooseFootedRig rig,
            SailResources resources,
            Sail donor,
            PrefabsDirectory directory,
            Texture2D canvas
        )
        {
            var sail = rig.Sail;
            var clothMaterial = resources.Own(
                material: new Material(SailMaterials.Cloth(source: donor))
            );
            clothMaterial.name = sail.sailName + " Plain Cloth";
            rig.Canvas = canvas;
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

        internal static void ConfigureSheet(
            RopeControllerSailAngleJib controller,
            LooseFootedRigging rigging
        )
        {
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
    }
}
