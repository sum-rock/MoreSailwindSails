// Builds cut-specific gaffs with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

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
                rig.BaseScale = scale;
                rig.BaseLuff = fullGaff.installHeight;
                rig.BaseArea = Area(data: data) * scale * scale;
                rig.Data = data;
                rig.ScaleRoot = sail.cloth.transform.parent;
                rig.ScaleRoot.localPosition = Vector3.zero;
                rig.ScaleRoot.localRotation = Quaternion.identity;
                rig.ScaleRoot.localScale = Vector3.one;
                rig.FlutterAudio = Audio.SailFlutterAudio.Configure(sail: sail);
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
                rig.ClothBone = NewNode(name: "Neutral cloth", parent: rig.Frame);
                rig.Boom = NewNode(name: "Boom", parent: rig.Frame);
                var clothMesh = CreateMesh(assets: assets, name: "Gaff cloth", data: data.Sail);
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
                if (data.GaffSpar.Vertices != null)
                {
                    rig.GaffSpar = NewNode(name: "Gaff", parent: rig.ClothBone);
                    AddHardware(
                        assets: assets,
                        node: rig.GaffSpar,
                        data: data.GaffSpar,
                        wood: wood,
                        metal: metal
                    );
                }
                AddHardware(
                    assets: assets,
                    node: rig.Boom,
                    data: data.Boom,
                    wood: wood,
                    metal: metal
                );
                rig.Struck = NewNode(name: "Struck sail, gaff and boom", parent: rig.Frame);
                rig.BoomJaws = NewNode(name: "Boom jaws", parent: rig.Boom);
                rig.GaffJaws = NewNode(name: "Gaff jaws", parent: rig.GaffSpar);
                rig.StruckJaws = NewNode(name: "Struck jaws", parent: rig.Struck);
                AddHardware(
                    assets: assets,
                    node: rig.BoomJaws,
                    data: data.BoomJaws,
                    wood: wood,
                    metal: metal
                );
                AddHardware(
                    assets: assets,
                    node: rig.GaffJaws,
                    data: data.GaffJaws,
                    wood: wood,
                    metal: metal
                );
                AddHardware(
                    assets: assets,
                    node: rig.StruckJaws,
                    data: data.StruckJaws,
                    wood: wood,
                    metal: metal
                );
                var black = assets.Own(material: new Material(clothMaterial));
                black.name = "Gaff black ties";
                black.color = Color.black;
                black.mainTexture = Texture2D.whiteTexture;
                rig.Struck.gameObject.AddComponent<MeshFilter>().sharedMesh = CreateMesh(
                    assets: assets,
                    name: "Struck gaff",
                    data: data.Struck
                );
                rig.StruckRenderer = rig.Struck.gameObject.AddComponent<MeshRenderer>();
                rig.StruckRenderer.sharedMaterials = data
                    .Struck.Materials.Select(m =>
                        m == GaffMaterial.Cloth ? clothMaterial
                        : m == GaffMaterial.Metal ? metal
                        : m == GaffMaterial.Black ? black
                        : wood
                    )
                    .ToArray();
                rig.StruckClothMaterialIndex = Array.IndexOf(
                    array: data.Struck.Materials,
                    value: GaffMaterial.Cloth
                );
                rig.StruckRenderer.enabled = false;
                rig.BoomRenderer = rig.Boom.GetComponent<MeshRenderer>();
                rig.HalyardRoute = NewNode(name: "HalyardRoute", parent: rig.Boom);
                rig.HalyardTie = NewNode(name: "Halyard tie", parent: rig.Boom);
                rig.SheetLineAttachment = NewNode(name: "SheetLineAttachment", parent: rig.Boom);
                rig.SheetLineAttachment.localPosition = data.SheetLineAttachment;
                BindRopeEnds(connections: connections, rig: rig);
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
                if (!(renderer is LineRenderer))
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
            if (connections.colChecker)
                Object.DestroyImmediate(obj: connections.colChecker.gameObject);
            var shadow = sail.GetComponentInChildren<SailShadowCol>(includeInactive: true);
            if (shadow)
                shadow.gameObject.SetActive(value: false);
            var body = sail.GetComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
        }

        // Mast.UpdateControllerAttachments moves the winches and guides into the boat.
        // Preserve those rope segments and redirect their sail-side ends to the authored spars.
        private static void BindRopeEnds(SailConnections connections, GaffRig rig)
        {
            var sheetGuide = connections.midRopeAttachment;
            var reefGuide = connections.mastReefAttachment;
            var extension = connections.mastReefAttExtension;
            var mid = connections.angleControllerMid.transform;
            var reef = connections.reefController.transform;
            bool OnSheet(Transform node) =>
                node.IsChildOf(parent: mid) || (sheetGuide && node.IsChildOf(parent: sheetGuide));
            bool OnReef(Transform node) =>
                node.IsChildOf(parent: reef)
                || (reefGuide && node.IsChildOf(parent: reefGuide))
                || (extension && node.IsChildOf(parent: extension));
            var retainedLines = new HashSet<LineRenderer>();
            foreach (
                var rope in connections.GetComponentsInChildren<RopeEffect>(includeInactive: true)
            )
            {
                var start = rope.transform;
                bool sheet = OnSheet(node: start);
                bool halyard = OnReef(node: start);
                if (!sheet && !halyard)
                {
                    // A live RopeEffect can re-enable its line on the next frame.
                    rope.enabled = false;
                    continue;
                }
                retainedLines.Add(item: rope.GetComponent<LineRenderer>());
                var end = rope.attachment;
                if (!end || OnSheet(node: end) || OnReef(node: end))
                    continue;
                if (sheet)
                    rope.attachment = NewNode(
                        name: "Boom sheet tie",
                        parent: rig.SheetLineAttachment
                    );
                else
                    rope.attachment = NewNode(name: "Gaff halyard guide", parent: rig.HalyardRoute);
            }
            foreach (
                var line in connections.GetComponentsInChildren<LineRenderer>(includeInactive: true)
            )
                if (!retainedLines.Contains(item: line))
                    line.enabled = false;
        }

        private static Transform NewNode(string name, Transform parent)
        {
            var node = new GameObject(name: name).transform;
            node.SetParent(parent: parent, worldPositionStays: false);
            return node;
        }

        private static Mesh CreateMesh(GaffAssets assets, string name, GaffMeshPart data)
        {
            var mesh = assets.Own(mesh: new Mesh { name = name });
            mesh.vertices = data.Vertices;
            mesh.normals = data.Normals;
            mesh.uv = data.UV;
            mesh.subMeshCount = data.SubmeshTriangles.Length;
            for (int i = 0; i < data.SubmeshTriangles.Length; i++)
                mesh.SetTriangles(triangles: data.SubmeshTriangles[i], submesh: i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddHardware(
            GaffAssets assets,
            Transform node,
            GaffMeshPart data,
            Material wood,
            Material metal
        )
        {
            if (data.Vertices == null)
                return;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = CreateMesh(
                assets: assets,
                name: node.name,
                data: data
            );
            node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = data
                .Materials.Select(m => m == GaffMaterial.Metal ? metal : wood)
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
