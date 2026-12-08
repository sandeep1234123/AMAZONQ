using System.ComponentModel.DataAnnotations;

namespace Genus.Message.Broker.Model
{
    public class TouJobRequest
    {
        [Required]
        public string[] meters { get; set; }

        [Required]
        public string commandcode { get; set; }

        //[Required]
        public TouModel payload { get; set; }

        public string callbackurl { get; set; }
        public string jobid { get; set; }
        public int priority { get; set; } // 1 for user / 0 for system
        public string clientid { get; set; }
    }

    public class TouModel
    {
        public string calendarName { get; set; }
        public string applicableDate { get; set; }
        public int seasonCount { get; set; }
        public SeasonModel season1 { get; set; }
        public SeasonModel season2 { get; set; }
    }

    public class SeasonModel
    {
        public string applicableDate { get; set; }
        public List<Slot> slots { get; set; }
    }

    public class Slot
    {
        public string startTime { get; set; }
        public int register { get; set; }
    }

}
