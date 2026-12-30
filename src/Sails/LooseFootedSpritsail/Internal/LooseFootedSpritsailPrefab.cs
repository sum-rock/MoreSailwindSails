// Builds cut-specific spritsails with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using UnityEngine;
using static MoreSailwindSails.Sails.Utils.LooseFooted.LooseFootedDonor;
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
            LooseFootedAssets assets = null;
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
                var layout = LooseFootedLayout.Spritsail;
                var data = definition.CreateAsset();
                float scale = LooseFootedSpritsailFittingGeometry.BaseScale(
                    data: data,
                    fullGaffHeight: fullGaff.installHeight
                );
                container = new GameObject(name: definition.DisplayName + " Prefabs");
                // Activate the asset owner before making its template container inactive.
                // Unity only sends OnDestroy to components that have been active.
                assets = container.AddComponent<LooseFootedAssets>();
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
                var rigging = ConfigureControls(rig: rig, sail: sail);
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
                var clothMaterial = ConfigureCanvas(
                    rig: rig,
                    assets: assets,
                    donor: donor,
                    directory: directory,
                    panel: data.Panel
                );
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
                        y: data.Canvas[i].y / CanvasPanel.Height
                    );
                clothMesh.uv = panelUv;
                BindCloth(rig: rig, clothMesh: clothMesh);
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

        private static Mesh CreateMesh(
            LooseFootedAssets assets,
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
            LooseFootedAssets assets,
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
