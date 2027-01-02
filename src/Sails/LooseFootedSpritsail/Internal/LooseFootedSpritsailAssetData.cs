// Holds independent authored mesh parts and attachment metadata for any spritsail cut.
using System;
using MoreSailwindSails.Sails.Utils.LooseFooted;
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailAssetData
        : SailBake<(HardwareFinish<LooseFootedSpritsailMaterial>[] Palette, Vector2[] CanvasUV)>
    {
        internal LooseFootedSpritsailStruck Struck;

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

        internal SpritsailRoute[] VisibleRoutes(bool showReefingRopes) =>
            showReefingRopes
                ? Routes
                : Array.FindAll(
                    Routes,
                    route => !route.Name.StartsWith("Brail", StringComparison.Ordinal)
                );

        internal HardwareFinish<LooseFootedSpritsailMaterial>[] Palette
        {
            get => Build.Palette;
            set => Build.Palette = value;
        }
        internal Vector2[] CanvasUV
        {
            get => Build.CanvasUV;
            set => Build.CanvasUV = value;
        }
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

    internal sealed class LooseFootedSpritsailMeshPart : SailMeshPart<LooseFootedSpritsailMaterial>
    {
        // Converts part-local positions into the authored assembly frame, in metres.
        internal Matrix4x4 RestTransform;
        internal Vector3 BoundsMin;
        internal Vector3 BoundsMax;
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
        internal bool IsBrailCringle =>
            Kind == SpritsailMount.Corner && Name.StartsWith("Brail", StringComparison.Ordinal);

        internal string Name;
        internal SpritsailMount Kind;
        internal int Vertex;
        internal bool Topsail;
        internal LooseFootedSpritsailMeshPart Mesh;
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
}
