// Builds cut-specific Spencers with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using UnityEngine;
using static MoreSailwindSails.Sails.Utils.LooseFooted.LooseFootedDonor;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.Spencer
{
    internal static class SpencerPrefab
    {
        internal const int SourceIndex = 110;
        internal const int FullGaffIndex = 15;
        private static readonly Dictionary<int, SailDefinition<SpencerAssetData>> definitions =
            new Dictionary<int, SailDefinition<SpencerAssetData>>();

        internal static SpencerAssetData CreateAsset(int prefabIndex) =>
            definitions[prefabIndex].CreateAsset();

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<SpencerAssetData> definition,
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
                var layout = LooseFootedLayout.Spencer;
                var data = definition.CreateAsset();
                float scale = SpencerGeometry.BaseScale(data: data, height: fullGaff.installHeight);
                container = new GameObject(name: definition.DisplayName + " Prefabs");
                // Activate the asset owner before making its template container inactive.
                // Unity only sends OnDestroy to components that have been active.
                assets = container.AddComponent<LooseFootedAssets>();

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
                sail.category = SailCategory.gaff;
                sail.obsolete = false;
                sail.squareSail = false;
                sail.junkType = false;
                sail.installHeight = fullGaff.installHeight;
                sail.upwindEfficiency = fullGaff.upwindEfficiency;
                sail.currentUnroll = 0;
                var rig = clone.AddComponent<SpencerRig>();
                var rigging = ConfigureControls(rig: rig, sail: sail);
                rig.BaseScale = scale;
                rig.BaseLuff = fullGaff.installHeight;
                rig.BaseArea = SpencerGeometry.Area(sail: data.Sail) * scale * scale;
                rig.SupportRise = (data.SupportHeight + data.PeakCollar.BoundsMax.y) * scale;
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
                sail.windcenter = NewNode(name: "Spencer wind center", parent: rig.ScaleRoot);
                var clothMaterial = ConfigureCanvas(
                    rig: rig,
                    assets: assets,
                    donor: donor,
                    directory: directory,
                    panel: new CanvasPanel
                    {
                        Seam = .025f,
                        Doubler = .4f,
                        Cringle = .16f,
                        Darkening = new Vector3(.07f, .07f, .07f),
                    }
                );
                var clothMesh = MeshFor(name: "Spencer cloth", part: data.Sail);
                var uv = new Vector2[data.Sail.UV.Length];
                for (int i = 0; i < uv.Length; i++)
                {
                    var p = data.Sail.Vertices[i];
                    float distance = Mathf.Min(
                        Mathf.Min(
                            (p - data.Sail.Vertices[SpencerGeometry.Throat]).magnitude,
                            (p - data.Sail.Vertices[SpencerGeometry.Peak]).magnitude
                        ),
                        Mathf.Min(
                            (p - data.Sail.Vertices[SpencerGeometry.Tack]).magnitude,
                            (p - data.Sail.Vertices[SpencerGeometry.Clew]).magnitude
                        )
                    );
                    uv[i] = new Vector2(data.Sail.UV[i].x * 16, distance / CanvasPanel.Height);
                }
                clothMesh.uv = uv;
                BindCloth(rig: rig, clothMesh: clothMesh);
                var rope = assets.Own(
                    material: new Material(Shader.Find("Standard") ?? clothMaterial.shader)
                );
                rope.color = new Color(.155f, .112f, .067f).gamma;
                rig.Gaff = Hardware(name: "Raised gaff", part: data.Gaff, parent: rig.ClothBone);
                rig.FixedFrame = NewNode(name: "Jackstay frame", parent: sail.transform);
                rig.ShaftFrame = NewNode(name: "Neutral shaft", parent: sail.transform);
                rig.Standing = Hardware(
                    name: "Standing rigging",
                    part: data.Standing,
                    parent: rig.FixedFrame
                );
                rig.Collars = Hardware(
                    name: "Mast collars",
                    part: data.Collars,
                    parent: rig.FixedFrame
                );
                rig.PeakCollar = Hardware(
                    name: "Peak support collar",
                    part: data.PeakCollar,
                    parent: rig.FixedFrame
                );
                rig.Ties = Hardware(name: "Struck ties", part: data.Ties, parent: rig.ClothBone);
                rig.Hanks = new Transform[data.Poses[0].Hanks.Length];
                rig.Hanks[0] = Hardware(name: "Hank", part: data.Hank, parent: rig.ClothBone);
                for (int i = 1; i < rig.Hanks.Length; i++)
                    rig.Hanks[i] = Object.Instantiate(
                        original: rig.Hanks[0],
                        parent: rig.ClothBone,
                        worldPositionStays: false
                    );
                var hardware = layout.Hardware;
                rig.ReefLineAttachment = NewNode(
                    name: hardware.ReefAttachment.Name,
                    parent: rig.Gaff
                );
                rig.ReefLineAttachment.localPosition = data.Reef;
                rig.SheetLineAttachment = NewNode(
                    name: hardware.SheetAttachment.Name,
                    parent: rig.ClothBone
                );
                rig.SheetLineAttachment.localPosition = data.Sail.Vertices[SpencerGeometry.Clew];
                Mesh MeshFor(string name, SpencerPart part)
                {
                    var mesh = assets.Own(
                        mesh: new Mesh
                        {
                            name = name,
                            vertices = part.Vertices,
                            normals = part.Normals,
                            uv = part.UV,
                            subMeshCount = part.Triangles.Length,
                        }
                    );
                    for (int i = 0; i < part.Triangles.Length; i++)
                        mesh.SetTriangles(triangles: part.Triangles[i], submesh: i);
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    return mesh;
                }
                Transform Hardware(string name, SpencerPart part, Transform parent)
                {
                    var node = NewNode(name: name, parent: parent);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh = MeshFor(
                        name: name,
                        part: part
                    );
                    node.gameObject.AddComponent<MeshRenderer>().sharedMaterials = part
                        .Materials.Select(m =>
                            m == SpencerMaterial.Metal ? metal
                            : m == SpencerMaterial.Rope ? rope
                            : wood
                        )
                        .ToArray();
                    return node;
                }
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

        private static void ConfigureCollision(SpencerRig rig)
        {
            var root = NewNode(name: "Spencer installation clearance", parent: rig.transform);
            var checker = root.gameObject.AddComponent<ShipyardSailColChecker>();
            checker.startMinAngle = -SpencerGeometry.Travel;
            checker.startMaxAngle = SpencerGeometry.Travel;
            rig.Sail.GetComponent<SailConnections>().colChecker = checker;
            rig.Clearance = new BoxCollider[SpencerGeometry.Columns - 1];
            for (int i = 0; i < rig.Clearance.Length; i++)
            {
                var node = NewNode(name: "Spencer clearance", parent: root);
                rig.Clearance[i] = node.gameObject.AddComponent<BoxCollider>();
                rig.Clearance[i].isTrigger = true;
            }
        }
    }
}
