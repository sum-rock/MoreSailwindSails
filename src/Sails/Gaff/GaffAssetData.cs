// Holds independent authored mesh parts and attachment metadata for any gaff cut.
using UnityEngine;

namespace MoreSailwindSails.Sails.Gaff
{
    internal sealed class GaffAssetData
    {
        // Fixed sensor poses in Sail-local metres, Y-up; main-only exists on topsail cuts.
        internal GaffWindCenter WindCenter;
        internal GaffWindCenter? WindCenterMain;

        // Rest-local cloth poses; null fractions retain the original evenly spaced timing.
        internal float[] ReefFractions;

        // Optional topsail is appended to the same cloth mesh and triangle buffer.
        internal int TopsailVertexStart;
        internal int TopsailTriangleStart;
        internal bool HasTopsail => TopsailVertexStart > 0;
        internal GaffReefPose[] ReefPoses;
        internal GaffMeshPart Sail;
        internal GaffMeshPart Struck;
        internal Vector3 StruckHalyardRoute;
        internal Vector3 StruckHalyardTie;
        internal Vector3 StruckSheetLineAttachment;
        internal GaffMeshPart GaffSpar;
        internal GaffMeshPart Boom;
        internal GaffMeshPart BoomJaws;
        internal GaffMeshPart GaffJaws;
        internal GaffMeshPart StruckJaws;

        // Authored mast radius for fittings without a usable mast collider.
        internal float ReferenceMastRadius;

        // Attachment positions are relative to their corresponding mesh part's origin.
        internal Vector3 HalyardRoute;
        internal Vector3 HalyardTie;
        internal Vector3 SheetLineAttachment;

        // These indices address Sail.Vertices, retaining the Blender cloth vertex order.
        internal int Tack;
        internal int Throat;
        internal int Peak;
        internal int Clew;
    }

    internal struct GaffWindCenter
    {
        internal Vector3 Position;
        internal Quaternion Rotation;
    }

    internal struct GaffReefPose
    {
        internal Vector3[] Vertices;
        internal Matrix4x4 GaffSparTransform;
    }

    internal struct GaffMeshPart
    {
        // Converts part-local positions into the authored assembly frame, in metres.
        internal Matrix4x4 RestTransform;
        internal Vector3 BoundsMin;
        internal Vector3 BoundsMax;
        internal Vector3[] Vertices;
        internal Vector3[] Normals;
        internal Vector2[] UV;

        // Materials and triangle arrays have matching submesh indices.
        internal GaffMaterial[] Materials;
        internal int[][] SubmeshTriangles;
    }

    internal enum GaffMaterial
    {
        Cloth,
        Metal,
        DarkWood,
        Black,
    }
}
