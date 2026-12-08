using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class NFMSRecord
    {
        // =============================================
        // GeneralAttributes
        // =============================================

        public string? RequestType { get; set; }
        public string? TransactionId { get; set; }
        public DateTime? EffDate { get; set; }

        // =============================================
        // LocationAttributes
        // =============================================

        public string? State { get; set; }
        public string? DiscomCode { get; set; }
        public string? Zone { get; set; }
        public string? ZoneId { get; set; }
        public string? DistrictName { get; set; }
        public string? CircleName { get; set; }
        public string? BlockName { get; set; }
        public string? DivName { get; set; }
        public string? DivId { get; set; }
        public string? SubDivName { get; set; }
        public string? SubDivId { get; set; }

        //public string? CityName { get; set; }

        public decimal? Lat { get; set; }
        public decimal? Long { get; set; }

        // =============================================
        // SubstationAttributes
        // =============================================

        public string? SubstationName { get; set; }
        public string? SubstationId { get; set; }
        public string? VoltageRatio { get; set; }
        public string? Capacity { get; set; }
        public string? Config { get; set; }

        // =============================================
        // OutgoingFeederAttributes
        // =============================================

        public string? FdrCode { get; set; }
        public string? FdrName { get; set; }
        public string? FdrCat { get; set; }
        public string? FdrLength { get; set; }
        public string? FdrVolt { get; set; }
        public string? FdrType { get; set; }

        public DateTime? OriginalCommDate { get; set; }
        public DateTime? RmWorkDate { get; set; }

        public string? IncomingFeederName { get; set; }
        public string? MonitoredByAmr { get; set; }
        public string? NameofAmr { get; set; }
        public string? MonitoredByRtdas { get; set; }
        public string? NameofRtdas { get; set; }

        // =============================================
        // ConsumersCount
        // =============================================

        public int? ConnectedDT { get; set; }
        public int? TransCapacity { get; set; }
        public int? ConnectedConsumer { get; set; }
        public int? IndConsumer { get; set; }
        public int? AgriConsumer { get; set; }
        public int? UrbanConsumer { get; set; }
        public int? RuralConsumer { get; set; }
        public int? PriorityConsumer { get; set; }

        // =============================================
        // FeederIncharge
        // =============================================

        public long? ContactJE { get; set; }
        public long? ContactEE { get; set; }

        // =============================================
        // OutgoingFeederMeterAttributes
        // =============================================

        public string? SystemType { get; set; }
        public string? FmsName { get; set; }

        public DateTime? InstallationDateTime { get; set; }

        public string? NewSerialNmbr { get; set; }

        public int? IntervalLP { get; set; }

        public string? EnergyCat { get; set; }

        public int? NewInitialRead { get; set; }

        public int? NewCT { get; set; }

        public int? NewPT { get; set; }

        public int? MeterMF { get; set; }

        public string? CbStatusCapture { get; set; }

        public string? LinePT { get; set; }

        public string? MeterProtocol { get; set; }

        public string? LeftRightDigit { get; set; }

        public DateTime? InitialReadDT { get; set; }

        public DateTime? RemoveDT { get; set; }

        public string? OldSerialNmbr { get; set; }

        public int? OldFinalRead { get; set; }

        public DateTime? FinalReadDT { get; set; }

        // =============================================
        // AreaFeedingdetails
        // =============================================

        public string? SuppliedBlockList { get; set; }

        // =============================================
        // Status
        // =============================================

        public string? Status { get; set; }

        public int? SyncAttempts { get; set; }

        public DateTime? CreatedOn { get; set; }

        public DateTime? UpdatedOn { get; set; }

        // =============================================
        // AppId
        // =============================================

        public string? AppId => TransactionId;

      
    
    }

    // DTOs
    public class InstallDto
    {
        [JsonProperty("GeneralAttributes")]
        public GeneralAttributes GeneralAttributes { get; set; }

        [JsonProperty("LocationAttributes")]
        public LocationAttributes LocationAttributes { get; set; }

        [JsonProperty("SubstationAttributes")]
        public SubstationAttributes SubstationAttributes { get; set; }

        [JsonProperty("OutgoingFeederAttributes")]
        public OutgoingFeederAttributes OutgoingFeederAttributes { get; set; }

        [JsonProperty("ConsumersCount")]
        public ConsumersCount ConsumersCount { get; set; }

        [JsonProperty("FeederIncharge")]
        public FeederIncharge FeederIncharge { get; set; }

        [JsonProperty("OutgoingFeederMeterAttributes")]
        public OutgoingFeederMeterAttributes OutgoingFeederMeterAttributes { get; set; }

        [JsonProperty("AreaFeedingdetails")]
        public AreaFeedingDetails AreaFeedingDetails { get; set; }

        public InstallDto(NFMSRecord record)
        {
            GeneralAttributes = new GeneralAttributes
            {
                transactionId = record.TransactionId,
                effDate = record.EffDate?.ToString("yyyy-MM-dd") ?? DateTime.MinValue.ToString("yyyy-MM-dd"),
                requestType = record.RequestType
            };

            LocationAttributes = new LocationAttributes
            {
                state = record.State,
                DiscomCode = record.DiscomCode,
                zone = record.Zone,
                zoneId = record.ZoneId,
                districtName = record.DistrictName,
                circleName = record.CircleName,
                blockName = record.BlockName,
                divName = record.DivName,
                divId = record.DivId,
                subDivName = record.SubDivName,
                subDivId = record.SubDivId,
                lat = record.Lat ?? 0,
                @long = record.Long ?? 0
            };

            SubstationAttributes = new SubstationAttributes
            {
                substationName = record.SubstationName,
                substationId = record.SubstationId,
                voltageRatio = record.VoltageRatio,   // Optional
                capacity = record.Capacity,           // Optional
                config = record.Config                // Optional
            };

            OutgoingFeederAttributes = new OutgoingFeederAttributes
            {
                fdrCode = record.FdrCode,
                fdrName = record.FdrName,
                fdrCat = record.FdrCat,
                fdrLength = record.FdrLength,
                fdrVolt = record.FdrVolt,
                fdrType = record.FdrType,
                originalCommDate = record.OriginalCommDate?.ToString("yyyy-MM-dd") ?? DateTime.MinValue.ToString("yyyy-MM-dd"),
                rmWorkDate = record.OriginalCommDate?.ToString("yyyy-MM-dd") ?? DateTime.MinValue.ToString("yyyy-MM-dd"),
                incomingFeederName = record.IncomingFeederName,
                monitoredByAmr = record.MonitoredByAmr,
                NameofAmr = record.NameofAmr,
                monitoredByRtdas = record.MonitoredByRtdas,
                NameofRtdas = record.NameofRtdas
            };

            ConsumersCount = new ConsumersCount
            {
                connectedDT = record.ConnectedDT,
                transCapacity=record.TransCapacity?? 0,
                connectedConsumer = record.ConnectedConsumer ?? 0,
                indConsumer = record.IndConsumer ?? 0,
                agriConsumer = record.AgriConsumer ?? 0,
                urbanConsumer = record.UrbanConsumer ?? 0,
                ruralConsumer = record.RuralConsumer ?? 0,
                priorityConsumer = record.PriorityConsumer ?? 0
            };

            FeederIncharge = new FeederIncharge
            {
                contactJE = record.ContactJE ?? 0,
                contactEE = record.ContactEE ?? 0
            };

            OutgoingFeederMeterAttributes = new OutgoingFeederMeterAttributes
            {
                systemType = record.SystemType,
                fmsName = record.FmsName,
                installationDateTime = record.InstallationDateTime ?? DateTime.MinValue,
                newSerialNmbr = record.NewSerialNmbr,
                intervalLP = record.IntervalLP ?? 0,
                energyCat = record.EnergyCat ?? "Consumptive",
                newInitialRead = record.NewInitialRead ?? 0,
                newCT = record.NewCT ?? 1,
                newPT = record.NewPT ?? 1,
                meterMF = record.MeterMF ?? 1,
                cbStatusCapture = record.CbStatusCapture ?? "No",
                linePT = record.LinePT ?? "No",
                meterProtocol = record.MeterProtocol ?? "DLMS",
                leftRightDigit = record.LeftRightDigit,
                initialReadDT = record.InitialReadDT ?? DateTime.MinValue
            };

            AreaFeedingDetails = new AreaFeedingDetails
            {
                suppliedBlockList = record.SuppliedBlockList
            };
        }
    }

    public class ChangeDto
    {
        public ChangeDto(NFMSRecord record)
        {
            GeneralAttributes = new GeneralAttributes
            {
                transactionId = record.TransactionId,
                effDate = record.EffDate?.ToString("yyyy-MM-dd"),
                requestType = "change"
            };

            LocationAttributes = new ChangeLocationAttributes
            {
                state = record.State,
                DiscomCode = record.DiscomCode,
                zone = record.Zone,
                zoneId = record.ZoneId,
                districtName = record.DistrictName,
                circleName = record.CircleName,
                blockName = record.BlockName,
                divName = record.DivName,
                divId = record.DivId,
                subDivName = record.SubDivName,
                subDivId = record.SubDivId,
                lat = record.Lat,
                @long = record.Long
            };

            SubstationAttributes = new ChangeSubstationAttributes
            {
                substationName = record.SubstationName,
                substationId = record.SubstationId
            };

            OutgoingFeederAttributes = new ChangeOutgoingFeederAttributes
            {
                fdrCode = record.FdrCode,
                fdrName = record.FdrName,
                fdrCat = record.FdrCat,
                fdrVolt = record.FdrVolt,
                originalCommDate = record.OriginalCommDate?.ToString("yyyy-MM-dd"),
                monitoredByAmr = record.MonitoredByAmr,
                NameofAmr = record.NameofAmr
            };

            ConsumersCount = new ConsumersCount
            {
                connectedDT = record.ConnectedDT ?? 0,
                connectedConsumer = record.ConnectedConsumer ?? 0,
                indConsumer = record.IndConsumer ?? 0,
                agriConsumer = record.AgriConsumer ?? 0,
                urbanConsumer = record.UrbanConsumer ?? 0,
                ruralConsumer = record.RuralConsumer ?? 0,
                priorityConsumer = record.PriorityConsumer ?? 0
            };

            FeederIncharge = new FeederIncharge
            {
                contactJE = record.ContactJE ?? 0,
                contactEE = record.ContactEE ?? 0
            };

            OutgoingFeederMeterAttributes = new ChangeOutgoingFeederMeterAttributes
            {
                fmsName = record.FmsName,
                installationDateTime = record.InstallationDateTime?.ToString("yyyy-MM-ddTHH:mm:ss"),
                newSerialNmbr = record.NewSerialNmbr,
                intervalLP = record.IntervalLP ?? 0,
                newInitialRead = record.NewInitialRead ?? 0,
                meterMF = record.MeterMF ?? 0,
                leftRightDigit = record.LeftRightDigit,
                initialReadDT = record.InitialReadDT?.ToString("yyyy-MM-ddTHH:mm:ss")
            };

            AreaFeedingdetails = new ChangeAreaFeedingdetails
            {
                suppliedBlockList = record.SuppliedBlockList
            };
        }

        public GeneralAttributes GeneralAttributes { get; set; }

        public ChangeLocationAttributes LocationAttributes { get; set; }

        public ChangeSubstationAttributes SubstationAttributes { get; set; }

        public ChangeOutgoingFeederAttributes OutgoingFeederAttributes { get; set; }

        public ConsumersCount ConsumersCount { get; set; }

        public FeederIncharge FeederIncharge { get; set; }

        public ChangeOutgoingFeederMeterAttributes OutgoingFeederMeterAttributes { get; set; }

        public ChangeAreaFeedingdetails AreaFeedingdetails { get; set; }
    }

    
    public class ReplaceDto
    {
        public ReplaceDto(NFMSRecord record)
        {
            GeneralAttributes = new GeneralAttributes
            {
                transactionId = record.TransactionId,
                effDate = record.EffDate?.ToString("yyyy-MM-dd"),
                requestType = "replace"
            };

            LocationAttributes = new ReplaceLocationAttributes
            {
                state = record.State,
                discomCode = record.DiscomCode
            };

            OutgoingFeederAttributes = new ReplaceOutgoingFeederAttributes
            {
                fdrCode = record.FdrCode,
                monitoredByAmr = record.MonitoredByAmr,
                NameofAmr = record.NameofAmr
            };

            OutgoingFeederMeterAttributes = new ReplaceOutgoingFeederMeterAttributes
            {
                systemType = record.SystemType,
                fmsName = record.FmsName,
                installationDateTime = record.InstallationDateTime,
                newSerialNmbr = record.NewSerialNmbr,
                intervalLP = record.IntervalLP,
                energyCat = record.EnergyCat,
                newInitialRead = record.NewInitialRead,
                initialReadDT = record.InitialReadDT,
                newCT = record.NewCT,
                newPT = record.NewPT,
                meterMF = record.MeterMF,
                removeDT = record.RemoveDT,
                oldSerialNmbr = record.OldSerialNmbr,
                oldFinalRead = record.OldFinalRead,
                finalReadDT = record.FinalReadDT,
                linePT = record.LinePT,
                leftRightDigit = record.LeftRightDigit
            };
        }

        [JsonProperty("GeneralAttributes")]
        public GeneralAttributes GeneralAttributes { get; set; }

        [JsonProperty("LocationAttributes")]
        public ReplaceLocationAttributes LocationAttributes { get; set; }

        [JsonProperty("OutgoingFeederAttributes")]
        public ReplaceOutgoingFeederAttributes OutgoingFeederAttributes { get; set; }

        [JsonProperty("OutgoingFeederMeterAttributes")]
        public ReplaceOutgoingFeederMeterAttributes OutgoingFeederMeterAttributes { get; set; }
    }
    public class RemoveDto
    {
        public RemoveDto(NFMSRecord record)
        {
            GeneralAttributes = new GeneralAttributes
            {
                transactionId = record.TransactionId,
                effDate = record.EffDate?.ToString("yyyy-MM-dd"),
                requestType = "remove"
            };

            LocationAttributes = new RemoveLocationAttributes
            {
                state = record.State,
                discomCode = record.DiscomCode
            };

            OutgoingFeederAttributes = new RemoveOutgoingFeederAttributes
            {
                fdrCode = record.FdrCode,
                rmWorkDate = record.RmWorkDate?.ToString("yyyy-MM-dd")
            };

            OutgoingFeederMeterAttributes = new RemoveOutgoingFeederMeterAttributes
            {
                removeDT = record.RemoveDT ?? DateTime.MinValue
            };
        }

        [JsonProperty("GeneralAttributes")]
        public GeneralAttributes GeneralAttributes { get; set; }

        [JsonProperty("LocationAttributes")]
        public RemoveLocationAttributes LocationAttributes { get; set; }

        [JsonProperty("OutgoingFeederAttributes")]
        public RemoveOutgoingFeederAttributes OutgoingFeederAttributes { get; set; }

        [JsonProperty("OutgoingFeederMeterAttributes")]
        public RemoveOutgoingFeederMeterAttributes OutgoingFeederMeterAttributes { get; set; }
    }

    // Supporting DTOs

    public class GeneralAttributes
    {
        [JsonProperty("transactionId")]
        public string transactionId { get; set; }

        [JsonProperty("effDate")]
        public string effDate { get; set; }

        [JsonProperty("requestType")]
        public string requestType { get; set; }
    }

    public class LocationAttributes
    {
        [JsonProperty("state")]
        public string state { get; set; }

        [JsonProperty("DiscomCode")]
        public string DiscomCode { get; set; }

        [JsonProperty("discomCode")]
        public string discomCode { get; set; }

        [JsonProperty("zone")]
        public string zone { get; set; }

        [JsonProperty("zoneId")]
        public string zoneId { get; set; }

        [JsonProperty("districtName")]
        public string districtName { get; set; }

        [JsonProperty("circleName")]
        public string circleName { get; set; }

        [JsonProperty("blockName")]
        public string blockName { get; set; }

        [JsonProperty("divName")]
        public string divName { get; set; }

        [JsonProperty("divId")]
        public string divId { get; set; }

        [JsonProperty("subDivName")]
        public string subDivName { get; set; }

        [JsonProperty("subDivId")]
        public string subDivId { get; set; }

        [JsonProperty("lat")]
        public decimal lat { get; set; }

        [JsonProperty("long")]
        public decimal @long { get; set; }
    }

    public class SubstationAttributes
    {
        [JsonProperty("substationName")]
        public string substationName { get; set; }

        [JsonProperty("substationId")]
        public string substationId { get; set; }

        [JsonProperty("voltageRatio")]
        public string? voltageRatio { get; set; }

        [JsonProperty("capacity")]
        public string? capacity { get; set; }

        [JsonProperty("config")]
        public string? config { get; set; }
    }

    public class OutgoingFeederAttributes
    {
        [JsonProperty("fdrCode")]
        public string fdrCode { get; set; }     // Required

        [JsonProperty("fdrName")]
        public string fdrName { get; set; }     // Required

        [JsonProperty("fdrCat")]
        public string fdrCat { get; set; }      // Required

        [JsonProperty("fdrLength")]
        public string? fdrLength { get; set; }  // Optional

        [JsonProperty("fdrVolt")]
        public string fdrVolt { get; set; }     // Required

        [JsonProperty("fdrType")]
        public string? fdrType { get; set; }    // Optional

        [JsonProperty("originalCommDate")]
        public string originalCommDate { get; set; } // Required

        [JsonProperty("rmWorkDate")]
        public string? rmWorkDate { get; set; } // Optional

        [JsonProperty("incomingFeederName")]
        public string? incomingFeederName { get; set; } // Optional

        [JsonProperty("monitoredByAmr")]
        public string monitoredByAmr { get; set; }  // Required (AMR/AMI/No)

        [JsonProperty("NameofAmr")]
        public string NameofAmr { get; set; }       // Required

        [JsonProperty("monitoredByRtdas")]
        public string? monitoredByRtdas { get; set; }  // Optional (Yes/No)

        [JsonProperty("NameofRtdas")]
        public string? NameofRtdas { get; set; }      // Optional

        //[JsonProperty("schemeName")]
        //public string? schemeName { get; set; }       // Optional
    }


    public class ConsumersCount
    {
        [JsonProperty("connectedDT")]
        public int? connectedDT { get; set; }

        [JsonProperty("transCapacity")]
        public int transCapacity { get; set; } //added

        [JsonProperty("connectedConsumer")]
        public int connectedConsumer { get; set; }

        [JsonProperty("indConsumer")]
        public int indConsumer { get; set; }

        [JsonProperty("agriConsumer")]
        public int agriConsumer { get; set; }

        [JsonProperty("urbanConsumer")]
        public int urbanConsumer { get; set; }

        [JsonProperty("ruralConsumer")]
        public int ruralConsumer { get; set; }

        [JsonProperty("priorityConsumer")]
        public int priorityConsumer { get; set; }
    }

    public class FeederIncharge
    {
        [JsonProperty("contactJE")]
        public long contactJE { get; set; }

        [JsonProperty("contactEE")]
        public long contactEE { get; set; }
    }

    public class OutgoingFeederMeterAttributes
    {
        [JsonProperty("systemType")]
        public string systemType { get; set; }

        [JsonProperty("fmsName")]
        public string fmsName { get; set; }

        [JsonProperty("installationDateTime")]
        public DateTime installationDateTime { get; set; }

        [JsonProperty("newSerialNmbr")]
        public string newSerialNmbr { get; set; }

        [JsonProperty("intervalLP")]
        public int intervalLP { get; set; }

        [JsonProperty("energyCat")]
        public string energyCat { get; set; }

        [JsonProperty("newInitialRead")]
        public int newInitialRead { get; set; }

        [JsonProperty("newCT")]
        public int newCT { get; set; }

        [JsonProperty("newPT")]
        public int newPT { get; set; }

        [JsonProperty("meterMF")]
        public int meterMF { get; set; }

        [JsonProperty("cbStatusCapture")]
        public string cbStatusCapture { get; set; }

        [JsonProperty("linePT")]
        public string linePT { get; set; }

        [JsonProperty("meterProtocol")]
        public string meterProtocol { get; set; }

        [JsonProperty("leftRightDigit")]
        public string leftRightDigit { get; set; }

        [JsonProperty("initialReadDT")]
        public DateTime initialReadDT { get; set; }

        [JsonProperty("removeDT")]
        public DateTime? removeDT { get; set; }

        [JsonProperty("oldSerialNmbr")]
        public string oldSerialNmbr { get; set; }

        [JsonProperty("oldFinalRead")]
        public int? oldFinalRead { get; set; }

        [JsonProperty("finalReadDT")]
        public DateTime? finalReadDT { get; set; }

        //[JsonProperty("NameofAmr")]
        //public string NameofAmr { get; set; }
    }


    public class AreaFeedingDetails
    {
        [JsonProperty("suppliedBlockList")]
        public string suppliedBlockList { get; set; }
    }

    public class ChangeLocationAttributes
    {
        public string? state { get; set; }
        public string? DiscomCode { get; set; }
        public string? zone { get; set; }
        public string? zoneId { get; set; }
        public string? districtName { get; set; }
        public string? circleName { get; set; }
        public string? blockName { get; set; }
        public string? divName { get; set; }
        public string? divId { get; set; }
        public string? subDivName { get; set; }
        public string? subDivId { get; set; }
        public decimal? lat { get; set; }
        public decimal? @long { get; set; }
    }

    public class ChangeSubstationAttributes
    {
        public string substationName { get; set; }
        public string substationId { get; set; }
    }

    public class ChangeOutgoingFeederAttributes
    {
        public string fdrCode { get; set; }
        public string fdrName { get; set; }
        public string fdrCat { get; set; }
        public string fdrVolt { get; set; }
        public string originalCommDate { get; set; }
        public string monitoredByAmr { get; set; }
        public string NameofAmr { get; set; }
    }
    public class ChangeOutgoingFeederMeterAttributes
    {
        public string fmsName { get; set; }
        public string installationDateTime { get; set; }
        public string newSerialNmbr { get; set; }
        public int intervalLP { get; set; }
        public decimal newInitialRead { get; set; }
        public decimal meterMF { get; set; }
        public string leftRightDigit { get; set; }
        public string initialReadDT { get; set; }
    }

    public class ChangeAreaFeedingdetails
    {
        public string suppliedBlockList { get; set; }
    }

    //Remove Attributes
    public class RemoveLocationAttributes
    {
        [JsonProperty("state")]
        public string state { get; set; }

        [JsonProperty("discomCode")]
        public string discomCode { get; set; }
    }

    public class RemoveOutgoingFeederAttributes
    {
        [JsonProperty("fdrCode")]
        public string fdrCode { get; set; }

        [JsonProperty("rmWorkDate")]
        public string rmWorkDate { get; set; }
    }

    public class RemoveOutgoingFeederMeterAttributes
    {
        [JsonProperty("removeDT")]
        public DateTime? removeDT { get; set; }
    }
    //Replace Attributes API
    public class ReplaceLocationAttributes
    {
        [JsonProperty("state")]
        public string state { get; set; }

        [JsonProperty("discomCode")]
        public string discomCode { get; set; }
    }
    public class ReplaceOutgoingFeederAttributes
    {
        [JsonProperty("fdrCode")]
        public string fdrCode { get; set; }

        [JsonProperty("monitoredByAmr")]
        public string monitoredByAmr { get; set; }

        [JsonProperty("NameofAmr")]
        public string NameofAmr { get; set; }
    }
    public class ReplaceOutgoingFeederMeterAttributes
    {
        [JsonProperty("systemType")]
        public string systemType { get; set; }

        [JsonProperty("fmsName")]
        public string fmsName { get; set; }

        [JsonProperty("installationDateTime")]
        public DateTime? installationDateTime { get; set; }

        [JsonProperty("newSerialNmbr")]
        public string newSerialNmbr { get; set; }

        [JsonProperty("intervalLP")]
        public int? intervalLP { get; set; }

        [JsonProperty("energyCat")]
        public string energyCat { get; set; }

        [JsonProperty("newInitialRead")]
        public int? newInitialRead { get; set; }

        [JsonProperty("initialReadDT")]
        public DateTime? initialReadDT { get; set; }

        [JsonProperty("newCT")]
        public int? newCT { get; set; }

        [JsonProperty("newPT")]
        public int? newPT { get; set; }

        [JsonProperty("meterMF")]
        public int? meterMF { get; set; }

        [JsonProperty("removeDT")]
        public DateTime? removeDT { get; set; }

        [JsonProperty("oldSerialNmbr")]
        public string oldSerialNmbr { get; set; }

        [JsonProperty("oldFinalRead")]
        public int? oldFinalRead { get; set; }

        [JsonProperty("finalReadDT")]
        public DateTime? finalReadDT { get; set; }

        [JsonProperty("linePT")]
        public string linePT { get; set; }

        [JsonProperty("leftRightDigit")]
        public string leftRightDigit { get; set; }
    }


    //Create a common base class
    public abstract class ChangeDtoV16Base
    {
        protected ChangeDtoV16Base(NFMSRecord record)
        {
            GeneralAttributes = new GeneralAttributes
            {
                transactionId = record.TransactionId,
                effDate = record.EffDate?.ToString("yyyy-MM-dd"),
                requestType = "change"
            };

            LocationAttributes = new ChangeLocationAttributesV16
            {
                DiscomCode = record.DiscomCode
            };

            OutgoingFeederAttributes = new ChangeOutgoingFeederAttributesV16
            {
                fdrCode = record.FdrCode,
                monitoredByAmr = record.MonitoredByAmr
            };

            OutgoingFeederMeterAttributes = new ChangeOutgoingFeederMeterAttributesV16
            {
                newSerialNmbr = record.NewSerialNmbr,
                intervalLP = record.IntervalLP ?? 0
            };
        }

        [JsonProperty(Order = 1)]
        public GeneralAttributes GeneralAttributes { get; set; }

        [JsonProperty(Order = 2)]
        public ChangeLocationAttributesV16 LocationAttributes { get; set; }

        [JsonProperty(Order = 3)]
        public ChangeOutgoingFeederAttributesV16 OutgoingFeederAttributes { get; set; }

        [JsonProperty(Order = 5)]
        public ChangeOutgoingFeederMeterAttributesV16 OutgoingFeederMeterAttributes { get; set; }
    }

    public class ChangeLocationAttributesV16
    {
        public string DiscomCode { get; set; }

        public string cityName { get; set; }

        public string lat { get; set; }

        [JsonProperty("long")]
        public string @long { get; set; }
    }
    public class ChangeOutgoingFeederAttributesV16
    {
        public string fdrCode { get; set; }

        public string monitoredByAmr { get; set; }
    }



    public class ChangeOutgoingFeederMeterAttributesV16
    {
        [JsonProperty(Order = 1)]
        public string fmsName { get; set; }
        [JsonProperty(Order = 2)]
        public string newSerialNmbr { get; set; }
        [JsonProperty(Order = 3)]
        public int intervalLP { get; set; }
        [JsonProperty(Order = 4)]
        public string NameofAmr { get; set; }
    }

    //Change 1 – City Update
    public class ChangeCityDto : ChangeDtoV16Base
    {
        public ChangeCityDto(NFMSRecord record)
            : base(record)
        {
            LocationAttributes.cityName = record.DistrictName;
        }
    }
    //Change 2 – Consumer Update
    public class ChangeConsumerDto : ChangeDtoV16Base
    {
        public ChangeConsumerDto(NFMSRecord record)
            : base(record)
        {
            ConsumersCount = new ConsumersCount
            {
                connectedConsumer = record.ConnectedConsumer ?? 0,
                indConsumer = record.IndConsumer ?? 0,
                agriConsumer = record.AgriConsumer ?? 0,
                urbanConsumer = record.UrbanConsumer ?? 0,
                ruralConsumer = record.RuralConsumer ?? 0,
                priorityConsumer = record.PriorityConsumer ?? 0
            };
        }

        [JsonProperty(Order = 4)]
        public ConsumersCount ConsumersCount { get; set; }
    }

    //Change 3 – FMS Update
    public class ChangeFmsDto : ChangeDtoV16Base
    {
        public ChangeFmsDto(NFMSRecord record)
            : base(record)
        {
            OutgoingFeederMeterAttributes.fmsName = record.FmsName;
        }
    }
    //Change 4 – Lat/Long Update
    public class ChangeLatLongDto : ChangeDtoV16Base
    {
        public ChangeLatLongDto(NFMSRecord record)
            : base(record)
        {
            LocationAttributes.lat = record.Lat?.ToString();
            LocationAttributes.@long = record.Long?.ToString();
        }
    }
}
