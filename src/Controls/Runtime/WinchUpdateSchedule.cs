// Bounds post-change work while keeping shipyard previews live.
namespace MoreSailwindSails.Controls.Runtime
{
    internal sealed class WinchUpdateSchedule
    {
        private int frames;
        private int retries;
        private float retryAfter;

        internal bool Pending => frames > 0 || retries > 0;

        internal void Request()
        {
            // Allow one more frame for deferred destruction and fitted sail geometry.
            frames = 2;
            retries = 2;
        }

        internal bool Begin(float now, bool editing)
        {
            if (editing)
            {
                Request();
                return true;
            }
            if (frames > 0)
                frames--;
            else
            {
                if (retries == 0 || now < retryAfter)
                    return false;
                retries--;
            }
            // Give delayed parts two discovery passes, even if no seat is available.
            retryAfter = now + 1f;
            return true;
        }
    }
}
