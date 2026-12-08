using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Providers.AdapterFactory;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.AdapterSource
{
    public class UPPCLCommonAdapter : IRequestWFMAdapter
    {
        private readonly ICommonRepository _repo;

        public UPPCLCommonAdapter(ICommonRepository repo)
        {
            _repo = repo;
        }

        public async Task<List<IncrementalCommonParameters>> ConvertAsync(object input)
        {
            List<UPPCLRequestParameters> requests;

            if (input is List<UPPCLRequestParameters> uppclRequests)
            {
                requests = uppclRequests;
            }
            else if (input is JArray jArray)
            {
                requests = jArray.ToObject<List<UPPCLRequestParameters>>();
            }
            else
            {
                requests = JsonConvert.DeserializeObject<List<UPPCLRequestParameters>>(
                    JsonConvert.SerializeObject(input));
            }

            if (requests == null || requests.Count == 0)
            {
                throw new Exception(
                    $"Unable to convert input to List<UPPCLRequestParameters>. Actual type: {input?.GetType().FullName}");
            }

            List<IncrementalCommonParameters> result =
                new List<IncrementalCommonParameters>();

            foreach (var request in requests)
            {
                IncrementalCommonParameters commonRequest =
                    new IncrementalCommonParameters
                    {
                        RequestId = request.RequestId,
                        AccountId = request.AccountId,
                        ConsumerName = request.Name,

                        Address1 = request.Address1,
                        Address2 = request.Address2,
                        Address3 = request.Address3,

                        Pincode = request.Pincode,

                        MobileNumber = request.MobileNumber,
                        Email = request.EmailAddress,

                        MeterNumber = request.MeterSerialNumber,
                        MeterMake = request.MeterMakeName,
                        MeterType = request.MeterType,
                        MeterInstallDate = request.MeterInstallDate,

                        ConnectionDate = request.DateOfConnection,

                        Load = request.SanctionLoad,
                        LoadUnit = request.SLUnit,

                        Phase = request.Phase,
                        SupplyVoltage = request.SupplyVoltage,
                        MultiplyingFactor = request.MultiplyingFactor,

                        Tariff = request.SubCategoryId,

                        DivisionCode = request.DivisionCode,
                        SubdivisionCode = request.SubdivId,
                        FeederCode = request.FeederId,
                        DtrCode = request.DtrId,
                        SubstationCode = request.SubstationCode,

                        Latitude = request.Latitude,
                        Longitude = request.Longitude,

                        ConsumerType = request.ConsumerType,
                        ConnectionType = request.ConnectionType,

                        Status = request.Status
                    };

                result.Add(commonRequest);
            }

            return result;
        }

        public async Task<List<UPPCLCommonParameterknoUpdate>> ConvertAsyncknoUpdate(object input)
        {
            List<UPPCLRequestknoUpdateParameters> requests;

            if (input is List<UPPCLRequestknoUpdateParameters> uppclRequests)
            {
                requests = uppclRequests;
            }
            else if (input is JArray jArray)
            {
                requests = jArray.ToObject<List<UPPCLRequestknoUpdateParameters>>();
            }
            else
            {
                requests = JsonConvert.DeserializeObject<List<UPPCLRequestknoUpdateParameters>>(
                    JsonConvert.SerializeObject(input));
            }

            if (requests == null || requests.Count == 0)
            {
                throw new Exception(
                    $"Unable to convert input to List<UPPCLRequestParameters>. Actual type: {input?.GetType().FullName}");
            }

            List<UPPCLCommonParameterknoUpdate> result =
                new List<UPPCLCommonParameterknoUpdate>();

            foreach (var request in requests)
            {
                UPPCLCommonParameterknoUpdate commonRequest =
                    new UPPCLCommonParameterknoUpdate
                    {
                        consumerNo = request.consumerNo,
                        newMeterNumber = request.newMeterNumber,
                        applicationID = request.applicationID,
                        accNo = request.accNo,
                    };

                result.Add(commonRequest);
            }

            return result;
        }
    }
}
