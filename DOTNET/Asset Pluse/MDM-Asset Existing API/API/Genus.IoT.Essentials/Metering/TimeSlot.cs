using System;

namespace Genus.IoT.Essentials.Metering
{
    public class TimeSlot
    {
        public string TimeSpan
        {
            get
            {
                return $"{this.Hours:d2}:{this.Minutes:d2}:{this.Seconds:d2}";
            }
            set
            {
                string[] hhmmss = value?.Split(":");
                if (hhmmss?.Length > 0 )
                {
                    Hours = int.Parse(hhmmss[0]);
                }
                if (hhmmss?.Length > 1)
                {
                    Minutes = int.Parse(hhmmss[1]);
                }
                if (hhmmss?.Length > 2)
                {
                    Seconds = int.Parse(hhmmss[2]);
                }
            }
        }
        public int Hours { get; set; }
        public int Minutes { get; set; }
        public int Seconds { get; set; }

        public UInt16 TimeZone { get; set; }

        public TimeSlot()
        { }
        public TimeSlot(TimeSpan timeSpan, UInt16 timeZone)
        {
            Hours = timeSpan.Hours;
            Minutes = timeSpan.Minutes;
            Seconds = timeSpan.Seconds;
            TimeZone = timeZone;
        }
    }
}
