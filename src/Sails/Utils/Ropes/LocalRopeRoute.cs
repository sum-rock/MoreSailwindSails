// Tracks a fixed-length route in its parent's frame, independent of rigid boat motion.
using UnityEngine;

namespace MoreSailwindSails.Sails.Utils.Ropes
{
    internal sealed class LocalRopeRoute
    {
        internal readonly Vector3[] Points;
        internal readonly bool Closed;
        internal bool Visible;
        internal bool TubeCurrent;
        private bool dirty = true;
        private bool shown;
        private bool tubes;
        private float diameter;

        internal LocalRopeRoute(int count, bool closed)
        {
            Points = new Vector3[count];
            Closed = closed;
        }

        internal void SetPosition(int index, Vector3 position)
        {
            if (Points[index].Equals(position))
                return;
            Points[index] = position;
            dirty = true;
        }

        // Changing renderer or hiding the route does not invalidate a posed tube.
        internal bool Refresh(bool useTubes, float width)
        {
            if (!Visible && !shown)
                return false;
            if (diameter != width || dirty)
                TubeCurrent = false;
            else if (shown == Visible && tubes == useTubes)
                return false;
            diameter = width;
            tubes = useTubes;
            shown = Visible;
            dirty = false;
            return true;
        }

        internal void Hide() => shown = false;
    }
}
