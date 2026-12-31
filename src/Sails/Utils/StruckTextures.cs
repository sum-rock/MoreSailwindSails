// The prefab directory owns one struck texture per resource across all cuts.
using System.Collections.Generic;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils
{
    internal sealed class StruckTextures : MonoBehaviour
    {
        private readonly Dictionary<string, Texture2D> textures =
            new Dictionary<string, Texture2D>();

        internal static Texture2D Get(PrefabsDirectory directory, string resource)
        {
            var owner = directory.GetComponent<StruckTextures>();
            if (!owner)
                owner = directory.gameObject.AddComponent<StruckTextures>();
            if (!owner.textures.TryGetValue(resource, out var texture))
            {
                texture = SailTexture.Load(resource: resource);
                owner.textures.Add(key: resource, value: texture);
            }
            return texture;
        }

        private void OnDestroy()
        {
            foreach (var texture in textures.Values)
                if (texture)
                    Destroy(obj: texture);
        }
    }
}
