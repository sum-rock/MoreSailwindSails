// A baked part keeps its placement metadata after construction. Only explicitly
// static geometry can lose its CPU buffers.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Resources
{
    internal enum MeshUsage
    {
        Readable,
        RenderOnly,
        RenderWithFittingVertices,
        AnimatedCloth,
        AnimatedClothWithoutUV,
    }

    internal abstract class SailMeshPart
    {
        internal (BakedMeshResource Resource, string Section) Key;
        internal Vector3[] Vertices;
        internal Vector3[] Normals;
        internal Vector2[] UV;
        internal int[][] SubmeshTriangles;

        internal abstract void ReleaseMaterials();

        internal void Finish(MeshUsage usage)
        {
            if (usage == MeshUsage.Readable)
                return;
            Normals = null;
            if (usage == MeshUsage.AnimatedCloth)
                return;
            UV = null;
            if (usage == MeshUsage.AnimatedClothWithoutUV)
                return;
            SubmeshTriangles = null;
            if (usage == MeshUsage.RenderOnly)
                Vertices = null;
        }
    }

    // Shared hardware needs its submesh assignments until the last cut is built.
    internal abstract class SailMeshPart<TMaterial> : SailMeshPart
    {
        internal TMaterial[] Materials;

        internal override void ReleaseMaterials() => Materials = null;
    }
}
