// Shares fitted area and struck cloth material handling across configured sail families.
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

        // Save loading can recolor inactive clones before Awake.
        [SerializeField]
        private Texture2D struckTexture;
        private Material struckInstance;

        internal Material CreateStruckTemplate(PrefabsDirectory directory, Material cloth)
        {
            struckTexture = StruckTextures.Get(
                directory: directory,
                resource: Family.StruckTexture
            );
            return new Material(cloth) { mainTexture = struckTexture };
        }

        protected Material RecolorStruck(Material cloth)
        {
            if (!struckInstance)
                struckInstance = new Material(cloth);
            else
                struckInstance.CopyPropertiesFromMaterial(mat: cloth);
            struckInstance.mainTexture = struckTexture;
            return struckInstance;
        }

        protected void ReleaseStruck()
        {
            if (struckInstance)
                Destroy(obj: struckInstance);
        }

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
