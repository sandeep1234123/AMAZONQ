using System;

namespace Genus.IoT.Essentials.DataStructures
{
    public class RequestSchedule
    {
        public DateTime? StartDateTime { get; set; }
        public DateTime? EndDateTime { get; set; }
        public RecurrencePattern RecurrencePattern { get; set; }
        public string ScheduleName { get; set; }
        public RequestSchedule()
        {
            RecurrencePattern = new RecurrencePattern()
            {
                Frequency = Frequency.Immediately
            };
        }
    }
}
