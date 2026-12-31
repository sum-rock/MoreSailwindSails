// Decode the assembly shared by cuts that select this struck resource.
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal sealed class LooseFootedSpritsailStruck
    {
        internal LooseFootedSpritsailStruck(BakeReader r)
        {
            SpritLength = r.Float("SpritLength");
            ReefLineAttachment = r.Vector("ReefLineAttachment");
            SheetLineAttachment = r.Vector("SheetLineAttachment");
            Fittings = LooseFootedSpritsailReader.Fittings(r);
            Mesh = LooseFootedSpritsailReader.Part(r: r, name: "Mesh");
        }

        internal readonly float SpritLength;
        internal readonly Vector3 ReefLineAttachment;
        internal readonly Vector3 SheetLineAttachment;
        internal readonly SpritsailFitting[] Fittings;
        internal readonly LooseFootedSpritsailMeshPart Mesh;
    }
}
