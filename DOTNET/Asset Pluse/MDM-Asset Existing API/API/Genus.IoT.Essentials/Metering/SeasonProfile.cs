namespace Genus.IoT.Essentials.Metering
{
    public class SeasonProfile
    {
        public string Identifier { get; set; }

        public System.DateTime StartDateTime { get; set; }

        public WeekProfile WeekProfile { get; set; }
    }
}
