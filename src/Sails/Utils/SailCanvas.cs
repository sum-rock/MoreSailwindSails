// Owns the canvas on the inactive template container.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils
{
    internal sealed class SailCanvas : MonoBehaviour
    {
        internal Texture2D Canvas;

        private void OnDestroy()
        {
            if (Canvas)
                Destroy(obj: Canvas);
        }
    }
}
