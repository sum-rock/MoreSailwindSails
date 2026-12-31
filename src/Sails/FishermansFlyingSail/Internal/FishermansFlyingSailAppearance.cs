// Isolate the donor material before binding the authored dye texture.
using UnityEngine;

namespace MoreSailwindSails.Sails.FishermansFlyingSail
{
    internal static class FishermansFlyingSailAppearance
    {
        internal const int WhiteColorIndex = 11;

        internal static void Configure(Sail sail, Texture2D canvas)
        {
            sail.ChangeSailColor(newColor: WhiteColorIndex);
            var rig = sail.GetComponent<FishermansFlyingSailRig>();
            rig.Canvas = canvas;
            rig.SyncColor();
        }
    }
}
