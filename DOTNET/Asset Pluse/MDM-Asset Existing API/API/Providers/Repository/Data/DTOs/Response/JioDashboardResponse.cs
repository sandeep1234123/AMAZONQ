using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response;

public class JioDashboardResponse
{
    public int TotalRequestsReceived { get; set; }
    public int SuccessfullySynced { get; set; }
    public int PendingForSync { get; set; }
    public int ValidationFailures { get; set; }
}