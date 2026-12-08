using Newtonsoft.Json;
using System;
using System.Collections.Generic;

public class ExternalApiResponse
{
    [JsonProperty("success")]
    public bool Success { get; set; }

    [JsonProperty("data")]
    public ExternalApiData Data { get; set; }
}

public class ExternalApiData
{
    [JsonProperty("count")]
    public int Count { get; set; }

    [JsonProperty("data")]
    public List<ExternalApiDetails> Data { get; set; }
}

public class ExternalApiDetails
{
    [JsonProperty("id")]
    public string Id { get; set; }

    [JsonProperty("payload")]
    public PayloadData Payload { get; set; }

    [JsonProperty("kno")]
    public string Kno { get; set; }

    [JsonProperty("meterno")]
    public string MeterNo { get; set; }

    [JsonProperty("application_id")]
    public string ApplicationId { get; set; }

    [JsonProperty("accno")]
    public string AccNo { get; set; }

    [JsonProperty("sdocode")]
    public string SdoCode { get; set; }

    [JsonProperty("tariffcode")]
    public string TariffCode { get; set; }

    [JsonProperty("transactionid")]
    public string TransactionId { get; set; }

    [JsonProperty("status")]
    public string Status { get; set; }

    [JsonProperty("is_process")]
    public string IsProcess { get; set; }

    [JsonProperty("remarks")]
    public string Remarks { get; set; }

    [JsonProperty("zone_name")]
    public string ZoneName { get; set; }

    [JsonProperty("zone_code")]
    public string ZoneCode { get; set; }

    [JsonProperty("circle_name")]
    public string CircleName { get; set; }

    [JsonProperty("circle_code")]
    public string CircleCode { get; set; }

    [JsonProperty("division_name")]
    public string DivisionName { get; set; }

    [JsonProperty("division_code")]
    public string DivisionCode { get; set; }

    [JsonProperty("subdivision_name")]
    public string SubdivisionName { get; set; }

    [JsonProperty("subdivision_code")]
    public string SubdivisionCode { get; set; }

    [JsonProperty("consumer_number")]
    public string ConsumerNumber { get; set; }

    [JsonProperty("deleted_at")]
    public DateTime? DeletedAt { get; set; }

    [JsonProperty("created_at")]
    public DateTime CreatedAt { get; set; }

    [JsonProperty("updated_at")]
    public DateTime UpdatedAt { get; set; }
}

public class PayloadData
{
    [JsonProperty("applicationID")]
    public string ApplicationID { get; set; }

    [JsonProperty("newMeterNumber")]
    public string NewMeterNumber { get; set; }

    [JsonProperty("consumerNo")]
    public string ConsumerNo { get; set; }

    [JsonProperty("accNo")]
    public string AccNo { get; set; }
}