using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json.Serialization;
namespace Providers.Repository.Data.DTOs.Response;

public class WfmRecord
{
    public string applicationid { get; set; }
    public string consumerno { get; set; }
    public string status { get; set; }
    public string error { get; set; }
}

public class WfmResponse
{
    public List<WfmRecord> records { get; set; }
}
public class WFMResponse_initialsync
{
    public bool success { get; set; }
    public string message { get; set; }
    public List<WFMRecord_initialsync> data { get; set; }
}

public class WFMRecord_initialsync
{
    //[JsonProperty("account_id")]
    public string account_id { get; set; }

    // [JsonProperty("status")]
    public string status { get; set; }

    // [JsonProperty("remarks")]
    public string remarks { get; set; }
}
public class CSPDCLResponse
{
    [JsonProperty("accountid")]
    public string AccountId { get; set; }

    [JsonProperty("status")]
    public string Status { get; set; }

    [JsonProperty("error")]
    public string Error { get; set; }
}
public class OnboardingTrendResponse
{
    [JsonProperty("success")]
    public bool Success { get; set; }

    [JsonProperty("data")]
    public List<OnboardingTrendData> Data { get; set; }
}

public class OnboardingTrendData
{
    [JsonProperty("Installation Type")]
    public string InstallationType { get; set; }

    [JsonProperty("Total Installed")]
    public int TotalInstalled { get; set; }

    [JsonProperty("L1 Pending")]
    public int L1Pending { get; set; }

    [JsonProperty("L1 Hold")]
    public int L1Hold { get; set; }

    [JsonProperty("L2 Pending")]
    public int L2Pending { get; set; }

    [JsonProperty("L2 Hold")]
    public int L2Hold { get; set; }

    [JsonProperty("L2 Rejected")]
    public int L2Rejected { get; set; }

    [JsonProperty("L2 Approved")]
    public int L2Approved { get; set; }

    [JsonProperty("Acknowledgement Pending")]
    public int AcknowledgementPending { get; set; }

    [JsonProperty("Acknowledgement Rejected")]
    public int AcknowledgementRejected { get; set; }

    [JsonProperty("Acknowledgement UnderApproval")]
    public int AcknowledgementUnderApproval { get; set; }

    [JsonProperty("MDM Onboarded")]
    public int MdmOnboarded { get; set; }
}

public class AckReasonResponse
{
    public string Status { get; set; }
    public int Code { get; set; }
    public AckReasonData Data { get; set; }
}

public class AckReasonData
{
    public string Installation_Type { get; set; }
    public List<AcknowledgementReason> Acknowledgement_Reasons { get; set; }
}

public class AcknowledgementReason
{
    public string Reason { get; set; }
    public int Count { get; set; }
}

public class OnboardingTrendDetailsL1L2Response
{
    [JsonProperty("status")]
    public string Status { get; set; }

    [JsonProperty("code")]
    public int Code { get; set; }

    [JsonProperty("data")]
    public OnboardingTrendDetailsL1L2Data Data { get; set; }
}

public class OnboardingTrendDetailsL1L2Data
{
    [JsonProperty("installation_type")]
    public string InstallationType { get; set; }

    [JsonProperty("3 Days")]
    public int ThreeDays { get; set; }

    [JsonProperty("7 Days")]
    public int SevenDays { get; set; }

    [JsonProperty("15 Days")]
    public int FifteenDays { get; set; }
}


public class KnoUpdateResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("records")]
    public List<KnoUpdateRecord> Records { get; set; }
}

public class KnoUpdateRecord
{
    [JsonPropertyName("applicationid")]
    public string ApplicationId { get; set; }

    [JsonPropertyName("consumerno")]
    public string ConsumerNo { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; }

    [JsonPropertyName("remarks")]
    public string Remarks { get; set; }
}