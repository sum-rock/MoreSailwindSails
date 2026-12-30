// Share the struck assembly across all cuts in this family.
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal static class TopsailGaffStruck
    {
        static TopsailGaffStruck()
        {
            var resource = BakedMeshResource.Load(
                asset: "TopsailGaffStruckBakedAsset",
                expected: BakeKind.GaffStruck
            );
            using (var r = resource.Open())
            {
                CanvasImage = r.Text("Canvas");
                GaffLength = r.Float("GaffLength");
                HalyardRoute = r.Vector("HalyardRoute");
                Palette = TopsailGaffReader.Palette(r);
                Routes = TopsailGaffReader.Routes(r);
                Roll = TopsailGaffReader.Part(r: r, name: "Roll");
                Shaft = TopsailGaffReader.Part(r: r, name: "Shaft");
                Jaws = TopsailGaffReader.Part(r: r, name: "Jaws");
                Heel = TopsailGaffReader.Part(r: r, name: "Heel");
                Tip = TopsailGaffReader.Part(r: r, name: "Tip");
                ThroatBlock = TopsailGaffReader.Part(r: r, name: "ThroatBlock");
                PeakBlock = TopsailGaffReader.Part(r: r, name: "PeakBlock");
                TopsailBlock = TopsailGaffReader.Part(r: r, name: "TopsailBlock");
                PinRails = TopsailGaffReader.Part(r: r, name: "PinRails");
                Hoop = TopsailGaffReader.Part(r: r, name: "Hoop");
                StowedHoops = TopsailGaffReader.Part(r: r, name: "StowedHoops");
                Fittings = TopsailGaffReader.Part(r: r, name: "Fittings");
            }
        }

        internal static readonly string CanvasImage;
        internal static readonly float GaffLength;
        internal static readonly Vector3 HalyardRoute;
        internal static readonly TopsailGaffFinish[] Palette;
        internal static readonly TopsailGaffRoute[] Routes;
        internal static readonly TopsailGaffMeshPart Roll;
        internal static readonly TopsailGaffMeshPart Shaft;
        internal static readonly TopsailGaffMeshPart Jaws;
        internal static readonly TopsailGaffMeshPart Heel;
        internal static readonly TopsailGaffMeshPart Tip;
        internal static readonly TopsailGaffMeshPart ThroatBlock;
        internal static readonly TopsailGaffMeshPart PeakBlock;
        internal static readonly TopsailGaffMeshPart TopsailBlock;
        internal static readonly TopsailGaffMeshPart PinRails;
        internal static readonly TopsailGaffMeshPart Hoop;
        internal static readonly TopsailGaffMeshPart StowedHoops;
        internal static readonly TopsailGaffMeshPart Fittings;
    }
}
