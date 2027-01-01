// Builds the hardware finish palette shared by loose-footed sail builders.
using System.Collections.Generic;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    internal static class LooseFootedAssets
    {
        internal static Dictionary<T, Material> Finishes<T>(
            SailResources resources,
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
                var material = resources.Own(material: new Material(shader));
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
    }
}
