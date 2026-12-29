// Owns only prefab-created meshes, canvas and materials; installed instances borrow these assets.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailAssets : MonoBehaviour
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Material> materials = new List<Material>();

        internal Mesh Own(Mesh mesh)
        {
            meshes.Add(item: mesh);
            return mesh;
        }

        internal Material Own(Material material)
        {
            materials.Add(item: material);
            return material;
        }

        private Texture2D canvas;

        // Repeat one cloth width horizontally. Vertical UV stores the distance to
        // a corner in authored metres, so the two doublers follow the cloth folds.
        internal Texture2D Canvas(SpritsailPanel panel)
        {
            const int width = 128,
                height = 256;
            canvas = new Texture2D(
                width: width,
                height: height,
                textureFormat: TextureFormat.RGBA32,
                mipChain: true,
                linear: true
            )
            {
                name = "Spritsail canvas",
                wrapModeV = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float distance = (y + .5f) * SpritsailPanel.Height / height;
                int layers =
                    (x + .5f < width * panel.Seam ? 1 : 0)
                    + (distance < panel.Doubler ? 1 : 0)
                    + (distance < panel.Cringle ? 1 : 0);
                var tint = panel.Darkening * layers;
                pixels[y * width + x] = new Color(r: 1 - tint.x, g: 1 - tint.y, b: 1 - tint.z);
            }
            canvas.SetPixels32(pixels);
            canvas.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return canvas;
        }

        private void OnDestroy() => Release();

        internal void Release()
        {
            foreach (var mesh in meshes)
                if (mesh)
                    Destroy(obj: mesh);
            foreach (var material in materials)
                if (material)
                    Destroy(obj: material);
            if (canvas)
                Destroy(obj: canvas);
            canvas = null;
            meshes.Clear();
            materials.Clear();
        }
    }
}
