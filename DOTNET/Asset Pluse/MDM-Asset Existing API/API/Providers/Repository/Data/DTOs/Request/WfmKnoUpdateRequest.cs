using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request;

public class WfmKnoUpdateRequest
{
    public string consumerNo { get; set; } //acc
    public string newMeterNumber { get; set; }
    public string applicationID { get; set; } // consumernumber
    public string accNo { get; set; } //ACC  CO
}