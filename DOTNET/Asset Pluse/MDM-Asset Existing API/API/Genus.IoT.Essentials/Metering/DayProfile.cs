using System;
using System.Collections.Generic;

namespace Genus.IoT.Essentials.Metering
{
    public class DayProfile
    {
        public string Identifier { get; set; }
        public SortedList<string, TimeSlot> TimeSlots { get; }

        public DayProfile()
        {
            TimeSlots = new SortedList<string, TimeSlot>();
        }
    }
}
