// Builds a staysail template from the configured cut and the native jib donor.
using System;
using MoreSailwindSails.Sails.Utils;
using MoreSailwindSails.Sails.Utils.Definitions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal static class FishermansStaysailPrefab
    {
        internal const int SourceIndex = 110;
        internal const float TemplateHeadSlope = 20f;

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<FishermansStaysailMeshData> definition,
            GameObject current
        )
        {
            int prefabIndex = definition.PrefabIndex;
            GameObject container = null;
            Mesh mesh = null;
            Mesh shadowMesh = null;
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
                var sourceRenderer = sourceSail.cloth
                    ? sourceSail.cloth.GetComponent<SkinnedMeshRenderer>()
                    : null;
                if (!sourceRenderer)
                    throw new InvalidOperationException(
                        "The staysail donor requires Cloth with a SkinnedMeshRenderer."
                    );

                // An inactive parent prevents Awake/Start from running on our
                // template. Installed copies retain activeSelf=true and initialize normally.
                container = new GameObject(definition.DisplayName + " Prefabs");
                var assets = container.AddComponent<FishermansStaysailAssets>();
                assets.Canvas = SailTexture.Load(resource: definition.Texture);
                container.SetActive(false);
                container.transform.SetParent(directory.transform, false);
                var clone = Object.Instantiate(source, container.transform, false);
                var geometry = FishermansStaysailMeshFitting.Fit(
                    data: definition.CreateAsset(),
                    width: sourceSail.installHeight,
                    headSlope: TemplateHeadSlope
                );
                clone.name = $"{prefabIndex} SAIL {definition.DisplayName}";
                var sail = clone.GetComponent<Sail>();
                sail.prefabIndex = prefabIndex;
                sail.sailName = definition.DisplayName;
                sail.category = SailCategory.staysail;
                sail.obsolete = false;
                var checker = sail.GetComponent<SailConnections>().colChecker;
                sail.minAngle = checker.startMinAngle;
                sail.maxAngle = checker.startMaxAngle;
                var hinge = sail.GetComponent<HingeJoint>();
                var limits = hinge.limits;
                limits.min = sail.minAngle;
                limits.max = sail.maxAngle;
                hinge.limits = limits;
                hinge.useLimits = true;
                // Changing the menu category must not change the donor's trim dynamics.
                var body = sail.GetComponent<Rigidbody>();
                body.mass = 0.1f;
                body.angularDrag = 1f;

                mesh = new Mesh { name = definition.DisplayName + " Trapezoid Cloth" };
                mesh.vertices = geometry.Vertices;
                mesh.triangles = geometry.Triangles;
                mesh.uv = geometry.UV;
                mesh.boneWeights = geometry.Weights;
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                shadowMesh = new Mesh { name = definition.DisplayName + " Shadow Samples" };
                shadowMesh.vertices = FishermansStaysailShadowGeometry.Samples(
                    vertices: geometry.Vertices
                );
                // SailShadowCol reads only vertices; its separate BoxCollider receives rays.
                shadowMesh.RecalculateBounds();
                FishermansStaysailRig.Configure(
                    sail: sail,
                    data: geometry,
                    mesh: mesh,
                    shadowMesh: shadowMesh,
                    bundle: FishermansStaysailBundle.Get(directory: directory)
                );
                FishermansStaysailAppearance.Configure(sail: sail, canvas: assets.Canvas);
                clone.SetActive(true);
                sail.SetSailArea();

                string registrationMessage =
                    $"Registered {definition.DisplayName}: source={SourceIndex}, index={prefabIndex}, "
                    + $"vertices={mesh.vertexCount}, corners=4, authoredAnimation=true, "
                    + $"area={sail.sailArea:F2}.";

                if (directory.sails.Length <= prefabIndex)
                    Array.Resize(ref directory.sails, prefabIndex + 1);
                directory.sails[prefabIndex] = clone;
                assets.Meshes = new[] { mesh, shadowMesh };
                Plugin.Log.LogInfo(registrationMessage);
                return clone;
            }
            catch (Exception exception)
            {
                if (container)
                    Object.Destroy(container);
                if (mesh)
                    Object.Destroy(mesh);
                if (shadowMesh)
                    Object.Destroy(shadowMesh);
                Plugin.Log.LogError($"Could not register {definition.DisplayName}: {exception}");
                return null;
            }
        }
    }
}
