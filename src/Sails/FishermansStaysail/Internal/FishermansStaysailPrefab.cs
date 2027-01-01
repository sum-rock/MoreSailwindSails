// Builds a staysail template from the configured cut and the native jib donor.
using System;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Prefabs;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailPrefab
    {
        internal const int SourceIndex = 110;
        internal const float TemplateHeadSlope = 20f;

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<FishermansStaysailMeshData> definition,
            GameObject current,
            SailResources resources
        )
        {
            int prefabIndex = definition.PrefabIndex;
            try
            {
                if (
                    current
                    && directory.sails.Length > prefabIndex
                    && directory.sails[prefabIndex] == current
                )
                    return current;
                if (directory.sails.Length > prefabIndex && directory.sails[prefabIndex])
                    throw new InvalidOperationException(
                        $"Sail index {prefabIndex} is already occupied; no sail was replaced."
                    );

                var source =
                    directory.sails.Length > SourceIndex ? directory.sails[SourceIndex] : null;
                var sourceSail = source ? source.GetComponent<Sail>() : null;
                if (!sourceSail || sourceSail.prefabIndex != SourceIndex)
                    throw new InvalidOperationException(
                        $"Expected a Sail component with prefab index {SourceIndex} on the donor."
                    );
                // An inactive parent prevents Awake/Start from running on our
                // template. Installed copies retain activeSelf=true and initialize normally.
                var container = resources.CreateContainer(
                    name: definition.DisplayName + " Prefabs"
                );
                var canvas = resources.LoadCanvas(resource: definition.Texture);
                var sail = SailPrefab.Create(
                    parent: container.transform,
                    index: prefabIndex,
                    name: definition.DisplayName,
                    pairedSheets: true
                );
                var template = sail.gameObject;
                sail.sailAmplifier = sourceSail.sailAmplifier;
                sail.upwindEfficiency = sourceSail.upwindEfficiency;
                sail.currentUnroll = sourceSail.currentUnroll;
                var sourceData = definition.CreateAsset();
                definition.Runtime = sourceData.FittingCopy();
                var geometry = FishermansStaysailMeshFitting.Fit(
                    data: sourceData,
                    width: sourceSail.installHeight,
                    headSlope: TemplateHeadSlope
                );
                sail.installHeight = sourceSail.installHeight;
                sail.category = SailCategory.staysail;
                var checker = sourceSail.GetComponent<SailConnections>().colChecker;
                SailPhysics.Configure(
                    sail: sail,
                    source: sourceSail.GetComponent<HingeJoint>(),
                    useGravity: true,
                    mass: 0.1f,
                    angularDrag: 1f,
                    minAngle: checker.startMinAngle,
                    maxAngle: checker.startMaxAngle
                );
                SailControllers.Paired(sail: sail, donor: sourceSail);

                var mesh = resources.CreateMesh(name: definition.DisplayName + " Trapezoid Cloth");
                mesh.vertices = geometry.Vertices;
                mesh.triangles = geometry.Triangles;
                mesh.uv = geometry.UV;
                mesh.boneWeights = geometry.Weights;
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var shadowMesh = resources.CreateMesh(
                    name: definition.DisplayName + " Shadow Samples"
                );
                shadowMesh.vertices = FishermansStaysailShadowGeometry.Samples(
                    vertices: geometry.Vertices
                );
                // SailShadowCol reads only vertices; its separate BoxCollider receives rays.
                shadowMesh.RecalculateBounds();
                FishermansStaysailRig.Configure(
                    sail: sail,
                    donor: sourceSail,
                    data: geometry,
                    mesh: mesh,
                    shadowMesh: shadowMesh,
                    bundle: FishermansStaysailBundle.Get(directory: directory, resources: resources)
                );
                FishermansStaysailAppearance.Configure(sail: sail, canvas: canvas);
                SailControllers.Validate(sail: sail);
                template.SetActive(true);
                sail.SetSailArea();

                string registrationMessage =
                    $"Registered {definition.DisplayName}: source={SourceIndex}, index={prefabIndex}, "
                    + $"vertices={mesh.vertexCount}, corners=4, authoredAnimation=true, "
                    + $"area={sail.sailArea:F2}.";

                if (directory.sails.Length <= prefabIndex)
                    Array.Resize(ref directory.sails, prefabIndex + 1);
                directory.sails[prefabIndex] = template;
                Plugin.Log.LogInfo(registrationMessage);
                return template;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError($"Could not register {definition.DisplayName}: {exception}");
                return null;
            }
        }
    }
}
