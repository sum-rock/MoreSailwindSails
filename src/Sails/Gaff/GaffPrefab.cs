// Builds cut-specific gaffs with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Flutter;
using UnityEngine;
using Object = UnityEngine.Object;
using Struck = MoreSailwindSails.Sails.Gaff.Bakes.GaffStruckBakedAsset;

namespace MoreSailwindSails.Sails.Gaff
{
    internal static class GaffPrefab
    {
        internal const int FullGaffIndex = 15;
        private static readonly Dictionary<int, GaffAssetData> bakedAssets =
            new Dictionary<int, GaffAssetData>();

        internal static GaffAssetData GetAsset(int prefabIndex) => bakedAssets[prefabIndex];

        internal static GameObject Register(
            PrefabsDirectory directory,
            GaffDefinition definition,
            GameObject existing
        )
        {
            GameObject container = null;
            GaffAssets assets = null;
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
                var wood = fullGaff
                    .GetComponentsInChildren<MeshRenderer>(includeInactive: true)
                    .First(r => r.name == "boom_gaff")
                    .sharedMaterial;
                var metal = Resources
                    .FindObjectsOfTypeAll<Material>()
                    .First(m => m.name == "metal2");
                var data = definition.CreateAsset();
                float scale = GaffFittingGeometry.BaseScale(
                    data: data,
                    fullGaffHeight: fullGaff.installHeight
                );
                container = new GameObject(name: definition.DisplayName + " Prefabs");
                // Activate the asset owner before making its template container inactive.
                // Unity only sends OnDestroy to components that have been active.
                assets = container.AddComponent<GaffAssets>();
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
                sail.category = SailCategory.gaff;
                sail.obsolete = false;
                sail.squareSail = false;
                sail.junkType = false;
                sail.installHeight = fullGaff.installHeight;
                sail.upwindEfficiency = fullGaff.upwindEfficiency;
                sail.currentUnroll = 0;
                var rig = clone.AddComponent<GaffRig>();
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
                rig.DefaultScale = scale;
                rig.AuthoredLuff = fullGaff.installHeight / scale;
                rig.AuthoredArea = Area(data: data);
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
                clothMaterial.mainTexture = Texture2D.whiteTexture;
                clothMaterial.color = directory.sailColors[11];
                sail.activeColor = 11;
                rig.TemplateMaterial = clothMaterial;
                rig.Frame = NewNode(name: "Mast fitting frame", parent: sail.transform);
                rig.AssemblyRoot = NewNode(name: "Fitted sail and spars", parent: rig.Frame);
                var clothMesh = assets.GetMesh(name: "Gaff cloth", data: data.Sail);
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
                var black = assets.Own(material: new Material(clothMaterial));
                black.name = "Gaff black ties";
                black.color = Color.black;
                black.mainTexture = Texture2D.whiteTexture;
                rig.Boom = Hardware(name: "Boom", part: data.Boom, parent: rig.AssemblyRoot);
                rig.GaffSpar = Hardware(
                    name: "Gaff",
                    part: data.GaffSpar,
                    parent: rig.AssemblyRoot
                );
                // Directory ownership keeps the common meshes alive across individual
                // cut registration failures and prefab teardown.
                var shared = directory.GetComponent<GaffAssets>();
                if (!shared)
                    shared = directory.gameObject.AddComponent<GaffAssets>();
                rig.StruckGaffSpar = NewNode(name: "Struck gaff", parent: rig.AssemblyRoot);
                var shaft = Hardware(
                    name: "Shaft",
                    part: Struck.Shaft,
                    parent: rig.StruckGaffSpar,
                    owner: shared
                );
                shaft.localScale = new Vector3(x: 1, y: 1, z: data.StruckShaftScale);
                Hardware(
                    name: "Heel cap",
                    part: Struck.Heel,
                    parent: rig.StruckGaffSpar,
                    owner: shared
                );
                var tip = Hardware(
                    name: "Tip cap and halyard",
                    part: Struck.Tip,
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
                    part: Struck.Jaws,
                    parent: rig.Frame,
                    owner: shared
                );

                Transform Hardware(
                    string name,
                    GaffMeshPart part,
                    Transform parent,
                    GaffAssets owner = null
                )
                {
                    var node = NewNode(name: name, parent: parent);
                    AddHardware(
                        assets: owner ?? assets,
                        node: node,
                        data: part,
                        wood: wood,
                        metal: metal,
                        black: black
                    );
                    return node;
                }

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
                    GaffRig.SetLocalPose(
                        node: rig.RingtailLashings,
                        matrix: data.RingtailBoomLashings.RestTransform
                    );
                    root.gameObject.SetActive(value: false);
                }
                var roll = Struck.Roll;
                struck.localScale = new Vector3(x: 1, y: 1, z: data.StruckScale);
                struck.localPosition = Vector3.forward * data.StruckOffset;
                struck.gameObject.AddComponent<MeshFilter>().sharedMesh = shared.GetMesh(
                    name: "Struck sail",
                    data: roll
                );
                rig.StruckRenderer = struck.gameObject.AddComponent<MeshRenderer>();
                rig.StruckRenderer.sharedMaterials = roll
                    .Materials.Select(m =>
                        m == GaffMaterial.Cloth ? clothMaterial
                        : m == GaffMaterial.Metal ? metal
                        : m == GaffMaterial.Black ? black
                        : wood
                    )
                    .ToArray();
                rig.StruckClothMaterialIndex = Array.IndexOf(
                    array: roll.Materials,
                    value: GaffMaterial.Cloth
                );
                rig.StruckRenderer.enabled = false;
                rig.HalyardRoute = NewNode(name: "HalyardRoute", parent: rig.Boom);
                rig.HalyardTie = NewNode(name: "Halyard tie", parent: rig.Boom);
                rig.SheetLineAttachment = NewNode(name: "SheetLineAttachment", parent: rig.Boom);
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

        private static float Area(GaffAssetData data)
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

        private static void AddHardware(
            GaffAssets assets,
            Transform node,
            GaffMeshPart data,
            Material wood,
            Material metal,
            Material black
        )
        {
            if (data.Vertices == null)
                return;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = assets.GetMesh(
                name: node.name,
                data: data
            );
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = data
                .Materials.Select(m =>
                    m == GaffMaterial.Metal ? metal
                    : m == GaffMaterial.Black ? black
                    : wood
                )
                .ToArray();
        }

        private static void ConfigureCollision(GaffRig rig)
        {
            var root = NewNode(name: "Gaff installation clearance", parent: rig.transform);
            var checker = root.gameObject.AddComponent<ShipyardSailColChecker>();
            checker.startMinAngle = -85;
            checker.startMaxAngle = 85;
            rig.Sail.GetComponent<SailConnections>().colChecker = checker;
            var node = NewNode(name: "Boom clearance", parent: root);
            rig.CollisionBox = node.gameObject.AddComponent<BoxCollider>();
            rig.CollisionBox.isTrigger = true;
        }

        internal static void AddToShipyard(Shipyard shipyard, GameObject prefab)
        {
            if (
                !prefab
                || !shipyard
                || shipyard.sailPrefabs == null
                || shipyard.sailPrefabs.Contains(value: prefab)
            )
                return;
            int index = shipyard.sailPrefabs.Length;
            Array.Resize(array: ref shipyard.sailPrefabs, newSize: index + 1);
            shipyard.sailPrefabs[index] = prefab;
            Plugin.Log.LogInfo(
                $"Added {prefab.name} to {shipyard.name} at inventory slot {index}."
            );
        }
    }
}
