// Reads the authored hardware palette shared by loose-footed sail families.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.LooseFooted
{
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
