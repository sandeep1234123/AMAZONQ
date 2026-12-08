using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Prepayment;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class ReportsRepository : BaseApplicationRepository, IReportsRepository
    {
        public ReportsRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {
        }

        //public DataSet Get(Reports requestfilters, int tenantID, int userID, bool isDebuggingEnabled = false)
        //{
        //    DataSet dataset = new DataSet();

        //    string query = @"select * from public.get_master_data_report( @selected_official_hierarchy, @phasetype, @p_istod, @p_metering_mode, @reporttype) ";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@selected_official_hierarchy", requestfilters.OffHierarchy);
        //    parameters.Add("@phasetype", requestfilters.PhaseType);
        //    parameters.Add("@p_istod", requestfilters.TodType);
        //    parameters.Add("@p_metering_mode", requestfilters.MeteringType);
        //    parameters.Add("@reporttype", requestfilters.ReportType);


        //    DataTable masterReport = null;

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
        //    {
        //        masterReport = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (masterReport?.Rows.Count > 0)
        //    {

        //        masterReport.TableName = "Master Data Report";
        //        if (masterReport.Columns.Contains("region"))
        //        {
        //            masterReport.Columns["region"].ColumnName = "Region";
        //        }
        //        masterReport.Columns["zone"].ColumnName = "Zone";
        //        masterReport.Columns["circle"].ColumnName = "Circle";
        //        masterReport.Columns["division"].ColumnName = "Division";
        //        masterReport.Columns["subdivision"].ColumnName = "Subdivision";
        //        masterReport.Columns["substation"].ColumnName = "Substation";
        //        masterReport.Columns["feeder_name"].ColumnName = "FeederName";
        //        masterReport.Columns["feeder_code"].ColumnName = "FeederCode";
        //        masterReport.Columns["consumer_number"].ColumnName = "ConsumerNumber";
        //        masterReport.Columns["consumer_name"].ColumnName = "ConsumerName";
        //        masterReport.Columns["consumer_address"].ColumnName = "ConsumerAddress";
        //        masterReport.Columns["sanctioned_load"].ColumnName = "SanctionedLoad";
        //        masterReport.Columns["consumer_category"].ColumnName = "ConsumerCategory";
        //        masterReport.Columns["supply_type"].ColumnName = "SupplyType";
        //        masterReport.Columns["external_ct_ratio"].ColumnName = "ExternalCtRatio";
        //        masterReport.Columns["external_pt_ratio"].ColumnName = "ExternalPtRatio";
        //        masterReport.Columns["multiplying_factor"].ColumnName = "MultiplyingFactor";
        //        masterReport.Columns["tod"].ColumnName = "TOD";
        //        masterReport.Columns["new_meter_serial_number"].ColumnName = "NewMeterSerialNumber";
        //        masterReport.Columns["communication_type"].ColumnName = "CommunicationType";
        //        masterReport.Columns["new_meter_phase_type"].ColumnName = "NewMeterPhaseType";
        //        masterReport.Columns["installation_type"].ColumnName = "InstallationType";
        //        masterReport.Columns["metering_mode"].ColumnName = "MeteringMode";
        //        masterReport.Columns["payment_mode"].ColumnName = "PaymentMode";
        //        masterReport.Columns["installtion_date"].ColumnName = "InstalltionDate";

        //        dataset.Tables.Add(masterReport);
        //        //dataset.Tables.Add(GetMeterSealsDetail(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
        //        //dataset.Tables.Add(GetMeterReading(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
        //        //dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));

        //    }

        //    return dataset;
        //}
        //public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        //{
        //    //DataSet dataset = new DataSet();

        //    string query = @"select * from public.get_master_data_report( @selected_official_hierarchy, @phasetype, @p_istod, @p_metering_mode, @reporttype) ";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@selected_official_hierarchy", rangeRequest.Filters.ContainsKey("OffHierarchy") ? rangeRequest.Filters["OffHierarchy"] : "");
        //    parameters.Add("@phasetype", rangeRequest.Filters.ContainsKey("PhaseType") ? rangeRequest.Filters["PhaseType"] : "");
        //    parameters.Add("@p_istod", rangeRequest.Filters.ContainsKey("TodType") ? rangeRequest.Filters["TodType"] : "");
        //    parameters.Add("@p_metering_mode", rangeRequest.Filters.ContainsKey("MeteringType") ? rangeRequest.Filters["MeteringType"] : "");
        //    parameters.Add("@reporttype", rangeRequest.Filters.ContainsKey("ReportType") ? rangeRequest.Filters["ReportType"] : "");


        //    DataTable masterReport = null;

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
        //    {
        //        masterReport = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    if (masterReport?.Rows.Count > 0)
        //    {

        //        masterReport.TableName = "Master Data Report";
        //        if (masterReport.Columns.Contains("region"))
        //        {
        //            masterReport.Columns["region"].ColumnName = "Region";
        //        }
        //        masterReport.Columns["zone"].ColumnName = "Zone";
        //        masterReport.Columns["circle"].ColumnName = "Circle";
        //        masterReport.Columns["division"].ColumnName = "Division";
        //        masterReport.Columns["subdivision"].ColumnName = "Subdivision";
        //        masterReport.Columns["substation"].ColumnName = "Substation";
        //        masterReport.Columns["feeder_name"].ColumnName = "FeederName";
        //        masterReport.Columns["feeder_code"].ColumnName = "FeederCode";
        //        masterReport.Columns["consumer_number"].ColumnName = "ConsumerNumber";
        //        masterReport.Columns["consumer_name"].ColumnName = "ConsumerName";
        //        masterReport.Columns["consumer_address"].ColumnName = "ConsumerAddress";
        //        masterReport.Columns["sanctioned_load"].ColumnName = "SanctionedLoad";
        //        masterReport.Columns["consumer_category"].ColumnName = "ConsumerCategory";
        //        masterReport.Columns["supply_type"].ColumnName = "SupplyType";
        //        masterReport.Columns["external_ct_ratio"].ColumnName = "ExternalCtRatio";
        //        masterReport.Columns["external_pt_ratio"].ColumnName = "ExternalPtRatio";
        //        masterReport.Columns["multiplying_factor"].ColumnName = "MultiplyingFactor";
        //        masterReport.Columns["tod"].ColumnName = "TOD";
        //        masterReport.Columns["new_meter_serial_number"].ColumnName = "NewMeterSerialNumber";
        //        masterReport.Columns["communication_type"].ColumnName = "CommunicationType";
        //        masterReport.Columns["new_meter_phase_type"].ColumnName = "NewMeterPhaseType";
        //        masterReport.Columns["installation_type"].ColumnName = "InstallationType";
        //        masterReport.Columns["metering_mode"].ColumnName = "MeteringMode";
        //        masterReport.Columns["payment_mode"].ColumnName = "PaymentMode";
        //        masterReport.Columns["installtion_date"].ColumnName = "InstalltionDate";

        //        //dataset.Tables.Add(masterReport);
        //        //dataset.Tables.Add(GetMeterSealsDetail(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
        //        //dataset.Tables.Add(GetMeterReading(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
        //        //dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));

        //    }
        //    return masterReport;
        //}
        public DataTable getMasterDataReport(string offHierarchy, string phaseType, string todType, string meteringType, string reportType, string isSyncReq, string searchType, string serachText, bool download, string format, int page, int pagesize)
        {
            string query = @"select * from public.get_master_data_report(@selected_official_hierarchy::text, @phasetype::text, @p_istod::text, @p_metering_mode::text, @reporttype::text, @isSyncReq::text, @searchType::text, @serachText::text, @page, @pagesize)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@selected_official_hierarchy", offHierarchy ?? "");
            parameters.Add("@phasetype",phaseType ?? "");
            parameters.Add("@p_istod", todType ?? "");
            parameters.Add("@p_metering_mode", meteringType ?? "");
            parameters.Add("@reporttype", reportType ?? "");
            parameters.Add("@isSyncReq", isSyncReq ?? "");
            parameters.Add("@searchType", searchType ?? "");
            parameters.Add("@serachText", serachText ?? "");
            parameters.Add("@page", page * pagesize);
            parameters.Add("@pagesize", pagesize);


            DataTable masterReport = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                masterReport = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (masterReport?.Rows.Count > 0)
            {

                masterReport.TableName = "Master Data Report";
                if (masterReport.Columns.Contains("region"))
                {
                    masterReport.Columns["region"].ColumnName = "Region";
                }
                masterReport.Columns["zone"].ColumnName = "Zone";
                masterReport.Columns["circle"].ColumnName = "Circle";
                masterReport.Columns["division"].ColumnName = "Division";
                masterReport.Columns["subdivision"].ColumnName = "Subdivision";
                masterReport.Columns["substation"].ColumnName = "Substation";
                masterReport.Columns["feeder_name"].ColumnName = "FeederName";
                masterReport.Columns["feeder_code"].ColumnName = "FeederCode";
                masterReport.Columns["consumer_number"].ColumnName = "ConsumerNumber";
                masterReport.Columns["consumer_name"].ColumnName = "ConsumerName";
                masterReport.Columns["consumer_address"].ColumnName = "ConsumerAddress";
                masterReport.Columns["sanctioned_load"].ColumnName = "SanctionedLoad";
                masterReport.Columns["consumer_category"].ColumnName = "ConsumerCategory";
                masterReport.Columns["supply_type"].ColumnName = "SupplyType";
                masterReport.Columns["external_ct_ratio"].ColumnName = "ExternalCtRatio";
                masterReport.Columns["external_pt_ratio"].ColumnName = "ExternalPtRatio";
                masterReport.Columns["multiplying_factor"].ColumnName = "MultiplyingFactor";
                masterReport.Columns["tod"].ColumnName = "TOD";
                masterReport.Columns["new_meter_serial_number"].ColumnName = "NewMeterSerialNumber";
                masterReport.Columns["communication_type"].ColumnName = "CommunicationType";
                masterReport.Columns["new_meter_phase_type"].ColumnName = "NewMeterPhaseType";
                masterReport.Columns["installation_type"].ColumnName = "InstallationType";
                masterReport.Columns["metering_mode"].ColumnName = "MeteringMode";
                masterReport.Columns["payment_mode"].ColumnName = "PaymentMode";
                masterReport.Columns["installtion_date"].ColumnName = "InstalltionDate";
                masterReport.Columns["CREATED_DATE"].ColumnName = "Created Date";
                masterReport.Columns["SyncAttemptCount"].ColumnName = "Sync Attempt Count";
                masterReport.Columns["LastAttemptSyncDatetime"].ColumnName = "Last Attempt Sync Datetime";
                masterReport.Columns["SyncRemarks"].ColumnName = "Sync Remarks";
                masterReport.Columns["SyncRequired"].ColumnName = "Sync Required";
                masterReport.Columns["SyncDate"].ColumnName = "Sync Date";
                masterReport.Columns["OldMeterNo"].ColumnName = "Old Meter No";
                masterReport.Columns["OldMeterMake"].ColumnName = "Old Meter Make";

                //dataset.Tables.Add(masterReport);
                //dataset.Tables.Add(GetMeterSealsDetail(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                //dataset.Tables.Add(GetMeterReading(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                //dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, masterReport.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));

            }
            return masterReport;
        }
    }
}