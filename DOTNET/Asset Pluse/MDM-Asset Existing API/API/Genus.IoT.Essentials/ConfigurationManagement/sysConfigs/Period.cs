using System;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class Period
    {
        public int Days { get; set; } = 0;
        public int Hours { get; set; } = 0;
        public int Minutes { get; set; } = 0;
        public int Seconds { get; set; } = 0;
        public TimeSpan TimeSpan
        {
            get
            {
                return new TimeSpan(Days, Hours, Minutes, Seconds);
            }
        }
        public Period()
        { }

        public Period(int days, int hours, int minutes, int seconds)
        {
            this.Days = days;
            this.Hours = hours;
            this.Minutes = minutes;
            this.Seconds = seconds;
        }
    }
}
