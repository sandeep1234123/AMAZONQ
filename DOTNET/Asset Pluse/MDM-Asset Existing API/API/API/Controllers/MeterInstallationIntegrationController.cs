using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using WS_NotificationService.Interfaces;
using static Providers.Repository.Data.DTOs.Enum.AssetEnum;

namespace API.Controllers
{
    public partial class MeterInstallationController : BaseAssetMgmtController
    {
        

        [HttpPost]
        [Route("api/AssetMgmt/MeterInstallations/Integration")]
        public IActionResult AddThroughWfm([FromBody] Dictionary<string, object> request)
        {
            IActionResult response;


            InstallationRequest miRequest = new InstallationRequest(request);
            //var rawJson = JsonConvert.SerializeObject(miRequest);  // Convert back to JSON string
            var rawJson = JsonConvert.SerializeObject(
                miRequest,
                new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver(),
                    NullValueHandling = NullValueHandling.Include,
                    DefaultValueHandling = DefaultValueHandling.Ignore,
                    DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                    Formatting = Formatting.Indented
                }
            );

            logger.LogInformation("MI Request Payload: {rawJson}", rawJson);

            MeterInstallation meterInstallation = new MeterInstallation();

            meterInstallation.ConsumerName = miRequest.ConsumerName;
            meterInstallation.ConsumerNumber = miRequest.ConsumerNumber;
            meterInstallation.InstallationAddress = miRequest.InstallationAddress;
            meterInstallation.InstallationDate = miRequest.InstallationDate;
            meterInstallation.InstallationRemark = miRequest.InstallationRemark;
            meterInstallation.InstallationType = miRequest.InstallationType;
            meterInstallation.InstalledBy = miRequest.InstalledBy;
            meterInstallation.IsOldMeterDetails = miRequest.IsOldMeterAvailable;
            //for check meter, PD, UAN, Ok meter 
            meterInstallation.IsInserted = miRequest.IsInserted;
            meterInstallation.ConsumerUAN = miRequest.ConsumerUAN;
            meterInstallation.ServiceConnectionId = miRequest.ServiceConnectionId;
            meterInstallation.MeterRole = GetMeterRole(miRequest.MeterRole);
            meterInstallation.MeterRoleId = (short)meterInstallation.MeterRole;


            if (string.IsNullOrEmpty(miRequest.PaymentMode))
            {
                meterInstallation.IsPrePaid = false;
            }
            else
            {
                meterInstallation.IsPrePaid = miRequest.PaymentMode.ToLower() == "prepaid" ? true : false;
            }

            meterInstallation.LastReadingDate = miRequest.InstallationDate;
            meterInstallation.Latitude = miRequest.Latitude;
            meterInstallation.Longitude = miRequest.longitude;
            //Added Sanctioned load 
            try
            {
                meterInstallation.SanctionedLoad = miRequest.SanctionedLoad;
            }
            catch { }

            meterInstallation.MeterImages = miRequest.NewMeterPhotos;
            meterInstallation.MeterInitialReadings = miRequest.NewMeterReadings;
            meterInstallation.MeterNumber = miRequest.NewMeterSerialNumber;
            meterInstallation.MeterSealNumbers = miRequest.NewMeterSeals;

            meterInstallation.NatureOfPremises = miRequest.NatureOfPremises;
            meterInstallation.NetworkDeviceCode = miRequest.NetworkHierarchy;
            meterInstallation.OfficeHierarchy = miRequest.OfficeHierarchy;

            meterInstallation.OldMeterReadings = miRequest.OldMeterReadings;
            meterInstallation.OldMeterImages = miRequest.OldMeterPhotos;
            meterInstallation.OldMeterSealNumbers = miRequest.OldMeterSeals;

