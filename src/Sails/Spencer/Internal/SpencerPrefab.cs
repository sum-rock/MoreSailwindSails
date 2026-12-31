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
                var layout = LooseFootedLayout.Spencer;
                var data = definition.CreateAsset();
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
                var rig = clone.AddComponent<SpencerRig>();
                rig.Family.Apply(sail: sail, donor: fullGaff);
                sail.obsolete = false;
                sail.squareSail = false;
                sail.junkType = false;
                float scale = SpencerGeometry.BaseScale(data: data, height: sail.installHeight);
                sail.currentUnroll = 0;
                var rigging = ConfigureControls(rig: rig, sail: sail);
                rig.BaseScale = scale;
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
                    donor: fullGaff,
                    directory: directory,
                    canvas: assets.LoadCanvas(resource: definition.Texture)
                );
                var cloth = data.Sail;
                cloth.UV = data.CanvasUV;
                var clothMesh = MeshFor(name: "Spencer cloth", part: cloth);
                BindCloth(rig: rig, clothMesh: clothMesh);
                var finishes = assets.Finishes(
                    palette: data.Palette,
                    cloth: clothMaterial,
                    prefix: "Spencer"
                );
                rig.Cord = finishes[SpencerMaterial.Rope];
                rig.Gaff = Hardware(name: "Raised gaff", part: data.Gaff, parent: rig.ClothBone);
                rig.FixedFrame = NewNode(name: "Jackstay frame", parent: sail.transform);
                rig.ShaftFrame = NewNode(name: "Neutral shaft", parent: sail.transform);
                rig.Standing = Hardware(
                    name: "Standing rigging",
                    part: data.Standing,
                    parent: rig.FixedFrame
                );
                rig.Deck = Hardware(
                    name: "Jackstay deadeyes",
                    part: data.Deck,
                    parent: rig.FixedFrame
                );
                rig.Jackstay = Hardware(
                    name: "Jackstay",
                    part: data.Jackstay,
                    parent: rig.FixedFrame
                );
                rig.Tail = Object.Instantiate(
                    original: rig.Jackstay,
                    parent: rig.FixedFrame,
                    worldPositionStays: false
                );
                rig.Tail.name = "Jackstay to deadeyes";
                rig.Collars = Hardware(
                    name: "Truss hoop",
                    part: data.Collars,
                    parent: rig.FixedFrame
                );
                rig.Bracket = Hardware(
                    name: "Jackstay collar",
                    part: data.Bracket,
                    parent: rig.FixedFrame
                );
                rig.PeakCollar = Hardware(
                    name: "Peak support collar",
                    part: data.PeakCollar,
                    parent: rig.FixedFrame
                );
                rig.Splices = new Transform[data.Supports.Length];
                for (int i = 0; i < rig.Splices.Length; i++)
                {
                    var eye =
                        i == 0
                            ? Hardware(
                                name: "Peak support splice",
                                part: data.Splice,
                                parent: rig.ClothBone
                            )
                            : Object.Instantiate(
                                original: rig.Splices[0],
                                parent: rig.ClothBone,
                                worldPositionStays: false
                            );
                    eye.localPosition = data.Supports[i];
                    rig.Splices[i] = eye;
                }
                rig.MastBlock = Hardware(
                    name: "Mast halyard block",
                    part: data.Block,
                    parent: rig.Frame
                );
                rig.GaffBlock = Object.Instantiate(
                    original: rig.MastBlock,
                    parent: rig.Frame,
                    worldPositionStays: false
                );
                rig.GaffBlock.name = "Gaff halyard block";
                rig.MastBlock.gameObject.SetActive(value: false);
                rig.GaffBlock.gameObject.SetActive(value: false);
                rig.ClewRing = Hardware(
                    name: "Clew cringle and thimble",
                    part: data.ClewRing,
                    parent: rig.Frame
                );
                rig.TackRing = Hardware(
                    name: "Tack cringle",
                    part: data.TackRing,
                    parent: rig.Frame
                );
                rig.Struck = NewNode(name: "Struck Spencer", parent: rig.ClothBone);
                var bundle = MeshFor(name: "Gathered Spencer", part: data.Struck.Sail);
                rig.Struck.gameObject.AddComponent<MeshFilter>().sharedMesh = bundle;
                rig.StruckRenderer = rig.Struck.gameObject.AddComponent<MeshRenderer>();
                rig.StruckRenderer.sharedMaterial = assets.Own(
                    material: rig.CreateStruckTemplate(directory: directory, cloth: clothMaterial)
                );
                Hardware(name: "Struck ties", part: data.Struck.Ties, parent: rig.Struck);
                rig.Struck.gameObject.SetActive(value: false);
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
                        .Materials.Select(m => finishes[m])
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
            rig.Family.ConfigureTravel(checker: checker);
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
