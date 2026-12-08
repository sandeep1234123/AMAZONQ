using System;

namespace Genus.MDM.RCDC.Scheduler.Model
{

    //public class PendingRCDCJobModel
    //{
    //    public long id { get; set; } = 0;
    //    public string meterid { get; set; }
    //    public string payload { get; set; }
    //    public string bridgetype { get; set; }
    //    public int jobstatus { get; set; }
    //}

    public class MeterMasterModel
    {
        public string consumer_no { get; set; }
        public string meter_id { get; set; }
        public string relay_status { get; set; }
    }
}
