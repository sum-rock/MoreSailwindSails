// Owns only prefab-created meshes, canvas and materials; installed instances borrow these assets.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    internal sealed class LooseFootedAssets : MonoBehaviour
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

        internal Dictionary<T, Material> Finishes<T>(
            HardwareFinish<T>[] palette,
            Material cloth,
            string prefix
        )
            where T : struct
        {
            var finishes = new Dictionary<T, Material>();
            var shader = Shader.Find("Standard") ?? cloth.shader;
            foreach (var finish in palette)
            {
                var color = finish.Color;
                var material = Own(material: new Material(shader));
                material.name = prefix + " " + finish.Material;
                material.color = new Color(r: color.x, g: color.y, b: color.z).gamma;
                if (material.HasProperty("_Metallic"))
                    material.SetFloat("_Metallic", finish.Metallic);
                if (material.HasProperty("_Glossiness"))
                    material.SetFloat("_Glossiness", finish.Smoothness);
                finishes.Add(key: finish.Material, value: material);
            }
            return finishes;
        }

        private Texture2D canvas;

        internal Texture2D LoadCanvas(string resource)
        {
            canvas = SailTexture.Load(resource: resource);
            return canvas;
        }

        // Repeat one cloth width horizontally. Vertical UV stores the distance to
        // a corner in authored metres, so the two doublers follow the cloth folds.
        internal Texture2D Canvas(CanvasPanel panel)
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
                name = "Loose footed canvas",
                wrapModeV = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float distance = (y + .5f) * CanvasPanel.Height / height;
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
