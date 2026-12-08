using System.ComponentModel.DataAnnotations;

namespace Genus.Message.Broker.Model
{
    public class MeterJobRequest
    {
        [Required]
        public string[] meters { get; set; }

        [Required]
        public string commandcode { get; set; }

        //[Required]
        public string payload { get; set; }

        public string callbackurl { get; set; }
        public string jobid { get; set; }
        public int priority { get; set; } // 1 for user / 0 for system
        public string clientid { get; set; }
        public string? timeoutdate { get; set; }
    }

    // for db insertion

    public class MeterJobModel
    {

        public string meterid { get; set; }


        public string commandcode { get; set; }

        //[Required]
        public string payload { get; set; }

        public string callbackurl { get; set; } = "NA";
        public string jobid { get; set; }
        public int priority { get; set; } // 1 for user / 0 for system
        public string clientid { get; set; }
        public string bridgetype { get; set; }
        public string? createdby { get; set; }
        public long? jobscheduleid { get; set; }
        public string inputjson { get; set; }
        public int jobstatus { get; set; } = 0;
        public string? timeoutdate { get; set; }
    }

    public class PendingDisconnectJobModel
    {
        public long id { get; set; }
        public string meterno { get; set; }
        public string? jobno { get; set; }
        public string? client { get; set; }
        public int status { get; set; }
        public DateTime? disconnectdate { get; set; }

        public DateTime? reconnectdate { get; set; }

    }

    public class MeterRCDCJobModel
    {
        public string meterid { get; set; }
        [MaxLength(100)]
        public string commandcode { get; set; }
        [MaxLength(200)]
        public string payload { get; set; }
        [MaxLength(50)]
        public string jobid { get; set; }
        public int priority { get; set; } = 0;
        [MaxLength(50)]
        public string clientid { get; set; }
        [MaxLength(400)]
        public string callbackurl { get; set; }

        public DateTime createddate { get; set; }
        public DateTime? completiondate { get; set; }
        public string timeoutdate { get; set; }
        public int jobstatus { get; set; }
        public long? refid { get; set; }
        [MaxLength(20)]
        public string bridgetype { get; set; }
        [MaxLength(50)]
        public string createdby { get; set; }
        public long? jobscheduleid { get; set; }
        public int? ticketstatus { get; set; }
        [MaxLength(2000)]
        public string? ticketcomment { get; set; }
        public DateTime? ticketupdatedate { get; set; }
        [MaxLength(50)]
        public string ticketid { get; set; }

        public int? sync1status { get; set; }
        public DateTime? sync1date { get; set; }
        public int? sync2status { get; set; }
        public DateTime? sync2date { get; set; }
        public int? sync3status { get; set; }
        public DateTime? sync3date { get; set; }
        public int? sync4status { get; set; }
        public DateTime? sync4date { get; set; }

        [MaxLength(200)]
        public string reason { get; set; }

        public string mdasjson { get; set; }
        public string inputjson { get; set; }
        public string remarks { get; set; }
    }
}
