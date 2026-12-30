// Describes the seam and reinforcement pattern on a loose-footed sail.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
    internal struct CanvasPanel
    {
        internal const float Height = 16;
        internal float Seam,
            Doubler,
            Cringle;
        internal Vector3 Darkening;

        internal static CanvasPanel Read(BakeReader r) =>
            new CanvasPanel
            {
                Seam = r.Float("Panel.seam"),
                Doubler = r.Float("Panel.doubler"),
                Cringle = r.Float("Panel.cringle"),
                Darkening = r.Vector("Panel.darkening"),
            };
    }

    internal struct HardwareFinish<T>
        where T : struct
    {
        internal T Material;
        internal Vector3 Color;
        internal float Metallic,
            Smoothness;

        internal static HardwareFinish<T>[] Read(BakeReader r) =>
            r.Records(
                name: "Palette",
                read: p => new HardwareFinish<T>
                {
                    Material = r.Label<T>(p + "name"),
                    Color = r.Vector(p + "color"),
                    Metallic = r.Float(p + "metallic"),
                    Smoothness = r.Float(p + "smoothness"),
                }
            );
    }
}
