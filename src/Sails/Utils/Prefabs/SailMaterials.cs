// Returns borrowed material references. Builders own any copies they customize.
using System.Linq;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Prefabs
{
    internal static class SailMaterials
    {
        internal static Material Cloth(Sail source) =>
            source.cloth.GetComponent<SkinnedMeshRenderer>().sharedMaterial;

        internal static Material Hardware(Sail source, string name) =>
            source
                .GetComponentsInChildren<MeshRenderer>(includeInactive: true)
                .First(r => r.name == name)
                .sharedMaterial;

        internal static Material Named(string name) =>
            UnityEngine.Resources.FindObjectsOfTypeAll<Material>().First(m => m.name == name);
    }
}
