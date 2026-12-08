using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response;

public class MICommunicationLog
{
   
    public string MtrNo { get; set; }
    public string InstallType { get; set; }
    public string RequestPayload { get; set; }
    public string ResponsePayload { get; set; }
    public int StatusCode { get; set; }
    public string Status { get; set; }
    public string Remarks { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.Now;
}