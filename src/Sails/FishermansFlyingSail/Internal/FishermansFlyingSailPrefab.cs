// Builds and registers the Flying Sail prefab.
using System;
using System.Collections.Generic;
using MoreSailwindSails.Sails.Utils;
using MoreSailwindSails.Sails.Utils.Definitions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailPrefab
    {
        internal const int SourceIndex = 110;

        private static readonly Dictionary<int, FishermansFlyingSailAnimation> animations =
            new Dictionary<int, FishermansFlyingSailAnimation>();

        internal static FishermansFlyingSailAnimation GetAnimation(int prefabIndex) =>
            animations[prefabIndex];

        internal static GameObject Register(
            PrefabsDirectory directory,
            SailDefinition<FishermansFlyingSailMeshData> definition,
            GameObject current
        )
        {
            int prefabIndex = definition.PrefabIndex;
            GameObject container = null;
            Mesh mesh = null;
            Mesh shadowMesh = null;
            Mesh knotMesh = null;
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
                        "The Flying Sail donor requires Cloth with a SkinnedMeshRenderer."
                    );

                // Bake the smaller size into the fabric so it is the new 100%.
                var geometry = FishermansFlyingSailGeometry.Create(
                    data: definition.CreateAsset(),
                    width: sourceSail.installHeight / 3f
                );

                // An inactive parent prevents Awake/Start from running on our
                // template. Installed copies retain activeSelf=true and initialize normally.
                container = new GameObject("FishermansFlyingSail Prefabs");
                var assets = container.AddComponent<FishermansFlyingSailAssets>();
                assets.Canvas = SailTexture.Load(resource: definition.Texture);
                container.SetActive(false);
                container.transform.SetParent(directory.transform, false);
                var clone = Object.Instantiate(source, container.transform, false);
                clone.name = $"{prefabIndex} SAIL {definition.DisplayName}";
                var sail = clone.GetComponent<Sail>();
                sail.installHeight = geometry.Corners[0].x - geometry.Corners[2].x;
                sail.prefabIndex = prefabIndex;
                sail.sailName = definition.DisplayName;
                sail.category = SailCategory.other;
                sail.obsolete = false;
                sail.minAngle = -geometry.Animation.Travel.MaximumAngle;
                sail.maxAngle = geometry.Animation.Travel.MaximumAngle;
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

                mesh = new Mesh { name = "FishermansFlyingSail Trapezoid Cloth" };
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
                shadowMesh = new Mesh { name = "FishermansFlyingSail Shadow Samples" };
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
                FishermansFlyingSailRig.Configure(sail, geometry, mesh, shadowMesh);
                var route = sail.GetComponent<FishermansFlyingSailRig>().SupportLine;
                route.Knots = FishermansFlyingSailKnots.TryCreate(
                    route.transform,
                    route.NativeSheets[0].ropeWidth,
                    out knotMesh
                );
                FishermansFlyingSailAppearance.Configure(sail: sail, canvas: assets.Canvas);
                clone.SetActive(true);
                sail.SetSailArea();

                string registrationMessage =
                    $"Registered {definition.DisplayName}: source={SourceIndex}, index={prefabIndex}, "
                    + $"vertices={mesh.vertexCount}, corners=4, luffWidthRatio=2, edgeSlope=20, mastTies=0.4572m, "
                    + $"baseWidth={-geometry.Corners[0].z:F2}m, baseLuff={sail.installHeight:F2}m, "
                    + $"area={sail.sailArea:F2}.";

                if (directory.sails.Length <= prefabIndex)
                    Array.Resize(ref directory.sails, prefabIndex + 1);
                directory.sails[prefabIndex] = clone;
                assets.Meshes = new[] { mesh, shadowMesh, knotMesh };
                animations[prefabIndex] = geometry.Animation;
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
                if (knotMesh)
                    Object.Destroy(knotMesh);
                Plugin.Log.LogError($"Could not register {definition.DisplayName}: {exception}");
                return null;
            }
        }
    }
}
