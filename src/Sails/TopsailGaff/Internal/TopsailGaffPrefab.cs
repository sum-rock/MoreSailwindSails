// Builds cut-specific gaffs with native sheet controllers and owned baked meshes.
using System;
using System.Collections.Generic;
using System.Linq;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Flutter;
using MoreSailwindSails.Sails.Utils.Prefabs;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;
using static MoreSailwindSails.Sails.Utils.Prefabs.SailPrefab;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal static class TopsailGaffPrefab
    {
        internal const int FullGaffIndex = 15;

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<TopsailGaffAssetData> definition,
            GameObject existing,
            SailResources resources
        )
        {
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
                definition.Runtime = data;
                var layout = TopsailGaffLayout.Shared;
                layout.Validate(sheetPoints: data.SheetPath.Length);
                var hardware = layout.Hardware;
                var container = resources.CreateContainer(
                    name: definition.DisplayName + " Prefabs"
                );
                var sail = SailPrefab.Create(
                    parent: container.transform,
                    index: definition.PrefabIndex,
                    name: definition.DisplayName,
                    pairedSheets: false
                );
                var template = sail.gameObject;
                sail.sailAmplifier = fullGaff.sailAmplifier;
                var rig = template.AddComponent<TopsailGaffRig>();
                rig.Family.Apply(sail: sail, donor: fullGaff);
                var gaffBody = fullGaff.GetComponent<Rigidbody>();
                SailPhysics.Configure(
                    sail: sail,
                    source: fullGaff.GetComponent<HingeJoint>(),
                    useGravity: false,
                    mass: gaffBody.mass,
                    angularDrag: gaffBody.angularDrag
                );
                float scale = TopsailGaffFittingGeometry.BaseScale(
                    data: data,
                    baseHeight: sail.installHeight
                );
                sail.currentUnroll = 0;
                rig.Sail = sail;
                rig.BaseScale = scale;
                rig.BaseArea = TopsailGaffFittingGeometry.BaseArea(data: data, scale: scale);
                rig.Data = data;
                rig.ScaleRoot =
                    sail.GetComponent<ReefEffectAnimUniversal>().overrideAnimator.transform;
                rig.FlutterAudio = SailFlutterAudio.Configure(sail: sail, donor: fullGaff);
                sail.windcenter = NewNode(name: "Gaff wind center", parent: rig.ScaleRoot);
                var clothMaterial = resources.Own(
                    material: new Material(SailMaterials.Cloth(source: fullGaff))
                );
                clothMaterial.name = definition.DisplayName + " Plain Cloth";
                rig.Canvas = resources.LoadCanvas(resource: definition.Texture);
                clothMaterial.mainTexture = rig.Canvas;
                clothMaterial.mainTextureScale = Vector2.one;
                clothMaterial.mainTextureOffset = Vector2.zero;
                sail.activeColor = 11;
                rig.TemplateMaterial = clothMaterial;
                rig.Frame = NewNode(name: "Mast fitting frame", parent: sail.transform);
                rig.AssemblyRoot = NewNode(name: "Fitted sail and spars", parent: rig.Frame);
                var clothMesh = resources.GetMesh(
                    name: "Gaff cloth",
                    part: data.Sail,
                    usage: MeshUsage.AnimatedCloth,
                    canvasUV: data.CanvasUV
                );
                BindCloth(
                    sail: sail,
                    mesh: clothMesh,
                    material: clothMaterial,
                    bone: rig.AssemblyRoot
                );
                var finishes = new Dictionary<TopsailGaffMaterial, Material>();
                var shader = Shader.Find("Standard") ?? clothMaterial.shader;
                foreach (var finish in data.Palette)
                {
                    bool cloth = finish.Material == TopsailGaffMaterial.Cloth;
                    var material = cloth
                        ? clothMaterial
                        : resources.Own(material: new Material(shader));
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
                if (Plugin.ShowReefingRopes)
                {
                    var reef = NewNode(name: "Reef points and pendants", parent: rig.AssemblyRoot);
                    var bones = new Transform[data.ReefAnchors.Length + 1];
                    for (int i = 0; i < data.ReefAnchors.Length; i++)
                        bones[i] = NewNode(
                            name: "Reef anchor " + data.ReefAnchors[i],
                            parent: reef
                        );
                    bones[bones.Length - 1] = rig.Boom;
                    rig.ReefGear = reef.gameObject.AddComponent<SkinnedMeshRenderer>();
                    rig.ReefGear.sharedMesh = TopsailGaffAssets.ReefMesh(
                        data: data,
                        resources: resources
                    );
                    rig.ReefGear.rootBone = rig.AssemblyRoot;
                    rig.ReefGear.bones = bones;
                    rig.ReefGear.quality = SkinQuality.Bone4;
                    rig.ReefGear.sharedMaterial = rig.Cord;
                    rig.ReefGear.enabled = false;
                }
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
                var blocks = data.Struck.Blocks;
                rig.MastFittings = new Transform[blocks.Length];
                for (int i = 0; i < blocks.Length; i++)
                    rig.MastFittings[i] = Hardware(
                        name: data.Routes[i].Name + " upper block",
                        part: blocks[i],
                        parent: rig.Frame
                    );
                rig.PinRails = Hardware(
                    name: "Pinrails",
                    part: data.Struck.PinRails,
                    parent: rig.Frame
                );
                rig.StowedHoops = Hardware(
                    name: "Stowed hoops",
                    part: data.Struck.StowedHoops,
                    parent: rig.PinRails
                );
                rig.Hoops = new Transform[data.HoopVertices.Length];
                for (int i = 0; i < rig.Hoops.Length; i++)
                    rig.Hoops[i] = Hardware(
                        name: "Mast hoop " + i,
                        part: data.Struck.Hoop,
                        parent: rig.Frame
                    );
                rig.StruckGaffSpar = NewNode(name: "Struck gaff", parent: rig.AssemblyRoot);
                var shaft = Hardware(
                    name: "Shaft",
                    part: data.Struck.Shaft,
                    parent: rig.StruckGaffSpar
                );
                rig.StruckFittings = Hardware(
                    name: "Struck fittings",
                    part: data.Struck.Fittings,
                    parent: shaft
                );
                shaft.localScale = new Vector3(x: 1, y: 1, z: data.StruckShaftScale);
                Hardware(name: "Heel cap", part: data.Struck.Heel, parent: rig.StruckGaffSpar);
                var tip = Hardware(
                    name: "Tip cap and halyard",
                    part: data.Struck.Tip,
                    parent: rig.StruckGaffSpar
                );
                tip.localPosition = data.StruckTipOffset;
                var struck = NewNode(name: "Struck sail", parent: rig.AssemblyRoot);
                // Jaws follow the mast diameter independently of shipyard resizing.
                rig.BoomJaws = Hardware(name: "Boom jaws", part: data.BoomJaws, parent: rig.Frame);
                rig.GaffJaws = Hardware(name: "Gaff jaws", part: data.GaffJaws, parent: rig.Frame);
                rig.StruckGaffJaws = Hardware(
                    name: "Struck gaff jaws",
                    part: data.Struck.Jaws,
                    parent: rig.Frame
                );

                Transform Hardware(string name, TopsailGaffMeshPart part, Transform parent)
                {
                    var node = NewNode(name: name, parent: parent);
                    node.gameObject.AddComponent<MeshFilter>().sharedMesh = resources.GetMesh(
                        name: name,
                        part: part,
                        usage: MeshUsage.RenderOnly
                    );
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
                struck.gameObject.AddComponent<MeshFilter>().sharedMesh = resources.GetMesh(
                    name: "Struck sail",
                    part: roll,
                    usage: MeshUsage.RenderOnly
                );
                rig.StruckRenderer = struck.gameObject.AddComponent<MeshRenderer>();
                rig.StruckClothMaterialIndex = Array.IndexOf(
                    array: roll.Materials,
                    value: TopsailGaffMaterial.Cloth
                );
                var rollMaterials = Materials(roll);
                rollMaterials[rig.StruckClothMaterialIndex] = resources.Own(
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
                SailControllers.Center(
                    sail: sail,
                    donor: fullGaff,
                    sheet: rig.SheetLineAttachment,
                    halyard: rig.HalyardTie
                );
                ConfigureCollision(rig: rig);
                SailControllers.Validate(sail: sail);
                template.SetActive(value: true);
                if (directory.sails.Length <= definition.PrefabIndex)
                    Array.Resize(array: ref directory.sails, newSize: definition.PrefabIndex + 1);
                directory.sails[definition.PrefabIndex] = template;
                Plugin.Log.LogInfo(
                    $"Registered {definition.DisplayName}: index={definition.PrefabIndex}, base luff={sail.installHeight:F2}m, native center sheet, reefing and propulsion."
                );
                return template;
            }
            catch (Exception error)
            {
                Plugin.Log.LogError($"Could not register {definition.DisplayName}: {error}");
                return null;
            }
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
