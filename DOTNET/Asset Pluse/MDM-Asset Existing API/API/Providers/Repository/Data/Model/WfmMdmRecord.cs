using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model;

public class WfmMdmRecord
{
    public string zone_name { get; set; }
    public string zone_code { get; set; }
    public string circle_name { get; set; }
    public string circle_code { get; set; }
    public string division_name { get; set; }
    public string division_code { get; set; }
    public string subdivision_name { get; set; }
    public string subdivision_code { get; set; }

    public string consumer_number { get; set; }
    public string application_id { get; set; }

    public string l1_approval_status { get; set; }
    public string l2_approval_status { get; set; }

    public string data_push_to_mdm { get; set; }
    public DateTime? data_push_to_mdm_date { get; set; }

    public string data_push_to_ubs { get; set; }
    public DateTime? data_push_to_ubs_date { get; set; }

    public string acknowledgement_status { get; set; }
    public DateTime? acknowledgement_timestamp { get; set; }
}

public class WfmApiDataWrapper
{
    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("data")]
    public List<WfmMdmRecord> Data { get; set; }
}

public class WfmApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("data")]
    public WfmApiDataWrapper Data { get; set; }
}


