// Builds and registers the Flying Sail prefab.
using System;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Prefabs;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailPrefab
    {
        internal const int SourceIndex = 110;

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<FishermansFlyingSailMeshData> definition,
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
                // Bake the smaller size into the fabric so it is the new 100%.
                var geometry = FishermansFlyingSailGeometry.Create(
                    data: definition.CreateAsset(),
                    width: sourceSail.installHeight / 3f
                );

                // An inactive parent prevents Awake/Start from running on our
                // template. Installed copies retain activeSelf=true and initialize normally.
                var container = resources.CreateContainer(name: "FishermansFlyingSail Prefabs");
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
                sail.installHeight = geometry.Corners[0].x - geometry.Corners[2].x;
                sail.category = SailCategory.other;

                SailPhysics.Configure(
                    sail: sail,
                    source: sourceSail.GetComponent<HingeJoint>(),
                    useGravity: true,
                    mass: 0.1f,
                    angularDrag: 1f,
                    minAngle: -geometry.Animation.Travel.MaximumAngle,
                    maxAngle: geometry.Animation.Travel.MaximumAngle
                );
                SailControllers.Paired(sail: sail, donor: sourceSail);

                var mesh = resources.CreateMesh(name: "FishermansFlyingSail Trapezoid Cloth");
                mesh.vertices = geometry.Vertices;
                mesh.triangles = geometry.Triangles;
                mesh.uv = geometry.UV;
                var weights = new BoneWeight[mesh.vertexCount];
                for (int i = 0; i < weights.Length; i++)
                    weights[i].weight0 = 1;
                mesh.boneWeights = weights;
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var shadowMesh = resources.CreateMesh(name: "FishermansFlyingSail Shadow Samples");
                // Native shadow checking casts one ray per vertex per frame.
                // Use a coarse 3x3 sample grid, not all 825 cloth vertices.
                var shadowPoints = new Vector3[9];
                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                {
                    shadowPoints[row * 3 + col] = geometry.Vertices[
                        row
                            * (FishermansFlyingSailGeometry.Rows / 2)
                            * (FishermansFlyingSailGeometry.Columns + 1)
                            + col * (FishermansFlyingSailGeometry.Columns / 2)
                    ];
                    // Fixed center-plane samples are neutral between tacks.
                    shadowPoints[row * 3 + col].y = 0;
                }
                shadowMesh.vertices = shadowPoints;
                // SailShadowCol reads only vertices; its separate BoxCollider receives rays.
                shadowMesh.RecalculateBounds();
                FishermansFlyingSailRig.Configure(
                    sail: sail,
                    donor: sourceSail,
                    data: geometry,
                    mesh: mesh,
                    shadowMesh: shadowMesh
                );
                var route = sail.GetComponent<FishermansFlyingSailRig>().SupportLine;
                route.Knots = FishermansFlyingSailKnots.TryCreate(
                    route.transform,
                    route.NativeSheets[0].ropeWidth,
                    out var knotMesh
                );
                if (knotMesh)
                    resources.OwnStaticMesh(mesh: knotMesh);
                definition.Runtime = geometry.AnimationOnly();
                FishermansFlyingSailAppearance.Configure(sail: sail, canvas: canvas);
                SailControllers.Validate(sail: sail);
                template.SetActive(true);
                sail.SetSailArea();

                string registrationMessage =
                    $"Registered {definition.DisplayName}: source={SourceIndex}, index={prefabIndex}, "
                    + $"vertices={mesh.vertexCount}, corners=4, luffWidthRatio=2, edgeSlope=20, mastTies=0.4572m, "
                    + $"baseWidth={-geometry.Corners[0].z:F2}m, baseLuff={sail.installHeight:F2}m, "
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
