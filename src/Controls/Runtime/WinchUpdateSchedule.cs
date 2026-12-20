// Bounds post-change work for every boat.
namespace MoreSailwindSails.Controls.Runtime
{
    internal sealed class WinchUpdateSchedule
    {
        private int frames;
        private int retries;
        private float retryAfter;

        internal bool Rediscover { get; private set; }
        internal bool Pending => frames > 0 || retries > 0;

        internal void Request()
        {
            // Allow one more frame for deferred destruction and fitted sail geometry.
            frames = 2;
            retries = 2;
        }

        internal bool Begin(float now)
        {
            Rediscover = frames == 0;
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
