// Owns one immutable gathered mesh per prefab directory for all staysail cuts.
using MoreSailwindSails.Sails.Utils;
using MoreSailwindSails.Sails.Utils.Definitions;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal sealed class FishermansStaysailBundle : MonoBehaviour
    {
        internal Mesh Mesh { get; private set; }
        internal Texture2D Canvas { get; private set; }

        internal static FishermansStaysailBundle Get(PrefabsDirectory directory)
        {
            var owner = directory.GetComponent<FishermansStaysailBundle>();
            if (owner && owner.Mesh)
                return owner;
            var definition = DefinitionReader.Read<StruckDefinition>(
                resource: "FishermansStaysail.family.json"
            );
            definition.ValidateStruck(family: "FishermansStaysail", kind: BakeKind.StaysailStruck);
            var data = definition.StruckResource.Read(r => new FishermansStaysailStruck(r: r));
            if (!owner)
                owner = directory.gameObject.AddComponent<FishermansStaysailBundle>();
            owner.Canvas = StruckTextures.Get(
                directory: directory,
                resource: definition.StruckTexture
            );
            owner.Mesh = new Mesh
            {
                name = "Gathered Fisherman's Staysail",
                vertices = data.Vertices,
                normals = data.Normals,
                uv = data.UV,
                triangles = data.Triangles,
            };
            owner.Mesh.RecalculateTangents();
            return owner;
        }

        private void OnDestroy()
        {
            if (Mesh)
                Destroy(obj: Mesh);
        }
    }
}
