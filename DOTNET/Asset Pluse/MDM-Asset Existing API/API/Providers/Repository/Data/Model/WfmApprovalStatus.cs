using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model;

public class WfmApprovalItem
{
    public string installation_type { get; set; }
    public string phase_type { get; set; }

    public string meter_installed { get; set; }
    public string l1_approved { get; set; }
    public string l1_pending { get; set; }
    public string l2_approved { get; set; }
    public string l2_pending { get; set; }

    public long? mco_sent { get; set; }
    public long? mco_received { get; set; }

    public int? billing_sent { get; set; }
    public int? billing_received { get; set; }
}
public class L1Data
{
    public int approved { get; set; }
    public int pending { get; set; }
}

public class L2Data
{
    public int approved { get; set; }
    public int pending { get; set; }
}
public class McoTotals
{
    public int sent { get; set; }
    public int received { get; set; }
}
public class McoStatus
{
    public string phase_type { get; set; }
    public string installation_type { get; set; }
    public long? mco_sent { get; set; }
    public long? mco_received { get; set; }
}

public class Totals
{
    public int meterInstalled { get; set; }
    public L1Data l1 { get; set; }
    public L2Data l2 { get; set; }

    public McoTotals mco { get; set; }
}

public class WfmApprovalResponse
{
    public string status { get; set; }
    public int code { get; set; }

    public List<WfmApprovalItem> data { get; set; }

    public Totals totals { get; set; }
}
public class WfmApprovalApiResponse
{
    public string status { get; set; }
    public int code { get; set; }

    public List<System.Text.Json.JsonElement> data { get; set; }
}


