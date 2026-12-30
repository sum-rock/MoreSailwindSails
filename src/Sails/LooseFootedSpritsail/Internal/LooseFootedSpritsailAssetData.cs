// Holds independent authored mesh parts and attachment metadata for any spritsail cut.
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailAssetData
    {
        // Fixed sensor poses in Sail-local metres, Y-up; main-only exists on topsail cuts.
        internal LooseFootedSpritsailWindCenter WindCenter;
        internal LooseFootedSpritsailWindCenter? WindCenterMain;

        // Rest-local cloth poses; null fractions retain the original evenly spaced timing.
        internal float[] ReefFractions;

        // Optional topsail is appended to the same cloth mesh and triangle buffer.
        internal int TopsailVertexStart;
        internal int TopsailTriangleStart;
        internal bool HasTopsail => TopsailVertexStart > 0;
        internal LooseFootedSpritsailReefPose[] ReefPoses;

        // Immutable visuals shared by instances of this cut.
        internal SpritsailFitting[] Fittings;
        internal SpritsailRoute[] Routes;
        internal SpritsailFinish[] Palette;
        internal Vector2[] Canvas;
        internal SpritsailPanel Panel;
        internal float MastRadius;
        internal LooseFootedSpritsailMeshPart Sail;
        internal LooseFootedSpritsailMeshPart Spar;
        internal LooseFootedSpritsailMeshPart Sprit;
        internal LooseFootedSpritsailMeshPart SnotterAssembly;
        internal LooseFootedSpritsailMeshPart RotationPlate;

        // Authored inner radius about the mast axis, measured from the snotter without its rod.
        internal float CollarInnerRadius;

        // Attachment positions are relative to their corresponding mesh part's origin.
        internal Vector3 ReefLineAttachment;
        internal Vector3 SheetLineAttachment;

        // These indices address Sail.Vertices, retaining the Blender cloth vertex order.
        internal int Tack;
        internal int Throat;
        internal int Peak;
        internal int Clew;
        internal int SheetVertex;
    }

    internal struct LooseFootedSpritsailWindCenter
    {
        internal Vector3 Position;
        internal Quaternion Rotation;
    }

    internal struct LooseFootedSpritsailReefPose
    {
        internal Vector3[] Vertices;
        internal Quaternion SpritRotation;
        internal Matrix4x4 SparTransform;
    }

    internal struct LooseFootedSpritsailMeshPart
    {
        // Converts part-local positions into the authored assembly frame, in metres.
        internal Matrix4x4 RestTransform;
        internal Vector3 BoundsMin;
        internal Vector3 BoundsMax;
        internal Vector3[] Vertices;
        internal Vector3[] Normals;
        internal Vector2[] UV;

        // Materials and triangle arrays have matching submesh indices.
        internal LooseFootedSpritsailMaterial[] Materials;
        internal int[][] SubmeshTriangles;
    }

    internal enum LooseFootedSpritsailMaterial
    {
        Cloth,
        Metal,
        DarkWood,
        Black,
        Ash,
        Hemp,
    }

    internal enum SpritsailMount
    {
        Sprit,
        Yard,
        Collar,
        Rail,
        Truck,
        Lead,
        Block,
        Hoop,
        TopHoop,
        Corner,
        Bundle,
    }

    internal struct SpritsailFitting
    {
        internal string Name;
        internal SpritsailMount Kind;
        internal int Vertex;
        internal bool Topsail;
        internal LooseFootedSpritsailMeshPart Mesh;

        // Primitive arrays keep the generated static initializers small.
        internal static Vector3[] ReadVectors(float[] values)
        {
            var result = new Vector3[values.Length / 3];
            for (int i = 0; i < result.Length; i++)
                result[i] = new Vector3(
                    x: values[i * 3],
                    y: values[i * 3 + 1],
                    z: values[i * 3 + 2]
                );
            return result;
        }
    }

    internal struct SpritsailRoute
    {
        internal string Name;
        internal LooseFootedSpritsailMaterial Material;
        internal float Width;
        internal bool Closed,
            Topsail;
        internal int[] Anchors;
        internal Vector3[] Points;

        // Nonnegative indices name fittings. Negative indices encode -(cloth vertex + 1).
        internal Vector3 Point(int index, Matrix4x4[] fittings, Vector3[] cloth, float scale)
        {
            int anchor = Anchors[index];
            return anchor < 0
                ? cloth[-anchor - 1] + Points[index] * scale
                : fittings[anchor].MultiplyPoint3x4(point: Points[index]);
        }
    }

    internal struct SpritsailPanel
    {
        internal const float Height = 16;
        internal float Seam,
            Doubler,
            Cringle;
        internal Vector3 Darkening;
    }

    internal struct SpritsailFinish
    {
        internal LooseFootedSpritsailMaterial Material;
        internal Vector3 Color;
        internal float Metallic,
            Smoothness;
    }
}
