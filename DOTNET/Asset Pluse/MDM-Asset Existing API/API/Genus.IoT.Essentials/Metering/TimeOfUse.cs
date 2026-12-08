using System.Collections.Generic;

namespace Genus.IoT.Essentials.Metering
{
    public class TimeOfUse
    {
        public string CalendarName { get; set; }
        public List<SeasonProfile> Seasons { get; set; }
        public System.DateTime? ActivationDate { get; set; }

        public TimeOfUse()
        {
        }
    }
}
