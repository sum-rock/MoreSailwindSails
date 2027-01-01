// Supplies the shared gathered staysail and its canvas to each cut.
using MoreSailwindSails.Sails.Utils;
using MoreSailwindSails.Sails.Utils.Definitions;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansStaysail
{
    internal struct FishermansStaysailBundle
    {
        internal Mesh Mesh { get; private set; }
        internal Texture2D Canvas { get; private set; }

        internal static FishermansStaysailBundle Get(
            PrefabsDirectory directory,
            SailResources resources
        )
        {
            var definition = DefinitionReader.Read<StruckDefinition>(
                resource: "FishermansStaysail.family.yaml"
            );
            definition.ValidateStruck(family: "FishermansStaysail", kind: BakeKind.StaysailStruck);
            return new FishermansStaysailBundle
            {
                Canvas = StruckTextures.Get(
                    directory: directory,
                    resource: definition.StruckTexture
                ),
                Mesh = resources.GetStaticMesh(
                    key: (definition.StruckResource, "Bundle"),
                    build: Build
                ),
            };

            Mesh Build()
            {
                var data = definition.StruckResource.Read(r => new FishermansStaysailStruck(r: r));
                var mesh = resources.CreateMesh(name: "Gathered Fisherman's Staysail");
                mesh.vertices = data.Vertices;
                mesh.normals = data.Normals;
                mesh.uv = data.UV;
                mesh.triangles = data.Triangles;
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
