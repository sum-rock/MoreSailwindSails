// Groups per-cut construction inputs that have no runtime consumers.
namespace MoreSailwindSails.Sails.Utils.Resources
{
    internal interface ISailBake
    {
        void Finish();
    }

    internal abstract class SailBake<T> : ISailBake
    {
        internal T Build;

        void ISailBake.Finish() => Build = default;
    }
}
