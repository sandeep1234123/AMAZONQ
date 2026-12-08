using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.Message.Broker.Model
{
    public class MeterJobStatusRequest
    {
        [Required]
        public string jobid { get; set; }
        public string meterid { get; set; }
    }

    public class MeterJobResponse
    {
        public string jobid { get; set; }
        public List<JobStatusModel> jobstatus { get; set; }
    }

    public class JobStatusModel
    {
        public string meterid { get; set; }
        public string status { get; set; }
        public string actiondatetime { get; set; }
        public string refid { get; set; }
    }
}
