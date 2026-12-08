namespace Genus.IoT.Essentials.Metering
{
    public class WeekProfile
    {
        public string Identifier { get; set; }
        public DayProfile Monday { get; set; }
        public DayProfile Tuesday { get; set; }
        public DayProfile Wednesday { get; set; }
        public DayProfile Thursday { get; set; }
        public DayProfile Friday { get; set; }
        public DayProfile Saturday { get; set; }
        public DayProfile Sunday { get; set; }
        public DayProfile AllDays { get; set; }
    }
}
