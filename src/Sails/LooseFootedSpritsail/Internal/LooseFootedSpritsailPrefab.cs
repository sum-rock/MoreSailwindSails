// Builds cut-specific spritsails with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;
using Object = UnityEngine.Object;
using Struck = MoreSailwindSails.Sails.LooseFootedSpritsail.LooseFootedSpritsailStruck;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal static class LooseFootedSpritsailPrefab
    {
        internal const int SourceIndex = 110;
        internal const int FullGaffIndex = 15;
        private static readonly Dictionary<
            int,
            SailDefinition<LooseFootedSpritsailAssetData>
        > definitions = new Dictionary<int, SailDefinition<LooseFootedSpritsailAssetData>>();

        internal static LooseFootedSpritsailAssetData CreateAsset(int prefabIndex) =>
            definitions[prefabIndex].CreateAsset();

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<LooseFootedSpritsailAssetData> definition,
            GameObject existing
        )
        {
            GameObject container = null;
            LooseFootedSpritsailAssets assets = null;
            try
            {
                if (
                    existing
                    && directory.sails.Length > definition.PrefabIndex
                    && directory.sails[definition.PrefabIndex] == existing
                )
                    return existing;
                if (
                    directory.sails.Length > definition.PrefabIndex
                    && directory.sails[definition.PrefabIndex]
                )
                    throw new InvalidOperationException(
                        $"Sail index {definition.PrefabIndex} is occupied; no sail was replaced."
                    );
                var donor = directory.sails[SourceIndex].GetComponent<Sail>();
                var fullGaff = directory.sails[FullGaffIndex].GetComponent<Sail>();
                if (
                    donor.prefabIndex != SourceIndex
                    || fullGaff.prefabIndex != FullGaffIndex
                    || !donor.cloth
                )
                    throw new InvalidOperationException(
                        "Expected brig jib and Full Gaff native donors."
                    );
                var wood = fullGaff
                    .GetComponentsInChildren<MeshRenderer>(includeInactive: true)
                    .First(r => r.name == "boom_gaff")
                    .sharedMaterial;
                var metal = Resources
                    .FindObjectsOfTypeAll<Material>()
                    .First(m => m.name == "metal2");
                var layout = LooseFootedSpritsailLayout.Shared;
                var data = definition.CreateAsset();
                float scale = LooseFootedSpritsailFittingGeometry.BaseScale(
                    data: data,
                    fullGaffHeight: fullGaff.installHeight
                );
                container = new GameObject(name: definition.DisplayName + " Prefabs");
                // Activate the asset owner before making its template container inactive.
                // Unity only sends OnDestroy to components that have been active.
                assets = container.AddComponent<LooseFootedSpritsailAssets>();
                // Sanbuq capture: structure/mast_1 uses dhow_medium_paint. Keep the
                // plate's authored UV islands inside clean mast wood, above the painted band.
                var plateWood = assets.Own(
                    material: new Material(
                        Resources
                            .FindObjectsOfTypeAll<Material>()
                            .First(m => m.name == "dhow_medium_paint")
                    )
                    {
                        name = "Spritsail rotation plate wood",
                        mainTextureScale = new Vector2(x: 0.004f, y: 0.04f),
                        mainTextureOffset = new Vector2(x: 0.945f, y: 0.12f),
                    }
                );
                container.SetActive(value: false);
                container.transform.SetParent(
                    parent: directory.transform,
                    worldPositionStays: false
                );
                var clone = Object.Instantiate(
                    original: donor.gameObject,
                    parent: container.transform,
                    worldPositionStays: false
                );
                clone.name = $"{definition.PrefabIndex} SAIL {definition.DisplayName}";
                clone.transform.localScale = Vector3.one;
                var sail = clone.GetComponent<Sail>();
                sail.prefabIndex = definition.PrefabIndex;
                sail.sailName = definition.DisplayName;
                sail.category = SailCategory.other;
                sail.obsolete = false;
                sail.squareSail = false;
                sail.junkType = false;
                sail.installHeight = fullGaff.installHeight;
                sail.upwindEfficiency = fullGaff.upwindEfficiency;
                sail.currentUnroll = 0;
                var rig = clone.AddComponent<LooseFootedSpritsailRig>();
                rig.Sail = sail;
                var rigging = clone.AddComponent<LooseFootedSpritsailRigging>();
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
                rig.BaseScale = scale;
                rig.BaseLuff = fullGaff.installHeight;
                rig.BaseArea = Area(data: data) * scale * scale;
                rig.Data = data;
                rig.ScaleRoot = sail.cloth.transform.parent;
                rig.ScaleRoot.localPosition = Vector3.zero;
                rig.ScaleRoot.localRotation = Quaternion.identity;
                rig.ScaleRoot.localScale = Vector3.one;
                rig.FlutterAudio = SailFlutterAudio.Configure(sail: sail);
                StripDonor(sail: sail);
                var body = clone.GetComponent<Rigidbody>();
                var gaffBody = fullGaff.GetComponent<Rigidbody>();
                body.mass = gaffBody.mass;
                body.angularDrag = gaffBody.angularDrag;
                sail.windcenter = NewNode(name: "Spritsail wind center", parent: rig.ScaleRoot);
                var clothMaterial = assets.Own(
                    material: new Material(
                        donor.cloth.GetComponent<SkinnedMeshRenderer>().sharedMaterial
                    )
                );
                clothMaterial.name = definition.DisplayName + " Plain Cloth";
                rig.Canvas = assets.Canvas(panel: data.Panel);
                clothMaterial.mainTexture = rig.Canvas;
                clothMaterial.mainTextureScale = Vector2.one;
                clothMaterial.mainTextureOffset = Vector2.zero;
                clothMaterial.color = directory.sailColors[11];
                sail.activeColor = 11;
                rig.TemplateMaterial = clothMaterial;
                rig.Frame = NewNode(name: "Mast fitting frame", parent: sail.transform);
                rig.ClothBone = NewNode(name: "Neutral cloth", parent: rig.Frame);
                rig.Sprit = NewNode(name: "Sprit", parent: rig.Frame);
                rig.SnotterAssembly = NewNode(name: "Snotter and mounting rod", parent: rig.Frame);
                rig.RotationPlate = NewNode(name: "Rotation plate", parent: sail.transform);
                var clothMesh = CreateMesh(
                    assets: assets,
                    name: "Spritsail cloth",
                    data: data.Sail
                );
                var panelUv = new Vector2[data.Canvas.Length];
                for (int i = 0; i < panelUv.Length; i++)
                    panelUv[i] = new Vector2(
                        x: data.Canvas[i].x,
                        y: data.Canvas[i].y / SpritsailPanel.Height
                    );
                clothMesh.uv = panelUv;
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
                if (data.Spar.Vertices != null)
                {
                    rig.Spar = NewNode(name: "Topsail spar", parent: rig.ClothBone);
                    AddHardware(
                        assets: assets,
                        node: rig.Spar,
                        data: data.Spar,
                        wood: wood,
                        metal: metal
                    );
                }
                AddHardware(
                    assets: assets,
                    node: rig.Sprit,
                    data: data.Sprit,
                    wood: wood,
                    metal: metal
                );
                AddHardware(
                    assets: assets,
                    node: rig.SnotterAssembly,
                    data: data.SnotterAssembly,
                    wood: wood,
                    metal: metal
                );
                AddHardware(
                    assets: assets,
                    node: rig.RotationPlate,
                    data: data.RotationPlate,
                    wood: plateWood,
                    metal: metal
                );
                var finishes = new Dictionary<LooseFootedSpritsailMaterial, Material>();
                var shader = Shader.Find("Standard") ?? clothMaterial.shader;
                foreach (var finish in data.Palette)
                {
                    var color = finish.Color;
                    var material = assets.Own(material: new Material(shader));
                    material.name = "Spritsail " + finish.Material;
                    material.color = new Color(r: color.x, g: color.y, b: color.z).gamma;
                    if (material.HasProperty("_Metallic"))
                        material.SetFloat("_Metallic", finish.Metallic);
                    if (material.HasProperty("_Glossiness"))
                        material.SetFloat("_Glossiness", finish.Smoothness);
                    finishes.Add(key: finish.Material, value: material);
                }
                rig.Cord = finishes[LooseFootedSpritsailMaterial.Black];
                rig.Hemp = finishes[LooseFootedSpritsailMaterial.Hemp];
                rig.Struck = NewNode(name: "Struck sail and sprit", parent: rig.Frame);
                rig.Fittings = data.Fittings.Select(Fitting).ToArray();
                rig.Stowed = Struck.Fittings.Select(Fitting).ToArray();
                Transform Fitting(SpritsailFitting fitting)
                {
                    // Direct parenting preserves the yard's full transform under nonuniform resizing.
                    var parent = rig.Frame;
                    switch (fitting.Kind)
                    {
                        case SpritsailMount.Sprit:
                            parent = rig.Sprit;
                            break;
                        case SpritsailMount.Yard:
                            parent = rig.Spar;
                            break;
                        case SpritsailMount.Collar:
                            parent = rig.SnotterAssembly;
                            break;
                        case SpritsailMount.Bundle:
                            parent = rig.Struck;
                            break;
                    }
                    var node = NewNode(name: fitting.Name, parent: parent);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh = CreateMesh(
                        assets: assets,
                        name: fitting.Name,
                        data: fitting.Mesh
                    );
                    node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = fitting
                        .Mesh.Materials.Select(m => finishes[m])
                        .ToArray();
                    node.gameObject.SetActive(value: false);
                    return node;
                }
                var black = assets.Own(material: new Material(clothMaterial));
                black.name = "Spritsail black ties";
                black.color = Color.black;
                black.mainTexture = Texture2D.whiteTexture;
                rig.StruckClothMaterialIndex = Array.IndexOf(
                    array: Struck.Mesh.Materials,
                    value: LooseFootedSpritsailMaterial.Cloth
                );
                var bundle = CreateMesh(
                    assets: assets,
                    name: "Struck spritsail",
                    data: Struck.Mesh
                );
                // The struck cloth shares the dye but has no set-sail panel layout.
                var bundleUv = Struck.Mesh.UV.ToArray();
                foreach (int index in Struck.Mesh.SubmeshTriangles[rig.StruckClothMaterialIndex])
                    bundleUv[index] = new Vector2(.5f, .5f);
                bundle.uv = bundleUv;
                rig.Struck.gameObject.AddComponent<MeshFilter>().sharedMesh = bundle;
                rig.StruckRenderer = rig.Struck.gameObject.AddComponent<MeshRenderer>();
                rig.StruckRenderer.sharedMaterials = Struck
                    .Mesh.Materials.Select(m =>
                        m == LooseFootedSpritsailMaterial.Cloth ? clothMaterial
                        : m == LooseFootedSpritsailMaterial.Metal ? metal
                        : m == LooseFootedSpritsailMaterial.Black ? black
                        : wood
                    )
                    .ToArray();
                rig.StruckRenderer.enabled = false;
                rig.SpritRenderer = rig.Sprit.GetComponent<MeshRenderer>();
                var hardware = layout.Hardware;
                rig.ReefLineAttachment = NewNode(
                    name: hardware.ReefAttachment.Name,
                    parent: AttachmentParent(rig: rig, parent: hardware.ReefAttachment.Parent)
                );
                rig.ReefLineAttachment.localPosition = data.ReefLineAttachment;
                rig.SheetLineAttachment = NewNode(
                    name: hardware.SheetAttachment.Name,
                    parent: AttachmentParent(rig: rig, parent: hardware.SheetAttachment.Parent)
                );
                rig.SheetLineAttachment.localPosition = data.SheetLineAttachment;
                ConfigureSheet(controller: rigging.Left, rigging: rigging);
                ConfigureSheet(controller: rigging.Right, rigging: rigging);
                var colorReference = NewNode(
                    name: "Furled color reference",
                    parent: sail.transform
                );
                rig.ColorReference = colorReference.gameObject.AddComponent<MeshRenderer>();
                rig.ColorReference.sharedMaterial = clothMaterial;
                rig.ColorReference.enabled = false;
                sail.GetComponent<ReefEffectAnimUniversal>().furledSail = rig.ColorReference;
                ConfigureCollision(rig: rig);
                definitions[definition.PrefabIndex] = definition;
                clone.SetActive(value: true);
                if (directory.sails.Length <= definition.PrefabIndex)
                    Array.Resize(array: ref directory.sails, newSize: definition.PrefabIndex + 1);
                directory.sails[definition.PrefabIndex] = clone;
                Plugin.Log.LogInfo(
                    $"Registered {definition.DisplayName}: index={definition.PrefabIndex}, base luff={sail.installHeight:F2}m, native sheets, brailing and propulsion."
                );
                return clone;
            }
            catch (Exception error)
            {
                if (assets)
                    assets.Release();
                if (container)
                    Object.Destroy(obj: container);
                Plugin.Log.LogError($"Could not register {definition.DisplayName}: {error}");
                return null;
            }
        }

        private static float Area(LooseFootedSpritsailAssetData data)
        {
            float area = 0;
            foreach (var triangles in data.Sail.SubmeshTriangles)
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = data.Sail.Vertices[triangles[i]];
                    var b = data.Sail.Vertices[triangles[i + 1]];
                    var c = data.Sail.Vertices[triangles[i + 2]];
                    area += Vector3.Cross(lhs: b - a, rhs: c - a).magnitude / 2;
                }
            return area;
        }

        private static void StripDonor(Sail sail)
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

        private static Transform AttachmentParent(LooseFootedSpritsailRig rig, string parent)
        {
            switch (parent)
            {
                case "Sprit":
                    return rig.Sprit;
                case "ClothBone":
                    return rig.ClothBone;
                case "SheetAttachment":
                    return rig.SheetLineAttachment;
                default:
                    throw new ArgumentException($"Unknown spritsail attachment parent '{parent}'.");
            }
        }

        private static void ConfigureSheet(
            RopeControllerSailAngleJib controller,
            LooseFootedSpritsailRigging rigging
        )
        {
            controller.jibAngleMaster = rigging.AngleMaster;
            // Start 20% pulled in to avoid the fully eased deployment reported with Sail Damage.
            controller.currentLength = 0.8f;
            controller.enabled = true;
            var rope = controller.GetComponent<RopeEffect>();
            // RopeEffect rotates its endpoint to draw slack. Give each sheet its own
            // endpoint at the clew so neither changes the other's rope frame.
            var sheet = LooseFootedSpritsailLayout.Shared.Sheet;
            rope.attachment = NewNode(
                name: controller.side + " " + sheet.Name,
                parent: AttachmentParent(rig: rigging.Rig, parent: sheet.Parent)
            );
            rope.sheet = false;
            rope.jibSheet = true;
            rope.enabled = true;
            rope.currentRopeLength = rope.totalRopeLength = 1;
        }

        private static Transform NewNode(string name, Transform parent)
        {
            var node = new GameObject(name: name).transform;
            node.SetParent(parent: parent, worldPositionStays: false);
            return node;
        }

        private static Mesh CreateMesh(
            LooseFootedSpritsailAssets assets,
            string name,
            LooseFootedSpritsailMeshPart data
        )
        {
            var mesh = assets.Own(mesh: new Mesh { name = name });
            mesh.vertices = data.Vertices;
            mesh.normals = data.Normals;
            if (data.UV != null)
                mesh.uv = data.UV;
            mesh.subMeshCount = data.SubmeshTriangles.Length;
            for (int i = 0; i < data.SubmeshTriangles.Length; i++)
                mesh.SetTriangles(triangles: data.SubmeshTriangles[i], submesh: i);
            if (data.UV != null)
                mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddHardware(
            LooseFootedSpritsailAssets assets,
            Transform node,
            LooseFootedSpritsailMeshPart data,
            Material wood,
            Material metal
        )
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = CreateMesh(
                assets: assets,
                name: node.name,
                data: data
            );
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = data
                .Materials.Select(m => m == LooseFootedSpritsailMaterial.Metal ? metal : wood)
                .ToArray();
        }

        private static void ConfigureCollision(LooseFootedSpritsailRig rig)
        {
            var root = NewNode(name: "Spritsail installation clearance", parent: rig.transform);
            var checker = root.gameObject.AddComponent<ShipyardSailColChecker>();
            checker.startMinAngle = -85;
            checker.startMaxAngle = 85;
            rig.Sail.GetComponent<SailConnections>().colChecker = checker;
            var node = NewNode(name: "Sprit clearance", parent: root);
            rig.CollisionBox = node.gameObject.AddComponent<BoxCollider>();
            rig.CollisionBox.isTrigger = true;
        }
    }
}
