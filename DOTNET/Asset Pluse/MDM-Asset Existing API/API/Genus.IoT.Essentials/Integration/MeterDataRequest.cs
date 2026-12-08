using System;
using Genus.IoT.Essentials.DataStructures;

namespace Genus.IoT.Essentials.Integration
{
    public class MeterDataRequest
    {
        public Range<DateTime> Period { get; set; }
        public uint LastXEntries { get; set; }
        public string[] Filters { get; set; }


        public MeterDataRequest()
        {
            Period = new Range<DateTime>();
        }
    }
}
