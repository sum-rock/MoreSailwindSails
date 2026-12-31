// Loads an embedded dye multiplier. The caller owns the returned texture.
using System.IO;
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils
{
    internal static class SailTexture
    {
        internal static void Apply(Material material, Texture2D canvas)
        {
            material.mainTexture = canvas;
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
        }

        internal static Texture2D Load(string resource)
        {
            byte[] bytes;
            using (var stream = typeof(SailTexture).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null)
                    throw new InvalidDataException($"Missing sail texture {resource}.");
                using (var reader = new BinaryReader(input: stream))
                    bytes = reader.ReadBytes(count: checked((int)stream.Length));
            }

            var texture = new Texture2D(
                width: 2,
                height: 2,
                textureFormat: TextureFormat.RGBA32,
                mipChain: true,
                linear: true
            );
            try
            {
                if (!texture.LoadImage(data: bytes, markNonReadable: true))
                    throw new InvalidDataException($"Cannot decode sail texture {resource}.");
                texture.name = resource;
                texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }
            catch
            {
                Object.Destroy(obj: texture);
                throw;
            }
        }
    }
}
