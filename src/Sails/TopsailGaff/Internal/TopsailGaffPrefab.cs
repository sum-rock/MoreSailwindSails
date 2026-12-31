// Builds cut-specific gaffs with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal static class TopsailGaffPrefab
    {
        internal const int FullGaffIndex = 15;
        private static readonly Dictionary<int, TopsailGaffAssetData> bakedAssets =
            new Dictionary<int, TopsailGaffAssetData>();

        internal static TopsailGaffAssetData GetAsset(int prefabIndex) => bakedAssets[prefabIndex];

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<TopsailGaffAssetData> definition,
            GameObject existing
        )
        {
            GameObject container = null;
            TopsailGaffAssets assets = null;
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
                var fullGaff = directory.sails[FullGaffIndex].GetComponent<Sail>();
                if (fullGaff.prefabIndex != FullGaffIndex || !fullGaff.cloth)
                    throw new InvalidOperationException("Expected native Full Gaff donor.");
                var data = definition.CreateAsset();
                var layout = TopsailGaffLayout.Shared;
                layout.Validate(sheetPoints: data.SheetPath.Length);
                var hardware = layout.Hardware;
                container = new GameObject(name: definition.DisplayName + " Prefabs");
                // Activate the asset owner before making its template container inactive.
                // Unity only sends OnDestroy to components that have been active.
                assets = container.AddComponent<TopsailGaffAssets>();
                container.SetActive(value: false);
                container.transform.SetParent(
                    parent: directory.transform,
                    worldPositionStays: false
                );
                var clone = Object.Instantiate(
                    original: fullGaff.gameObject,
                    parent: container.transform,
                    worldPositionStays: false
                );
                clone.name = $"{definition.PrefabIndex} SAIL {definition.DisplayName}";
                clone.transform.localScale = Vector3.one;
                var sail = clone.GetComponent<Sail>();
                sail.prefabIndex = definition.PrefabIndex;
                sail.sailName = definition.DisplayName;
                var rig = clone.AddComponent<TopsailGaffRig>();
                rig.Family.Apply(sail: sail, donor: fullGaff);
                sail.obsolete = false;
                sail.squareSail = false;
                sail.junkType = false;
                float scale = TopsailGaffFittingGeometry.BaseScale(
                    data: data,
                    baseHeight: sail.installHeight
                );
                sail.currentUnroll = 0;
                rig.Sail = sail;
                var connections = clone.GetComponent<SailConnections>();
                if (
                    !(connections.angleControllerMid is RopeControllerSailAngle)
                    || !connections.reefController
                    || connections.angleControllerLeft
                    || connections.angleControllerRight
                )
                    throw new InvalidOperationException(
                        "Expected a Full Gaff with a center sheet and reef controller."
                    );
                rig.BaseScale = scale;
                rig.BaseArea = TopsailGaffFittingGeometry.BaseArea(data: data, scale: scale);
                rig.Data = data;
                rig.ScaleRoot = sail.cloth.transform.parent;
                rig.ScaleRoot.localPosition = Vector3.zero;
                rig.ScaleRoot.localRotation = Quaternion.identity;
                rig.ScaleRoot.localScale = Vector3.one;
                rig.FlutterAudio = SailFlutterAudio.Configure(sail: sail);
                StripDonor(sail: sail);
                sail.windcenter = NewNode(name: "Gaff wind center", parent: rig.ScaleRoot);
                var clothMaterial = assets.Own(
                    material: new Material(
                        fullGaff.cloth.GetComponent<SkinnedMeshRenderer>().sharedMaterial
                    )
                );
                clothMaterial.name = definition.DisplayName + " Plain Cloth";
                rig.Canvas = assets.Canvas(resource: definition.Texture);
                clothMaterial.mainTexture = rig.Canvas;
                clothMaterial.mainTextureScale = Vector2.one;
                clothMaterial.mainTextureOffset = Vector2.zero;
                sail.activeColor = 11;
                rig.TemplateMaterial = clothMaterial;
                rig.Frame = NewNode(name: "Mast fitting frame", parent: sail.transform);
                rig.AssemblyRoot = NewNode(name: "Fitted sail and spars", parent: rig.Frame);
                var clothMesh = assets.GetMesh(name: "Gaff cloth", data: data.Sail);
                clothMesh.uv = data.CanvasUV;
                clothMesh.RecalculateTangents();
                var weights = new BoneWeight[clothMesh.vertexCount];
                for (int i = 0; i < weights.Length; i++)
                    weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
                clothMesh.boneWeights = weights;
                clothMesh.bindposes = new[] { Matrix4x4.identity };
                var renderer = sail.cloth.GetComponent<SkinnedMeshRenderer>();
                sail.cloth.enabled = false;
                Object.DestroyImmediate(obj: sail.cloth);
                renderer.sharedMesh = clothMesh;
                renderer.bones = new[] { rig.AssemblyRoot };
                renderer.rootBone = rig.AssemblyRoot;
                renderer.sharedMaterial = clothMaterial;
                renderer.enabled = true;
                renderer.updateWhenOffscreen = true;
                sail.cloth = renderer.gameObject.AddComponent<Cloth>();
                sail.cloth.enabled = false;
                sail.cloth.coefficients = new ClothSkinningCoefficient[clothMesh.vertexCount];
                var finishes = new Dictionary<TopsailGaffMaterial, Material>();
                var shader = Shader.Find("Standard") ?? clothMaterial.shader;
                foreach (var finish in data.Palette)
                {
                    bool cloth = finish.Material == TopsailGaffMaterial.Cloth;
                    var material = cloth
                        ? clothMaterial
                        : assets.Own(material: new Material(shader));
                    if (!cloth)
                        material.name = "Gaff " + finish.Material;
                    // Blender stores linear RGB. Native dye changes still replace the cloth color.
                    var rgb = finish.Color;
                    material.color = new Color(r: rgb.x, g: rgb.y, b: rgb.z).gamma;
                    if (material.HasProperty("_Metallic"))
                        material.SetFloat("_Metallic", finish.Metallic);
                    if (material.HasProperty("_Glossiness"))
                        material.SetFloat("_Glossiness", finish.Smoothness);
                    finishes.Add(key: finish.Material, value: material);
                }
                rig.Cord = finishes[TopsailGaffMaterial.Black];
                rig.Boom = Hardware(name: "Boom", part: data.Boom, parent: rig.AssemblyRoot);
                var reef = NewNode(name: "Reef points and pendants", parent: rig.AssemblyRoot);
                var bones = new Transform[data.ReefAnchors.Length + 1];
                for (int i = 0; i < data.ReefAnchors.Length; i++)
                    bones[i] = NewNode(name: "Reef anchor " + data.ReefAnchors[i], parent: reef);
                bones[bones.Length - 1] = rig.Boom;
                rig.ReefGear = reef.gameObject.AddComponent<SkinnedMeshRenderer>();
                rig.ReefGear.sharedMesh = assets.ReefMesh(data: data);
                rig.ReefGear.rootBone = rig.AssemblyRoot;
                rig.ReefGear.bones = bones;
                rig.ReefGear.quality = SkinQuality.Bone4;
                rig.ReefGear.sharedMaterial = rig.Cord;
                rig.ReefGear.enabled = false;
                rig.GaffSpar = Hardware(
                    name: "Gaff",
                    part: data.GaffSpar,
                    parent: rig.AssemblyRoot
                );
                Hardware(name: "Boom fittings", part: data.BoomFittings, parent: rig.Boom);
                rig.TopBlock = Hardware(
                    name: "Topsail sheet block",
                    part: data.TopBlock,
                    parent: rig.GaffSpar
                );
                Transform Parent(string parent) => parent == "Frame" ? rig.Frame : rig.Boom;

                rig.SheetBlock = Hardware(
                    name: hardware.SheetBlock.Name,
                    part: data.SheetBlock,
                    parent: Parent(parent: hardware.SheetBlock.Parent)
                );
                rig.SheetBlock.gameObject.SetActive(value: false);
                // Directory ownership keeps the common meshes alive across individual
                // cut registration failures and prefab teardown.
                var shared = directory.GetComponent<TopsailGaffAssets>();
                if (!shared)
                    shared = directory.gameObject.AddComponent<TopsailGaffAssets>();
                var blocks = data.Struck.Blocks;
                rig.MastFittings = new Transform[blocks.Length];
                for (int i = 0; i < blocks.Length; i++)
                    rig.MastFittings[i] = Hardware(
                        name: data.Routes[i].Name + " upper block",
                        part: blocks[i],
                        parent: rig.Frame,
                        owner: shared
                    );
                rig.PinRails = Hardware(
                    name: "Pinrails",
                    part: data.Struck.PinRails,
                    parent: rig.Frame,
                    owner: shared
                );
                rig.StowedHoops = Hardware(
                    name: "Stowed hoops",
                    part: data.Struck.StowedHoops,
                    parent: rig.PinRails,
                    owner: shared
                );
                rig.Hoops = new Transform[data.HoopVertices.Length];
                for (int i = 0; i < rig.Hoops.Length; i++)
                    rig.Hoops[i] = Hardware(
                        name: "Mast hoop " + i,
                        part: data.Struck.Hoop,
                        parent: rig.Frame,
                        owner: shared
                    );
                rig.StruckGaffSpar = NewNode(name: "Struck gaff", parent: rig.AssemblyRoot);
                var shaft = Hardware(
                    name: "Shaft",
                    part: data.Struck.Shaft,
                    parent: rig.StruckGaffSpar,
                    owner: shared
                );
                rig.StruckFittings = Hardware(
                    name: "Struck fittings",
                    part: data.Struck.Fittings,
                    parent: shaft,
                    owner: shared
                );
                shaft.localScale = new Vector3(x: 1, y: 1, z: data.StruckShaftScale);
                Hardware(
                    name: "Heel cap",
                    part: data.Struck.Heel,
                    parent: rig.StruckGaffSpar,
                    owner: shared
                );
                var tip = Hardware(
                    name: "Tip cap and halyard",
                    part: data.Struck.Tip,
                    parent: rig.StruckGaffSpar,
                    owner: shared
                );
                tip.localPosition = data.StruckTipOffset;
                var struck = NewNode(name: "Struck sail", parent: rig.AssemblyRoot);
                // Jaws follow the mast diameter independently of shipyard resizing.
                rig.BoomJaws = Hardware(name: "Boom jaws", part: data.BoomJaws, parent: rig.Frame);
                rig.GaffJaws = Hardware(name: "Gaff jaws", part: data.GaffJaws, parent: rig.Frame);
                rig.StruckGaffJaws = Hardware(
                    name: "Struck gaff jaws",
                    part: data.Struck.Jaws,
                    parent: rig.Frame,
                    owner: shared
                );

                Transform Hardware(
                    string name,
                    TopsailGaffMeshPart part,
                    Transform parent,
                    TopsailGaffAssets owner = null
                )
                {
                    var node = NewNode(name: name, parent: parent);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh = (
                        owner ?? assets
                    ).GetMesh(name: name, data: part);
                    node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = Materials(part);
                    return node;
                }

                Material[] Materials(TopsailGaffMeshPart part) =>
                    part.Materials.Select(m => finishes[m]).ToArray();

                if (data.HasRingtail)
                {
                    var root = NewNode(name: "Ringtail", parent: rig.AssemblyRoot);
                    rig.RingtailRoot = root;
                    rig.RingtailBoom = Hardware(
                        name: "Ringtail boom",
                        part: data.RingtailBoom,
                        parent: root
                    );
                    rig.RingtailClub = Hardware(
                        name: "Ringtail club",
                        part: data.RingtailClub,
                        parent: root
                    );
                    rig.RingtailClubTies = Hardware(
                        name: "Ringtail club ties",
                        part: data.RingtailClubTies,
                        parent: rig.RingtailClub
                    );
                    rig.RingtailLashings = Hardware(
                        name: "Ringtail boom lashings",
                        part: data.RingtailBoomLashings,
                        parent: root
                    );
                    TopsailGaffRig.SetLocalPose(
                        node: rig.RingtailLashings,
                        matrix: data.RingtailBoomLashings.RestTransform
                    );
                    root.gameObject.SetActive(value: false);
                }
                var roll = data.Struck.Roll;
                struck.localScale = new Vector3(x: 1, y: 1, z: data.StruckScale);
                struck.localPosition = Vector3.forward * data.StruckOffset;
                struck.gameObject.AddComponent<MeshFilter>().sharedMesh = shared.GetMesh(
                    name: "Struck sail",
                    data: roll
                );
                rig.StruckRenderer = struck.gameObject.AddComponent<MeshRenderer>();
                rig.StruckClothMaterialIndex = Array.IndexOf(
                    array: roll.Materials,
                    value: TopsailGaffMaterial.Cloth
                );
                var rollMaterials = Materials(roll);
                rollMaterials[rig.StruckClothMaterialIndex] = assets.Own(
                    material: rig.CreateStruckTemplate(directory: directory, cloth: clothMaterial)
                );
                rig.StruckRenderer.sharedMaterials = rollMaterials;
                rig.StruckRenderer.enabled = false;
                rig.HalyardRoute = NewNode(
                    name: hardware.HalyardRoute.Name,
                    parent: Parent(parent: hardware.HalyardRoute.Parent)
                );
                rig.HalyardTie = NewNode(
                    name: hardware.HalyardTie.Name,
                    parent: Parent(parent: hardware.HalyardTie.Parent)
                );
                rig.SheetLineAttachment = NewNode(
                    name: hardware.SheetAttachment.Name,
                    parent: Parent(parent: hardware.SheetAttachment.Parent)
                );
                rig.HalyardTie.localPosition = data.HalyardTie;
                rig.SheetLineAttachment.localPosition = data.SheetLineAttachment;
                var colorReference = NewNode(
                    name: "Furled color reference",
                    parent: sail.transform
                );
                rig.ColorReference = colorReference.gameObject.AddComponent<MeshRenderer>();
                rig.ColorReference.sharedMaterial = clothMaterial;
                rig.ColorReference.enabled = false;
                sail.GetComponent<ReefEffectAnimUniversal>().furledSail = rig.ColorReference;
                ConfigureCollision(rig: rig);
                bakedAssets[definition.PrefabIndex] = data;
                clone.SetActive(value: true);
                if (directory.sails.Length <= definition.PrefabIndex)
                    Array.Resize(array: ref directory.sails, newSize: definition.PrefabIndex + 1);
                directory.sails[definition.PrefabIndex] = clone;
                Plugin.Log.LogInfo(
                    $"Registered {definition.DisplayName}: index={definition.PrefabIndex}, base luff={sail.installHeight:F2}m, native center sheet, reefing and propulsion."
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

        private static void StripDonor(Sail sail)
        {
            foreach (var renderer in sail.GetComponentsInChildren<Renderer>(includeInactive: true))
                renderer.enabled = false;
            foreach (var rope in sail.GetComponentsInChildren<RopeEffect>(includeInactive: true))
                rope.enabled = false;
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
            if (connections.colChecker)
                Object.DestroyImmediate(obj: connections.colChecker.gameObject);
            var shadow = sail.GetComponentInChildren<SailShadowCol>(includeInactive: true);
            if (shadow)
                shadow.gameObject.SetActive(value: false);
            var body = sail.GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
        }

        private static Transform NewNode(string name, Transform parent)
        {
            var node = new GameObject(name: name).transform;
            node.SetParent(parent: parent, worldPositionStays: false);
            return node;
        }

        private static void ConfigureCollision(TopsailGaffRig rig)
        {
            var root = NewNode(name: "Gaff installation clearance", parent: rig.transform);
            var checker = root.gameObject.AddComponent<ShipyardSailColChecker>();
            rig.Family.ConfigureTravel(checker: checker);
            rig.Sail.GetComponent<SailConnections>().colChecker = checker;
            var node = NewNode(name: "Boom clearance", parent: root);
            rig.CollisionBox = node.gameObject.AddComponent<BoxCollider>();
            rig.CollisionBox.isTrigger = true;
        }
    }
}
