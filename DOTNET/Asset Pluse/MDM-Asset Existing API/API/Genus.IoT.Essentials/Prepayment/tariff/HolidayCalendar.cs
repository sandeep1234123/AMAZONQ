using System.Collections.Generic;

namespace Genus.IoT.Essentials.Prepayment
{
    public class HolidayCalendar
    {
        public int Year { get; set; }
        public String Version { get; set; }
        public SortedList<DateTime, HolidayDetail> Holidays { get; set; }
    }
}
