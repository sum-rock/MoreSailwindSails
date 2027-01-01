// Holds the texture and private materials on the template container, outside rig clones.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Resources
{
    internal sealed class SailCanvas : MonoBehaviour
    {
        internal Texture2D Texture;
        internal readonly List<Material> Materials = new List<Material>();

        private void OnDestroy()
        {
            foreach (var material in Materials)
                if (material)
                    Destroy(obj: material);
            Materials.Clear();
            if (Texture)
                Destroy(obj: Texture);
            Texture = null;
        }
    }
}
