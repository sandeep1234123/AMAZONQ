using Dapper;
using Genus.IoT.DataPersistence;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Data;

namespace Providers.Repository
{
    public class MeterSwapIntegrationRepository : BaseApplicationRepository, IMeterSwapIntegrationRepository
    {
        private readonly AssetDataStoreContext _assetDataStoreContext;
        public MeterSwapIntegrationRepository(AssetStoreContext assetStoreContext, AssetDataStoreContext assetDataStoreContext) : base(assetStoreContext)
        {
            _assetDataStoreContext = assetDataStoreContext;
        }
        public async Task<MeterSwapResponseModel> SaveMeterSwapAsync(MeterSwapRequestModel request)
        {
            MeterSwapResponseModel response = null;
            // using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            //{ // Serialize request payload
            var fullPayload = JsonSerializer.Serialize(request);
            var parameters = new DynamicParameters();
            parameters.Add("@p_operation", request.operationType);
            parameters.Add("@p_source_mtrno", request.source.meter.meterNumber);
            parameters.Add("@p_target_mtrno", request.target.meter.meterNumber);
            parameters.Add("@p_source_consumer_no", request.source.consumer.consumerNumber);
            parameters.Add("@p_target_consumer_no", request.target.consumer.consumerNumber);
            parameters.Add("@p_entityid", request.transactionId);
            parameters.Add("@p_fullpayload", fullPayload);
            response = (await _assetDataStoreContext.CallFunctionForListAsync<MeterSwapResponseModel>("public.process_meter_swap", parameters)).FirstOrDefault();
            return response;
        }
        public async Task<MeterSwapResponseModel> SaveMeterChangeAsync(MeterSwapRequestModel request)
        {
            MeterSwapResponseModel response = null;
            // using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            //{ // Serialize request payload
            var fullPayload = JsonSerializer.Serialize(request);
            var parameters = new DynamicParameters();
            parameters.Add("@p_operation", request.operationType);
            parameters.Add("@p_source_mtrno", request.source.meter.meterNumber);
            parameters.Add("@p_target_mtrno", request.target.meter.meterNumber);
            parameters.Add("@p_source_consumer_no", request.source.consumer.consumerNumber);
            parameters.Add("@p_target_consumer_no", request.target.consumer.consumerNumber);
            parameters.Add("@p_entityid", request.transactionId);
            parameters.Add("@p_fullpayload", fullPayload);
            response = (await _assetDataStoreContext.CallFunctionForListAsync<MeterSwapResponseModel>("public.process_meter_change", parameters)).FirstOrDefault();
            return response;
        }
        public async Task<MeterSwapResponseModel> SaveSingleConsumerAsync(MeterSwapRequestModel request)
        {
            MeterSwapResponseModel response = null;
            // using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            //{ // Serialize request payload
            var fullPayload = JsonSerializer.Serialize(request);
            var parameters = new DynamicParameters();
            parameters.Add("@p_operation", request.operationType);
            parameters.Add("@p_source_mtrno", request.source.meter.meterNumber);
            parameters.Add("@p_target_mtrno", request.target.meter.meterNumber);
            parameters.Add("@p_source_consumer_no", request.source.consumer.consumerNumber);
            parameters.Add("@p_target_consumer_no", request.target.consumer.consumerNumber);
            parameters.Add("@p_entityid", request.transactionId);
            parameters.Add("@p_fullpayload", fullPayload);
            response = (await _assetDataStoreContext.CallFunctionForListAsync<MeterSwapResponseModel>("public.process_single_consumer", parameters)).FirstOrDefault();
            return response;
        }

        public DataTable GetSwappingMeterList(string value, int pageNo, int pageSize)

        {

            DataTable swappingMeterList = null;

            try

            {

                string query = @"SELECT * FROM public.fn_get_meter_swap_data(@p_statusremarks::text,@p_page_no::int,@p_page_size::int)";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@p_statusremarks", value ?? "");

                parameters.Add("@p_page_no", pageNo);

                parameters.Add("@p_page_size", pageSize);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())

                {

                    swappingMeterList = dataLibrary.SQLGetDataTable(query, parameters);

                }

                return swappingMeterList;

            }

            catch (Exception ex)

            {

                throw (ex);

            }

        }

        public DataTable GetOperationList()

        {

            DataTable operationDataList = null;

            try

            {

                string query = @"Select operation as text, operation as value 

         From public.meter_swap_logs  Group By operation";

                //string query = @"SELECT * FROM get_initial_master_sync_rj_details(@p_input_text::text)";

                //ParameterCollection parameters = new ParameterCollection();

                //parameters.Add("@p_input_text", searchText ?? "");

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())

                {

                    operationDataList = dataLibrary.SQLGetDataTable(query, null);

                }

                return operationDataList;

            }

            catch (Exception ex)

            {

                throw (ex);

            }

        }

    }
}
