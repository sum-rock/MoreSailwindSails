// Decode the assembly shared by cuts that select this struck resource.
using UnityEngine;

namespace MoreSailwindSails.Sails.TopsailGaff
{
    internal sealed class TopsailGaffStruck
    {
        internal TopsailGaffStruck(BakeReader r)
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
            Blocks = new[] { ThroatBlock, PeakBlock, TopsailBlock };
        }

        // Same order as the three halyards in the bake.
        internal readonly TopsailGaffMeshPart[] Blocks;
        internal readonly string CanvasImage;
        internal readonly float GaffLength;
        internal readonly Vector3 HalyardRoute;
        internal readonly TopsailGaffFinish[] Palette;
        internal readonly TopsailGaffRoute[] Routes;
        internal readonly TopsailGaffMeshPart Roll;
        internal readonly TopsailGaffMeshPart Shaft;
        internal readonly TopsailGaffMeshPart Jaws;
        internal readonly TopsailGaffMeshPart Heel;
        internal readonly TopsailGaffMeshPart Tip;
        internal readonly TopsailGaffMeshPart ThroatBlock;
        internal readonly TopsailGaffMeshPart PeakBlock;
        internal readonly TopsailGaffMeshPart TopsailBlock;
        internal readonly TopsailGaffMeshPart PinRails;
        internal readonly TopsailGaffMeshPart Hoop;
        internal readonly TopsailGaffMeshPart StowedHoops;
        internal readonly TopsailGaffMeshPart Fittings;
    }
}
