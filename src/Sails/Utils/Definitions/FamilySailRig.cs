// Keeps the fitted area independent of deployment, wind and trim for all configured families.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Definitions
{
    internal abstract class FamilySailRig : MonoBehaviour
    {
        [SerializeField]
        internal Transform ScaleRoot;

        [SerializeField]
        internal float BaseArea;

        internal abstract FamilyDefinition Family { get; }

        internal float FittedArea
        {
            get
            {
                var scale = ScaleRoot.localScale;
                return BaseArea * scale.y * scale.z;
            }
        }
    }
}
