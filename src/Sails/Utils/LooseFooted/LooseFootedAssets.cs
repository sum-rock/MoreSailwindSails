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
