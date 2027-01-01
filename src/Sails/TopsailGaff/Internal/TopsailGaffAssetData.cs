// Holds independent authored mesh parts and attachment metadata for any gaff cut.
using MoreSailwindSails.Sails.Utils.Resources;
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffAssetData
        : SailBake<(
            Vector2[] CanvasUV,
            TopsailGaffReefLine[] ReefLines,
            TopsailGaffFinish[] Palette
        )>
    {
        internal TopsailGaffStruck Struck;

        // Full sail plan, then the remaining panels after each auxiliary strike.
        // Positions are in Sail-local metres, Y-up.
        internal TopsailGaffWindCenter WindCenter;
        internal TopsailGaffWindCenter? WindCenterMainTop;
        internal TopsailGaffWindCenter? WindCenterMain;

        // Rest-local cloth poses; null fractions retain the original evenly spaced timing.
        internal float[] ReefFractions;

        internal Vector2[] CanvasUV
        {
            get => Build.CanvasUV;
            set => Build.CanvasUV = value;
        }
        internal int[] ReefAnchors;
        internal TopsailGaffReefLine[] ReefLines
        {
            get => Build.ReefLines;
            set => Build.ReefLines = value;
        }

        // Optional topsail is appended to the same cloth mesh and triangle buffer.
        internal int TopsailVertexStart;
        internal int TopsailTriangleStart;
        internal bool HasTopsail => TopsailVertexStart > 0;
        internal float TopsailStrikeFraction = 0.2f;

        // Ringtail cloth follows the topsail. Lashings stay on the main boom,
        // while the club ties release before the club starts to descend.
        internal float RingtailStrikeFraction;
        internal int RingtailVertexStart;
        internal int RingtailTriangleStart;
        internal bool HasRingtail => RingtailVertexStart > 0;
        internal TopsailGaffMeshPart RingtailBoom;
        internal TopsailGaffMeshPart RingtailClub;
        internal TopsailGaffMeshPart RingtailBoomLashings;
        internal TopsailGaffMeshPart RingtailClubTies;

        // Local attachment points for the second lift on suspended ringtail yards.
        internal (Vector3 Gaff, Vector3 Club)? ForwardHalyard;
        internal TopsailGaffReefPose[] ReefPoses;
        internal TopsailGaffMeshPart Sail;
        internal float GaffLength;
        internal float BoomLength;

        // Keep clearance at both spar ends, even when the boom is shorter than the gaff.
        internal float StruckLength => Mathf.Min(GaffLength - 0.185f, BoomLength - 0.695f);
        internal float StruckShaftScale => GaffLength / Struck.GaffLength;
        internal Vector3 StruckTipOffset => Vector3.forward * (Struck.GaffLength - GaffLength);
        internal Vector3 StruckHalyardRoute => Struck.HalyardRoute + StruckTipOffset;

        // The roll runs along -Z. Compensate for scaling about the assembly origin
        // so its mast-side edge stays fixed.
        internal float StruckScale
        {
            get
            {
                var roll = Struck.Roll;
                return StruckLength / (roll.BoundsMax.z - roll.BoundsMin.z);
            }
        }

        internal float StruckOffset => Struck.Roll.BoundsMax.z * (1 - StruckScale);

        internal TopsailGaffMeshPart GaffSpar;
        internal TopsailGaffMeshPart Boom;
        internal TopsailGaffMeshPart BoomFittings;
        internal TopsailGaffMeshPart TopBlock;
        internal TopsailGaffMeshPart SheetBlock;
        internal Vector3[] SheetPath;
        internal TopsailGaffFinish[] Palette
        {
            get => Build.Palette;
            set => Build.Palette = value;
        }
        internal TopsailGaffRoute[] Routes;
        internal int[] HoopVertices;
        internal TopsailGaffMeshPart BoomJaws;
        internal TopsailGaffMeshPart GaffJaws;

        // Authored mast section in the boom assembly frame.
        internal float ReferenceMastRadius;
        internal float GaffJawReach;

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

    internal struct TopsailGaffWindCenter
    {
        internal Vector3 Position;
        internal Quaternion Rotation;
    }

    internal struct TopsailGaffReefPose
    {
        internal Vector3[] Vertices;
        internal Matrix4x4 GaffSparTransform;

        // Present through the last visible ringtail sample, absent during the hold.
        internal TopsailGaffRingtailPose? Ringtail;
    }

    internal struct TopsailGaffRingtailPose
    {
        internal Matrix4x4 ClubTransform;
        internal Matrix4x4 BoomTransform;
        internal bool ClubTiesVisible;
        internal Vector3 HalyardStart;
        internal Vector3 HalyardEnd;
        internal Vector3 ClewTieStart;
        internal Vector3 ClewTieEnd;
    }

    internal sealed class TopsailGaffMeshPart : SailMeshPart<TopsailGaffMaterial>
    {
        // Converts part-local positions into the authored assembly frame, in metres.
        internal Matrix4x4 RestTransform;
        internal Vector3 BoundsMin;
        internal Vector3 BoundsMax;
    }

    internal struct TopsailGaffFinish
    {
        internal TopsailGaffMaterial Material;
        internal Vector3 Color;
        internal float Metallic;
        internal float Smoothness;
    }

    internal struct TopsailGaffRoute
    {
        internal string Name;
        internal string Anchors;
        internal int Corner;
        internal float Width;
        internal Vector3[] Points;
    }

    internal enum TopsailGaffMaterial
    {
        Cloth,
        Metal,
        DarkWood,
        Black,
        Ash,
    }
}
