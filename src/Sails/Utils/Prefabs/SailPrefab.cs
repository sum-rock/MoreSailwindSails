// Creates the inactive template and the sizing and dye references used by native sails.
using System;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Prefabs
{
    internal static class SailPrefab
    {
        internal static Sail Create(Transform parent, int index, string name, bool pairedSheets)
        {
            if (parent.gameObject.activeInHierarchy)
                throw new InvalidOperationException(
                    "Sail templates require an inactive container."
                );
            var root = NewNode(name: $"{index} SAIL {name}", parent: parent).gameObject;
            root.SetActive(value: false);
            root.AddComponent<Rigidbody>();
            root.AddComponent<HingeJoint>();
            var connections = root.AddComponent<SailConnections>();
            var sail = root.AddComponent<Sail>();
            sail.prefabIndex = index;
            sail.sailName = name;
            connections.sail = sail;
            if (pairedSheets)
                root.AddComponent<JibAngleMaster>();

            // Shipyard Expansion scales the animator transform. Sail.ChangeSailColor
            // also needs the reef component even though each family animates its own cloth.
            var scale = NewNode(name: "Sail scale", parent: root.transform);
            var reef = root.AddComponent<ReefEffectAnimUniversal>();
            reef.enabled = false;
            reef.overrideAnimator = scale.gameObject.AddComponent<Animator>();
            reef.overrideAnimator.enabled = false;
            return sail;
        }

        // Native sizing and color APIs require Cloth even for procedural meshes.
        // Fisherman's sails supply baked weights and drive their visible surfaces separately.
        internal static SkinnedMeshRenderer BindCloth(
            Sail sail,
            Mesh mesh,
            Material material,
            Transform bone = null
        )
        {
            var scale = sail.GetComponent<ReefEffectAnimUniversal>().overrideAnimator.transform;
            var cloth = NewNode(name: "Cloth", parent: scale);
            if (bone)
            {
                var weights = new BoneWeight[mesh.vertexCount];
                for (int i = 0; i < weights.Length; i++)
                    weights[i].weight0 = 1;
                mesh.boneWeights = weights;
            }
            mesh.bindposes = new[] { Matrix4x4.identity };
            var renderer = cloth.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.sharedMaterial = material;
            renderer.rootBone = bone ? bone : cloth;
            renderer.bones = new[] { renderer.rootBone };
            renderer.enabled = bone;
            renderer.updateWhenOffscreen = bone;
            sail.cloth = cloth.gameObject.AddComponent<Cloth>();
            sail.cloth.enabled = false;
            if (bone)
                sail.cloth.coefficients = new ClothSkinningCoefficient[mesh.vertexCount];
            return renderer;
        }

        // SailShadowCol resolves its sail exactly two parents above the sample mesh.
        internal static BoxCollider Shadow(Transform frame, Mesh mesh, Vector3 scale)
        {
            var node = NewNode(name: "Wind shadow", parent: frame);
            node.localScale = scale;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            node.gameObject.AddComponent<SailShadowCol>();
            return node.gameObject.AddComponent<BoxCollider>();
        }

        internal static Transform NewNode(string name, Transform parent)
        {
            var node = new GameObject(name: name).transform;
            node.SetParent(parent: parent, worldPositionStays: false);
            return node;
        }
    }
}