            meterInstallation.OldMeterMake = miRequest.OldMeterMake;
            meterInstallation.OldMeterNumber = miRequest.OldMeterSerialNumber;
            meterInstallation.OldMeterStatus = miRequest.OldMeterStatus;
            meterInstallation.Pole = miRequest.Pole;
            meterInstallation.Readingdate = miRequest.InstallationDate;
            meterInstallation.ReasonForChange = miRequest.ReasonForChange;
            meterInstallation.RechargeAmount = 0;
            meterInstallation.Source = "WFM";
            meterInstallation.TariffCategory = null;
            meterInstallation.MF = miRequest.NewMeterMF; //TODO - should be changed to decimal
            //Adding Metering Mode
            meterInstallation.MeteringMode = miRequest.MeteringMode;
            meterInstallation.CTRatio = miRequest.MeterCTRatio;
            meterInstallation.PTRatio = miRequest.MeterPTRatio;
            meterInstallation.ExternalCTRatio = miRequest.ExternalCTRatio;
            meterInstallation.ExternalPTRatio = miRequest.ExternalPTRatio;
            meterInstallation.Extension = miRequest.Extension;
            string source = JsonExtensions.GetJsonProperty(meterInstallation.Extension, "source");
            try
            {
                //conditional check for meter life cycle part
                if (source == LifecycleSource.PD.ToString())//delete Meter from MI and back to inventary
                {
                    response = base.DeleteResource(meterInstallation, LifecycleSource.PD.ToString());
                }
                else if (meterInstallation.IsInserted == 1)//1 means always insert
                {
                    //response = base.UpdateResourceObject(meterInstallation, "EDIT");
                    if (meterInstallation.MeterRole.HasValue)//check meter, pole meter, sub meter
                    {
                        response = base.AddResource(meterInstallation, meterInstallation.MeterRole.ToString());
                    }
                    else
                    {
                        response = base.AddResource(meterInstallation);
                    }
                }
                else if (meterInstallation.IsInserted == 0)//0 means always update
                {
                    response = base.UpdateResourceObject(meterInstallation, "EDIT");
                }
                else
                {
                    response = base.AddResource(meterInstallation);
                }
                string jsonResponse = JsonConvert.SerializeObject(
                    response,
                    new JsonSerializerSettings
                    {
                        ContractResolver = new CamelCasePropertyNamesContractResolver(),
                        NullValueHandling = NullValueHandling.Include,
                        DefaultValueHandling = DefaultValueHandling.Ignore,
                        DateTimeZoneHandling = DateTimeZoneHandling.Utc,
                        Formatting = Formatting.Indented
                    }
                );
                logger.LogInformation("MI Response Payload: {jsonResponse}", jsonResponse);
                try {

                    SaveCommunicationLog(
                        meterInstallation?.MeterNumber,
                        meterInstallation?.InstallationType,
                        rawJson,
                        response);
                }
                catch { }
                return response;
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error occurred in MeterInstallation Integration");

                response = StatusCode(
                    500,
                    new
                    {
                        status = "FAILED",
                        message = ex.Message
                    });

                SaveCommunicationLog(
                    meterInstallation?.MeterNumber,
                    meterInstallation?.InstallationType,
                    rawJson,
                    response);

                return response;
            }
        }


