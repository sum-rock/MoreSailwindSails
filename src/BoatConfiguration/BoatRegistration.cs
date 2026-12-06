// Associates a boat's game object name with its supported features.
using MoreSailwindSails.Controls.Configuration;
using MoreSailwindSails.Stays.FishermansStay.Configuration;

namespace MoreSailwindSails.BoatConfiguration
{
    internal sealed class BoatRegistration
    {
        internal readonly string BoatName;
        internal readonly FishermansStayDefinition StayProfile;
        internal readonly BoatControlDefinition Controls;

        internal BoatRegistration(
            string boatName,
            FishermansStayDefinition stays = null,
            BoatControlDefinition controls = null
        )
        {
            BoatName = boatName;
            StayProfile = stays;
            Controls = controls;
        }
    }
}
