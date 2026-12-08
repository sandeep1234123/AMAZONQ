using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response;

public class NSCReportResponse
{
    public int TotalRecords { get; set; }
    public int SerialNo { get; set; }
    public string ApplicationId { get; set; }
    public DateTime? ApplicationDate { get; set; }

    public string ZoneCode { get; set; }
    public string ZoneName { get; set; }

    public string CircleCode { get; set; }
    public string CircleName { get; set; }

    public string DivisionCode { get; set; }
    public string DivisionName { get; set; }

    public string SubdivisionCode { get; set; }
    public string SubdivisionName { get; set; }

    public string ConsumerName { get; set; }
    public string InstallationAddress { get; set; }

    public string CategoryCode { get; set; }
    public string MeterCode { get; set; }
    public string MeterPhase { get; set; }

    public DateTime? NscAssetInsertDateTime { get; set; }
    public DateTime? WfmPushDateTime { get; set; }

    public string WfmResponse { get; set; }

    public DateTime? WfmCompletionDateTime { get; set; }
    public DateTime? JhatpatPushDateTime { get; set; }

    public string AccountIdReceivedRms { get; set; }
    public DateTime? AccountIdReceivedDateTime { get; set; }

    public string ApplicationStatus { get; set; }

    public string Remarks { get; set; }
}