        //Helper Method to save communication logs
        private void SaveCommunicationLog(string meterNo, string installType, string requestPayload, IActionResult response)
        {
            try
            {
                int statusCode = 500;
                string responsePayload = "";
                string remarks = "";
                string status = "FAILED";

                switch (response)
                {
                    case ObjectResult obj:
                        statusCode = obj.StatusCode ?? 200;
                        responsePayload = JsonConvert.SerializeObject(obj.Value);

                        if (statusCode >= 200 && statusCode < 300)
                        {
                            status = "SUCCESS";
                        }

                        remarks = responsePayload;
                        break;

                    case StatusCodeResult sc:
                        statusCode = sc.StatusCode;

                        if (statusCode >= 200 && statusCode < 300)
                        {
                            status = "SUCCESS";
                        }

                        remarks = $"Status Code : {statusCode}";
                        break;

                    default:
                        responsePayload = JsonConvert.SerializeObject(response);
                        remarks = responsePayload;
                        break;
                }

                _communicationLogService.Save(
                 new MICommunicationLog
                 {
                     MtrNo = meterNo,
                     InstallType = installType,
                     RequestPayload = requestPayload,
                     ResponsePayload = responsePayload,
                     StatusCode = statusCode,
                     Status = status,
                     Remarks = remarks,

                 });
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Failed to save MI communication log for meter {MeterNo}",
                    meterNo);
            }
        }
        /// <summary>
        /// Get Meter Role against Meter Catergory
        /// </summary>
        /// <param name="meterRole"></param>
        /// <returns></returns>
        private static MeterRole? GetMeterRole(string meterRole)
        {
            switch (meterRole?.ToUpper())
            {
                case "MAIN METER": return MeterRole.ConsumerMeter;
                case "CHECK METER": return MeterRole.CheckMeter;
                case "FEEDER METER": return MeterRole.FeederMeter;
                case "DT METER": return MeterRole.DTMeter;
                case "POLE METER": return MeterRole.PoleMonitoringMeter;
                case "SOLAR METER": return MeterRole.SolarMeter;
                case "BOUNDARY METER": return MeterRole.BoundaryMeter;
                case "SUB METER": return MeterRole.SubMeter;
                case "SYSTEM METER": return MeterRole.SystemMeter;
                case "GENERATION METER": return MeterRole.GenerationMeter;
                default: return MeterRole.ConsumerMeter;
            }
        }

        private class InstallationRequest
        {
            private readonly Dictionary<string, object> request;

            public InstallationRequest(Dictionary<string, object> request)
            {
                this.request = new Dictionary<string, object>(request, StringComparer.InvariantCultureIgnoreCase);
            }

            private Dictionary<string, UploadedFile> GetPhotos(string key, string defaultValue)
            {
                Dictionary<string, UploadedFile> uploadedPhotos = new Dictionary<string, UploadedFile>();
                List<UploadedFile> photos = null;
                string photoDetails = GetValueAsString(key, null);

                if (!String.IsNullOrEmpty(photoDetails))
                {
                    photos = JsonConvert.DeserializeObject<List<UploadedFile>>(photoDetails);

                    if (photos is not null && photos.Count > 0)
                    {
                        int startingPoint = photos.Count - 1;

                        for (int i = startingPoint; i >= 0; i--)
                        {
                            UploadedFile photo = photos[i];

                            if (String.IsNullOrEmpty(photo.FileName) || String.IsNullOrEmpty(photo.Photo))
                            {
                                photos.RemoveAt(i);
                            }
                        }
                    }

                    uploadedPhotos = new Dictionary<string, UploadedFile>();

                    foreach (UploadedFile photo in photos)
                    {
                        if (!String.IsNullOrEmpty(photo.Photo))
                        {
                            uploadedPhotos.Add(photo.Photo, photo);
                        }
                    }
                }

                return uploadedPhotos;
            }

            private string GetValueAsString(string key, string defaultValue)
            {
                string suppliedValue = defaultValue;


                if (request.ContainsKey(key))
                {
                    Object value = request[key];

                    if (value is not null)
                    {
                        suppliedValue = value.ToString();
                    }
                }

                return suppliedValue;
            }
            //private decimal GetValueAsDecimal(string key, decimal defaultValue)
            //{
            //    Object value = null;
            //    decimal suppliedValue = request.TryGetValue(key, out value) ? Convert.ToDecimal(value.ToString()) : defaultValue;

            //    return suppliedValue;
            //}
            private decimal GetValueAsDecimal(string key, decimal defaultValue)
            {
                decimal suppliedValue = defaultValue;
                if (request.ContainsKey(key))
                {
                    Object value = request[key];
                    if (value is not null)
                    {
                        suppliedValue = request.TryGetValue(key, out value) ? Convert.ToDecimal(value.ToString()) : defaultValue;
                    }
                    else
                    {
                        throw new ArgumentException($"The value for the  '{key}' cannot be null.");
                    }
                }
                return suppliedValue;
            }
            private byte GetValueAsByte(string key, byte defaultValue)
            {
                byte suppliedValue = defaultValue;
                if (request.ContainsKey(key))
                {
                    Object value = request[key];
                    if (value is not null)
                    {
                        suppliedValue = request.TryGetValue(key, out value) ? Convert.ToByte(value.ToString()) : defaultValue;
                    }
                    else
                    {
                        throw new ArgumentException($"The value for the  '{key}' cannot be null.");
                    }
                }
                return suppliedValue;
            }
            private bool GetValueAsBoolean(string key, bool defaultValue)
            {
                Object value = null;
                bool suppliedValue = request.TryGetValue(key, out value) ? Convert.ToBoolean(value.ToString()) : defaultValue;

                return suppliedValue;
            }
            public string Version { get { return GetValueAsString("version", null); } }
            public string ConsumerNumber { get { return GetValueAsString("consumerNumber", null); } }
            /// <summary>
            /// UAN cusumerno-1, cusumerno-2, cusumerno-3
            /// </summary>
            public string ConsumerUAN { get { return GetValueAsString("consumerUAN", null); } }
            public string ConsumerName { get { return GetValueAsString("consumerName", null); } }
            public string NewMeterSerialNumber { get { return GetValueAsString("newMeterSerialNumber", null); } }
            public string NewMeterMake { get { return GetValueAsString("newMeterMake", null); } }
            public DateTime InstallationDate
            {
                get
                {
                    DateTime installationDate = new DateTime(2010, 01, 01);
                    string value = GetValueAsString("installationDate", null);

                    if (!String.IsNullOrEmpty(value))
                    {
                        installationDate = DateTime.ParseExact(value, "yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
                    }

                    return installationDate;
                }
            }
            public string InstallationAddress { get { return GetValueAsString("installationAddress", null); } }
            public string InstallationType { get { return GetValueAsString("installationType", null); } }
            public string InstalledBy { get { return GetValueAsString("installedBy", null); } }
            public string InstallationRemark { get { return GetValueAsString("installationRemark", null); } }
            public string MeteringMode { get { return GetValueAsString("meteringMode", null); } }
            public string PaymentMode { get { return GetValueAsString("paymentMode", null); } }
            public string NatureOfPremises { get { return GetValueAsString("natureOfPremises", null); } }
            public string OfficeHierarchy { get { return GetValueAsString("officeHierarchy", null); } }
            public string NetworkHierarchy { get { return GetValueAsString("networkHierarchy", null); } }
            public string Pole { get { return GetValueAsString("pole", null); } }
            public decimal Latitude { get { return GetValueAsDecimal("latitude", 0); } }
            public decimal longitude { get { return GetValueAsDecimal("longitude", 0); } }
            public decimal SanctionedLoad { get { return GetValueAsDecimal("sanctionedLoad", 0); } }
            public bool IsOldMeterAvailable { get { return GetValueAsBoolean("isOldMeterAvailable", false); } }
            public bool IsOldMeterReadingVisible { get { return GetValueAsBoolean("isOldMeterReadingVisible", false); } }
            public string OldMeterSerialNumber { get { return GetValueAsString("oldMeterSerialNumber", null); } }
            public string OldMeterMake { get { return GetValueAsString("oldMeterMake", null); } }
            public string OldMeterStatus { get { return GetValueAsString("oldMeterStatus", null); } }
            public string ReasonForChange { get { return GetValueAsString("reasonForChange", null); } }
            public decimal? NewMeterMF { get { return GetValueAsDecimal("newMeterMF", 0); } }

            public string MeterCTRatio { get { return GetValueAsString("meterCTRatio", null); } }
            public string MeterPTRatio { get { return GetValueAsString("meterPTRatio", null); } }
            public string ExternalCTRatio { get { return GetValueAsString("externalCTRatio", null); } }
            public string ExternalPTRatio { get { return GetValueAsString("externalPTRatio", null); } }
            public List<MeterReading> NewMeterReadings
            {
                get
                {
                    List<MeterReading> meterReadings = null;
                    string readings = GetValueAsString("newMeterReadings", null);

                    if (!String.IsNullOrEmpty(readings))
                    {
                        meterReadings = JsonConvert.DeserializeObject<List<MeterReading>>(readings);
                    }

                    if (meterReadings is not null && meterReadings.Count > 0)
                    {
                        int startingPoint = meterReadings.Count - 1;

                        for (int i = startingPoint; i >= 0; i--)
                        {
                            MeterReading reading = meterReadings[i];

                            if (String.IsNullOrEmpty(reading.ReadingType) && !reading.ReadingValue.HasValue)
                            {
                                meterReadings.RemoveAt(i);
                            }
                        }
                    }

                    return meterReadings;
                }
            }
            public List<MeterSealDetails> NewMeterSeals
            {
                get
                {
                    List<MeterSealDetails> sealDetails = null;
                    string seals = GetValueAsString("newMeterSeals", null);

                    if (!String.IsNullOrEmpty(seals))
                    {
                        sealDetails = JsonConvert.DeserializeObject<List<MeterSealDetails>>(seals);
                    }

                    return sealDetails;
                }
            }
            public Dictionary<string, UploadedFile> NewMeterPhotos { get { return GetPhotos("newMeterPhotos", null); } }
            public List<MeterReading> OldMeterReadings
            {
                get
                {
                    List<MeterReading> meterReadings = null;
                    string readings = GetValueAsString("oldMeterReadings", null);

                    if (!String.IsNullOrEmpty(readings))
                    {
                        meterReadings = JsonConvert.DeserializeObject<List<MeterReading>>(readings);
                    }

                    if (meterReadings is not null && meterReadings.Count > 0)
                    {
                        int startingPoint = meterReadings.Count - 1;

                        for (int i = startingPoint; i >= 0; i--)
                        {
                            MeterReading reading = meterReadings[i];

                            if (String.IsNullOrEmpty(reading.ReadingType) && !reading.ReadingValue.HasValue)
                            {
                                meterReadings.RemoveAt(i);
                            }
                        }
                    }

                    return meterReadings;
                }
            }
            public List<MeterSealDetails> OldMeterSeals
            {
                get
                {
                    List<MeterSealDetails> sealDetails = null;
                    string seals = GetValueAsString("oldMeterSeals", null);

                    if (!String.IsNullOrEmpty(seals))
                    {
                        sealDetails = JsonConvert.DeserializeObject<List<MeterSealDetails>>(seals);
                    }

                    return sealDetails;
                }
            }
            public Dictionary<string, UploadedFile> OldMeterPhotos { get { return GetPhotos("oldMeterPhotos", null); } }
            public string Extension { get { return GetValueAsString("Extension", null); } }

            /// <summary>
            /// getting meterCategory from WFM then converted it to enum for meter roles
            /// </summary>
            public string MeterRole { get { return GetValueAsString("meterCategory", null); } }
            /// <summary>
            /// PK of ServiceConnection table
            /// </summary>
            public int? ServiceConnectionId { get; set; }
            /// <summary>
            /// for insertion new meter true/1 and for update false/0 
            /// ESC payload, NSC payload, LE/LR, gateway, Partial O&M(NIC, SEAL and SIM) and incoming new payload.
            /// In case of PD it will consider as null.
            /// </summary>
            public byte? IsInserted
            {
                get { return GetValueAsByte("isInserted", 1); }
            }
        }
    }
}
