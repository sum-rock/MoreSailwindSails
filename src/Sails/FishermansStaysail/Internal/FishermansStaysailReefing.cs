// Draws the authored bundle on the physical stay over the fitted sail span.
using MoreSailwindSails.Sails.Utils;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailReefing : MonoBehaviour
    {
        [SerializeField]
        private Texture2D canvas;
        public MeshRenderer Bundle;
        private Material bundleMaterial;

        private void OnDestroy()
        {
            if (bundleMaterial)
                Object.Destroy(obj: bundleMaterial);
        }

        internal static FishermansStaysailReefing Create(Sail sail, FishermansStaysailBundle bundle)
        {
            var result = sail.gameObject.AddComponent<FishermansStaysailReefing>();
            result.canvas = bundle.Canvas;
            var roll = new GameObject(sail.sailName + " struck");
            roll.transform.SetParent(parent: sail.transform, worldPositionStays: false);
            roll.AddComponent<MeshFilter>().sharedMesh = bundle.Mesh;
            result.Bundle = roll.AddComponent<MeshRenderer>();
            result.Bundle.sharedMaterial = sail
                .cloth.GetComponent<SkinnedMeshRenderer>()
                .sharedMaterial;
            result.Bundle.enabled = false;
            return result;
        }

        internal void DrawBundle(
            Vector3 foreHead,
            Vector3 aftHead,
            Vector3 mastAxis,
            float scale,
            Material material,
            bool visible
        )
        {
            Bundle.enabled = visible;
            if (!visible)
                return;
            var head = aftHead - foreHead;
            if (!bundleMaterial)
            {
                bundleMaterial = new Material(material);
                SailTexture.Apply(material: bundleMaterial, canvas: canvas);
            }
            bundleMaterial.color = material.color;
            if (Bundle.sharedMaterial != bundleMaterial)
                Bundle.sharedMaterial = bundleMaterial;

            // The bake spans local Z from zero to one, with folds below the stay.
            var roll = Bundle.transform;
            roll.SetPositionAndRotation(foreHead, Quaternion.LookRotation(head, mastAxis));
            roll.localScale = new Vector3(scale, scale, head.magnitude);
        }
    }
}
