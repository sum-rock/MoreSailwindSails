// Share the struck assembly across all cuts in this family.
using UnityEngine;

namespace MoreSailwindSails.Sails.LooseFootedSpritsail
{
    internal static class LooseFootedSpritsailStruck
    {
        static LooseFootedSpritsailStruck()
        {
            var resource = BakedMeshResource.Load(
                asset: "LooseFootedSpritsailStruckBakedAsset",
                expected: BakeKind.SpritsailStruck
            );
            using (var r = resource.Open())
            {
                SpritLength = r.Float("SpritLength");
                ReefLineAttachment = r.Vector("ReefLineAttachment");
                SheetLineAttachment = r.Vector("SheetLineAttachment");
                Fittings = LooseFootedSpritsailReader.Fittings(r);
                Mesh = LooseFootedSpritsailReader.Part(r: r, name: "Mesh");
            }
        }

        internal static readonly float SpritLength;
        internal static readonly Vector3 ReefLineAttachment;
        internal static readonly Vector3 SheetLineAttachment;
        internal static readonly SpritsailFitting[] Fittings;
        internal static readonly LooseFootedSpritsailMeshPart Mesh;
    }
}
