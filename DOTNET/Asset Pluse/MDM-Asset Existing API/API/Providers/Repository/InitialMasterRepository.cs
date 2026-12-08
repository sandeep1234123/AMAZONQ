using Dapper;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Office2016.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Integration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Npgsql;
using NpgsqlTypes;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;
using System.Xml;
using System.Xml.Schema;




namespace Providers.Repository
{
    public class InitialMasterRepository : BaseApplicationRepository, IInitialMasterRepository
    {

        public InitialMasterRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {
        }

        #region RJ

        public string AddInitialMasterSyncRJ(InitialMasterSync_RJ installationDetails, int tenantID, int userID, bool IsUpdateRequired)
        {
            int rowsInserted = -1;

            // TransactionID generation: use existing or generate new
            string newTransactionId = string.IsNullOrEmpty(installationDetails.TransactionID)
                ? GenerateNewRequestId()
                : installationDetails.TransactionID;

            // INSERT statement updated: removed TokanNo, aligned columns to class/table
            string sqlQuery;
            if (IsUpdateRequired)
            {
                sqlQuery = @"
                    UPDATE public.initialmastersyncRJ
                    SET                        
                        name = @name,
                        accno = @accno,
                        address = @address,
                        emailid = @emailid,
                        mobileno = @mobileno,
                        tariffcode = @tariffcode,
                        connection_category = @connection_category,
                        consumerstatus = @consumerstatus,
                        conload = @conload,
                        sanload = @sanload,
                        dtccode = @dtccode,
                        xikvacode = @xikvacode,
                        substationcode = @substationcode,
                        kworhp = @kworhp,
                        phase = @phase,                        
                        metermake = @metermake,
                        mtrstatus = @mtrstatus,
                        installation_date = @installation_date,
                        metering_voltage = @metering_voltage,
                        supply_voltage = @supply_voltage,
                        contractdemand = @contractdemand,
                        mf = @mf,                        
                        issmartmeter = @issmartmeter,                        
                        createdby = @createdby,
                        updatedate = @updatedate,
                        updateby = @updateby,
                        status = @status,
                        statusremarks = @statusremarks,
                        sync1 = @sync1,
                        sync1remarks = @sync1remarks,
                        sync2 = @sync2,
                        sync2remarks = @sync2remarks,
                        sync3 = @sync3,
                        sync3remarks = @sync3remarks,
                        last12MonthAvgConsumption = @last12MonthAvgConsumption,
                        lastFyAvgConsumption = @lastFyAvgConsumption,
                        lastYrSameMonthConsumption = @lastYrSameMonthConsumption,
                        sdocode = @sdocode
                        WHERE kno = @kno AND meterno = @meterno AND transactionid = @transactionid ";

            }
            else
            {
                sqlQuery = @"
                                INSERT INTO public.initialmastersyncRJ (
                                    sdocode, kno, name, accno, address, emailid, mobileno, tariffcode,
                                    connection_category, consumerstatus, conload, sanload, dtccode, xikvacode,
                                    substationcode, kworhp, phase, meterno, metermake, mtrstatus,
                                    installation_date, metering_voltage, supply_voltage, contractdemand,
                                    mf, transactionid, issmartmeter,
                                    createddate, createdby,
                                    updatedate, updateby,
                                    status, statusremarks,
                                    sync1, sync1remarks,
                                    sync2, sync2remarks,
                                    sync3, sync3remarks,last12MonthAvgConsumption,lastFyAvgConsumption,lastYrSameMonthConsumption
                                ) VALUES (
                                    @sdocode, @kno, @name, @accno, @address, @emailid, @mobileno, @tariffcode,
                                    @connection_category, @consumerstatus, @conload, @sanload, @dtccode, @xikvacode,
                                    @substationcode, @kworhp, @phase, @meterno, @metermake, @mtrstatus,
                                    @installation_date, @metering_voltage, @supply_voltage, @contractdemand,
                                    @mf, @transactionid, @issmartmeter,
                                    @createddate, @createdby,
                                    @updatedate, @updateby,
                                    @status, @statusremarks,
                                    @sync1, @sync1remarks,
                                    @sync2, @sync2remarks,
                                    @sync3, @sync3remarks,
                                    @last12MonthAvgConsumption,
                                    @lastFyAvgConsumption,
                                    @lastYrSameMonthConsumption
                                ) ";
            }

            var parameters = new ParameterCollection();
            // Core fields
            parameters.Add("@sdocode", installationDetails.SDOCODE);
            parameters.Add("@kno", installationDetails.KNO);
            parameters.Add("@name", installationDetails.Name);
            parameters.Add("@accno", installationDetails.ACCNO);
            parameters.Add("@address", installationDetails.Address);
            parameters.Add("@emailid", installationDetails.EmailID ?? (object)DBNull.Value);
            parameters.Add("@mobileno", installationDetails.MobileNo ?? (object)DBNull.Value);
            parameters.Add("@tariffcode", installationDetails.TariffCode);
            parameters.Add("@connection_category", installationDetails.Connection_Category);
            parameters.Add("@consumerstatus", installationDetails.ConsumerStatus);
            parameters.Add("@conload", installationDetails.CONLOAD);
            parameters.Add("@sanload", installationDetails.SANLOAD);
            parameters.Add("@dtccode", installationDetails.DTCCODE);
            parameters.Add("@xikvacode", installationDetails.XIKVACODE);
            parameters.Add("@substationcode", installationDetails.SUBSTATIONCODE);
            parameters.Add("@kworhp", installationDetails.KWORHP);
            parameters.Add("@phase", installationDetails.PHASE);
            parameters.Add("@meterno", installationDetails.METERNO);
            parameters.Add("@metermake", installationDetails.METERMAKE);
            parameters.Add("@mtrstatus", installationDetails.MTRSTATUS);
            DateTime installationDate = DateTime.ParseExact(installationDetails.INSTALLATION_DATE, "dd-MM-yyyy", CultureInfo.InvariantCulture);
            parameters.Add("@installation_date", installationDate);
            //parameters.Add("@installation_date", installationDetails.INSTALLATION_DATE);
            parameters.Add("@metering_voltage", installationDetails.METERING_VOLTAGE);
            parameters.Add("@supply_voltage", installationDetails.SUPPLY_VOLTAGE);
            parameters.Add("@contractdemand", installationDetails.CONTRACTDEMAND);
            parameters.Add("@mf", installationDetails.MF);

            // TransactionID and flags
            parameters.Add("@transactionid", newTransactionId);
            parameters.Add("@issmartmeter", installationDetails.isSmartMeter);
            DateTime updationDate = DateTime.ParseExact(installationDetails.UpdateDate, "dd-MM-yyyy", CultureInfo.InvariantCulture);

            // Audit fields
            if (!IsUpdateRequired)
                parameters.Add("@createddate", DateTime.Now);



            parameters.Add("@createdby", userID.ToString());
            parameters.Add("@updatedate", updationDate);
            parameters.Add("@updateby", installationDetails.UpdateBy != null ? installationDetails.UpdateBy : DBNull.Value);

            // Status and sync columns
            parameters.Add("@status", "RECEIVED");
            parameters.Add("@statusremarks", installationDetails.StatusRemarks != null ? installationDetails.StatusRemarks : DBNull.Value);
            parameters.Add("@sync1", "RECEIVED");
            parameters.Add("@sync1remarks", installationDetails.Sync1Remarks != null ? installationDetails.Sync1Remarks : DBNull.Value);
            parameters.Add("@sync2", "RECEIVED");
            parameters.Add("@sync2remarks", installationDetails.Sync2Remarks != null ? installationDetails.Sync2Remarks : DBNull.Value);
            parameters.Add("@sync3", "RECEIVED");
            parameters.Add("@sync3remarks", installationDetails.Sync3Remarks != null ? installationDetails.Sync3Remarks : DBNull.Value);

            parameters.Add("@last12MonthAvgConsumption", installationDetails.last12MonthAvgConsumption);
            parameters.Add("@lastFyAvgConsumption", installationDetails.lastFyAvgConsumption);
            parameters.Add("@lastYrSameMonthConsumption", installationDetails.lastYrSameMonthConsumption);

            using (var dataLibrary = base.GetDataLibraryInstance())
            {
                // Ensure meter exists before inserting
                if (!IsMeterNumberExists(installationDetails.METERNO, installationDetails.KNO.ToString(), dataLibrary))
                    return "2";  // Meter not found

                rowsInserted = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            // Return new TransactionID if insert succeeded, else row count as string
            return rowsInserted > 0 ? newTransactionId : rowsInserted.ToString();
        }

        public string AddInitialMasterSyncRJNonSmartOldMeter(InitialMasterSync_RJ installationDetails, int tenantID, int userID, bool IsUpdateRequired, bool isSmartMeter)
        {
            int rowsInserted = -1;
            int existingCount = -1;
            // TransactionID generation: use existing or generate new
            string newTransactionId = string.IsNullOrEmpty(installationDetails.TransactionID)
                ? GenerateNewRequestId()
                : installationDetails.TransactionID;

            // INSERT statement updated
            string sqlQuery;

            sqlQuery = @"SELECT * FROM public.initialmastersyncrj_nonsmartoldmeter where LOWER(kno) = LOWER(@kno) and meterno = @meterno";

            ParameterCollection checkParams = new ParameterCollection();
            checkParams.Add("@kno", installationDetails.KNO);
            checkParams.Add("@meterno", installationDetails.METERNO);

            using (var dataLibrary = base.GetDataLibraryInstance())
            {
                existingCount = Convert.ToInt32(dataLibrary.ExecuteScalar(sqlQuery, checkParams));
            }
            if (isSmartMeter)
            {
                if (existingCount > 0)
                {
                    using (var dataLibrary = base.GetDataLibraryInstance())
                    {
                        // Update table
                        string updateQuery = @"UPDATE public.initialmastersyncrj_nonsmartoldmeter SET issmartmeter = 'YES' , updatedissmartmeterflag = @date
                                    WHERE LOWER(kno) = LOWER(@kno) and meterno = @meterno";

                        ParameterCollection updateParams = new ParameterCollection();
                        updateParams.Add("@kno", installationDetails.KNO);
                        updateParams.Add("@meterno", installationDetails.METERNO);
                        updateParams.Add("@date", DateTime.Now);
                        dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams, true);
                        return "Updated";
                    }
                }
            }

            if (existingCount == 0)
            {
                sqlQuery = @"
                                INSERT INTO public.initialmastersyncrj_nonsmartoldmeter (
                                    sdocode, kno, name, accno, address, emailid, mobileno, tariffcode,
                                    connection_category, consumerstatus, conload, sanload, dtccode, xikvacode,
                                    substationcode, kworhp, phase, meterno, metermake, mtrstatus,
                                    installation_date, metering_voltage, supply_voltage, contractdemand,
                                    mf, transactionid, issmartmeter,
                                    createddate, createdby,
                                    updatedate, updateby,
                                    status, statusremarks,
                                    sync1, sync1remarks,
                                    sync2, sync2remarks,
                                    sync3, sync3remarks,last12MonthAvgConsumption,lastFyAvgConsumption,lastYrSameMonthConsumption
                                ) VALUES (
                                    @sdocode, @kno, @name, @accno, @address, @emailid, @mobileno, @tariffcode,
                                    @connection_category, @consumerstatus, @conload, @sanload, @dtccode, @xikvacode,
                                    @substationcode, @kworhp, @phase, @meterno, @metermake, @mtrstatus,
                                    @installation_date, @metering_voltage, @supply_voltage, @contractdemand,
                                    @mf, @transactionid, @issmartmeter,
                                    @createddate, @createdby,
                                    @updatedate, @updateby,
                                    @status, @statusremarks,
                                    @sync1, @sync1remarks,
                                    @sync2, @sync2remarks,
                                    @sync3, @sync3remarks,
                                    @last12MonthAvgConsumption,
                                    @lastFyAvgConsumption,
                                    @lastYrSameMonthConsumption
                                ) ";

                var parameters = new ParameterCollection();
                // Core fields
                parameters.Add("@sdocode", ToDbString(installationDetails.SDOCODE));
                parameters.Add("@kno", ToDbString(installationDetails.KNO));
                parameters.Add("@name", ToDbString(installationDetails.Name));
                parameters.Add("@accno", ToDbString(installationDetails.ACCNO));
                parameters.Add("@address", ToDbString(installationDetails.Address));
                parameters.Add("@emailid", ToDbString(installationDetails.EmailID));
                parameters.Add("@mobileno", ToDbString(installationDetails.MobileNo));

                parameters.Add("@tariffcode", ToDbString(installationDetails.TariffCode));
                parameters.Add("@connection_category", ToDbString(installationDetails.Connection_Category));
                parameters.Add("@consumerstatus", ToDbString(installationDetails.ConsumerStatus));

                parameters.Add("@conload", ToDbString(installationDetails.CONLOAD));
                parameters.Add("@sanload", ToDbString(installationDetails.SANLOAD));

                parameters.Add("@dtccode", ToDbString(installationDetails.DTCCODE));
                parameters.Add("@xikvacode", ToDbString(installationDetails.XIKVACODE));
                parameters.Add("@substationcode", ToDbString(installationDetails.SUBSTATIONCODE));

                parameters.Add("@kworhp", ToDbString(installationDetails.KWORHP));
                parameters.Add("@phase", ToDbString(installationDetails.PHASE));

                parameters.Add("@meterno", ToDbString(installationDetails.METERNO));
                parameters.Add("@metermake", ToDbString(installationDetails.METERMAKE));
                parameters.Add("@mtrstatus", ToDbString(installationDetails.MTRSTATUS));

                /* DATE STORED AS STRING */
                parameters.Add("@installation_date", ToDbString(installationDetails.INSTALLATION_DATE));

                parameters.Add("@metering_voltage", ToDbString(installationDetails.METERING_VOLTAGE));
                parameters.Add("@supply_voltage", ToDbString(installationDetails.SUPPLY_VOLTAGE));

                parameters.Add("@contractdemand", ToDbString(installationDetails.CONTRACTDEMAND));
                parameters.Add("@mf", ToDbString(installationDetails.MF));

                parameters.Add("@transactionid", ToDbString(newTransactionId));
                parameters.Add("@issmartmeter", ToDbString(installationDetails.isSmartMeter));

                parameters.Add("@createddate", DateTime.Now);
                parameters.Add("@createdby", ToDbString(userID));
                parameters.Add("@updatedate", DBNull.Value);
                parameters.Add("@updateby", DBNull.Value);

                /* Status columns */
                parameters.Add("@status", "RECEIVED");
                parameters.Add("@statusremarks", DBNull.Value);
                parameters.Add("@sync1", "RECEIVED");
                parameters.Add("@sync1remarks", DBNull.Value);
                parameters.Add("@sync2", "RECEIVED");
                parameters.Add("@sync2remarks", DBNull.Value);
                parameters.Add("@sync3", "RECEIVED");
                parameters.Add("@sync3remarks", DBNull.Value);

                parameters.Add("@last12MonthAvgConsumption", ToDbString(installationDetails.last12MonthAvgConsumption));
                parameters.Add("@lastFyAvgConsumption", ToDbString(installationDetails.lastFyAvgConsumption));
                parameters.Add("@lastYrSameMonthConsumption", ToDbString(installationDetails.lastYrSameMonthConsumption));


                using (var dataLibrary = base.GetDataLibraryInstance())
                {
                    rowsInserted = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }
            }
            // Return new TransactionID if insert succeeded, else row count as string
            return rowsInserted > 0 ? newTransactionId : rowsInserted.ToString();
        }

        private object ToDbString(object value)
        {
            return value == null ? DBNull.Value : value.ToString();
        }
        public DataTable GetInitialMasterRJMeterNo(string mtrno, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = $@"SELECT 
                                officeid,
                                consumerno,
                                kno,
                                connectiontype,
                                meterno,
                                metermake,
                                meterinstallationtype,
                                oldmeterstatus,
                                to_char(installationdate, 'DD-MM-YYYY') AS installationdate,  
                                oldmeterno,
                                oldmtrmake,
                                oldmf,
                                newctrn,
                                newctrd,
                                oldmetercurrentkwh,
                                oldmetercurrentkvah,
                                oldmetercurrentkva,
                                newmetercurrentkwh,
                                newmetercurrentkvah,
                                newmetercurrentkva,
                                tenderno,
                                oldmtrexkwh,
                                oldmtrexkvah,
                                oldmtrexkva,
                                newmtrexkwh,
                                newmtrexkvah,
                                newmtrexkva,
                                amispname,
                                oldmetertod1,
                                oldmetertod2,
                                oldmetertod3,
                                newmetertod1,
                                newmetertod2,
                                newmetertod3,
                                tokanno
                            FROM 
                                initialmasterrj
                            WHERE 
                                meterno = @MeterNO 
                            LIMIT 1;";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNO", mtrno);
            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return dataTable;
        }

        public string UpdateInitialMasterWithAssetRJ(InitialMasterSync_RJ installationDetails, int tenantID, int userID)
        {
            int identity = -1;

            try
            {
                // ---------------------------
                // Build SQL query
                // ---------------------------
                string sqlQuery = @"UPDATE public.meterinstallation 
                            SET snctndload   = @snctndload, 
                                trffctgry    = @trffctgry, 
                                consumername = @consumername, 
                                consumno     = @accountid, 
                                mf           = @mf 
                            WHERE mtrno = @mtrno ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@snctndload", installationDetails.SANLOAD);

                //bool isPrepaid = installationDetails.PrepaidPostpaidflag.Equals("1");
                //parameters.Add<bool>("@isprepaid", isPrepaid);
                //parameters.Add("@rechgamt", installationDetails.PrepaidOpeningbalance);
                parameters.Add("@trffctgry", installationDetails.TariffCode);
                parameters.Add("@consumername", installationDetails.Name);
                parameters.Add("@accountid", installationDetails.KNO);

                // ---------------------------
                // Validate NetMeterflag
                // ---------------------------
                //if (installationDetails.NetMeterflag == null)
                //{
                //    throw new ArgumentNullException(nameof(installationDetails.NetMeterflag),
                //                                    "NetMeterflag cannot be null.");
                //}

                //string meteringMode = installationDetails.NetMeterflag switch
                //{
                //    "N" => "Fwd",
                //    "Y" => "Net",
                //    "B" => "NetBill",
                //    _ => null
                //};

                //parameters.Add("@meteringmode", meteringMode);
                parameters.Add("@mf", installationDetails.MF);
                parameters.Add("@mtrno", installationDetails.METERNO);

                // ---------------------------
                // Execute update
                // ---------------------------
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }

                // ---------------------------
                // Post-update logic
                // ---------------------------
                if (identity > -1)
                {
                    //try
                    //{
                    //    // Update Asset if meter belongs to NSC
                    //    string source = SourceNSCMeterNumberExists(installationDetails.MeterSrno);
                    //    if (source == "NSC")
                    //    {
                    //        ModifyConsumerNoAsset(installationDetails);
                    //    }
                    //}
                    //catch (Exception assetEx)
                    //{
                    //    // Log asset update failure but don’t stop flow
                    //    // logger.LogError(assetEx, "Error while updating Asset system for MeterNo: {0}", installationDetails.MeterSrno);
                    //}

                    // Update sync status after main update
                    UpdateInitialMasterSyncStatusWithOtherSystemRJ(
                        installationDetails.KNO.ToString(),
                        userID,
                        "ASSET",
                        ""
                    );
                }
            }
            catch (ArgumentNullException argEx)
            {
                return $"Validation Error: {argEx.Message}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }

            return identity.ToString();
        }


        public void UpdateInitialMasterSyncStatusWithOtherSystemRJ(string accountId, int userID, string status, string response)
        {
            String sqlQuery;
            ParameterCollection parameters = new ParameterCollection();
            try
            {
                if (status.Equals("SPM", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersyncrj SET updatedate = @updatedate, updateby = @updateby, status = @update, statusremarks = @response WHERE kno = @accountId ";
                    parameters.Add("@response", response);
                    parameters.Add("@update", response == "200" ? "UPDATED" : "RECEIVED");
                }
                else if (status.Equals("SPM-AC", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersyncrj SET updatedate = @updatedate, updateby = @updateby, sync3 = @update, sync3remarks = @response WHERE kno = @accountId ";
                    parameters.Add("@response", response);
                    parameters.Add("@update", response == "200" ? "UPDATED" : "RECEIVED");
                }
                else if (status.Equals("ASSET", StringComparison.OrdinalIgnoreCase))
                {

                    sqlQuery = $@"UPDATE initialmastersyncrj SET updatedate = @updatedate, updateby = @updateby, sync1 = 'UPDATED', sync1remarks = 'ASSET' WHERE kno = @accountId ";
                }
                else if (status.Equals("CONSUMER", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersyncrj SET updatedate = @updatedate, updateby = @updateby, sync2 = 'UPDATED', sync2remarks = 'CONSUMER' WHERE kno = @accountId ";
                }
                else
                {
                    sqlQuery = $@"UPDATE initialmastersyncrj SET updatedate = @updatedate, updateby = @updateby, status = 'UPDATED' WHERE kno = @accountId ";
                }

                //parameters.Add("@accountId", accountId.ToLower());
                parameters.Add("@accountId", Convert.ToInt64(accountId));
                parameters.Add<DateTime>("@updatedate", DateTime.Now);
                parameters.Add("@updateby", userID);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
                return;
            }
            catch (Exception ex)
            {
                // Update remarks to indicate failure
                try
                {
                    if (status.Equals("SPM", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersyncrj SET statusremarks = 'SPM:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE kno = @accountId";
                    }
                    else if (status.Equals("ASSET", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersyncrj SET sync1 = 'ASSET:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE kno = @accountId";
                    }
                    else if (status.Equals("CONSUMER", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersyncrj SET sync2 = 'CONSUMER:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE kno = @accountId";
                    }
                    else
                    {
                        sqlQuery = @"UPDATE initialmastersyncrj SET statusremarks = 'Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE kno = @accountId";
                    }
                    //sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    ParameterCollection errorParameters = new ParameterCollection();
                    errorParameters.Add("@error", ex.Message); // Error message
                    //errorParameters.Add("@accountId", accountId.ToLower());
                    errorParameters.Add("@accountId", Convert.ToInt64(accountId));
                    errorParameters.Add<DateTime>("@updatedate", DateTime.Now);
                    errorParameters.Add("@updateby", userID);

                    // Execute error update query
                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        dataLibrary.SQLExecuteNonQuery(sqlQuery, errorParameters, true);
                    }
                }
                catch (Exception)
                {
                    // Log inner exception (optional)
                    // Log(innerEx);
                }
            }
        }

        #region Created Or Developed For Consumer Bulk Insertion,Updation And GetData By MeterNo and KNo
        public DataTable GetInitialmasterSyncRJList(string searchText)
        {
            DataTable gatewayList = null;
            try
            {
                string query = @"SELECT * FROM get_initial_master_sync_rj_details(@p_input_text::text)";
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@p_input_text", searchText ?? "");
                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    gatewayList = dataLibrary.SQLGetDataTable(query, parameters);
                }
                return gatewayList;
            }
            catch (Exception ex)
            {
                throw (ex);
            }
        }
        public BulkUpdateResponse BulkInsertConsumerDetails(IFormFile file)
        {
            int success = 0, failure = 0;
            List<BulkResultRow> resultRows = new();
            List<InitialMasterSync_RJUpdate> consumerEntity = new List<InitialMasterSync_RJUpdate>();

            using var stream = file.OpenReadStream();
            var rows = ReadExcel(stream);
            // Skip header
            var headers = rows[0];
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                // ? Skip empty rows
                if (row == null || row.All(string.IsNullOrWhiteSpace))
                    continue;

                // ? Skip duplicate header row
                if (row.Count > 0 && row[0].Trim().ToLower() == headers[0].Trim().ToLower())
                    continue;
                var data = new Dictionary<string, string>();
                for (int j = 0; j < headers.Count; j++)
                {
                    string header = headers[j];
                    string value = j < row.Count ? row[j] : "";

                    data[header] = value;
                }
                try
                {
                    DateTime? installation_date = null;
                    var rawDate = data.ContainsKey("installation_date") ? data["installation_date"] : "";
                    if (!string.IsNullOrWhiteSpace(rawDate))
                    {
                        if (double.TryParse(rawDate, out double oaDate))
                        {
                            installation_date = DateTime.FromOADate(oaDate);
                        }
                        else if (DateTime.TryParse(rawDate, out DateTime parsedDate))
                        {
                            installation_date = parsedDate;
                        }
                        else
                        {
                            throw new Exception("Invalid installation_date format");
                        }
                    }
                    #region Add Entity
                    var entity = new InitialMasterSync_RJUpdate
                    {
                        SDOCODE = data.ContainsKey("sdocode") ? data["sdocode"] : "",
                        KNO = data.ContainsKey("kno") ? data["kno"] : "",
                        Name = data.ContainsKey("name") ? data["name"] : "",
                        ACCNO = data.ContainsKey("accno") ? data["accno"] : "",
                        Address = data.ContainsKey("address") ? data["address"] : "",
                        EmailID = data.ContainsKey("emailid") ? data["emailid"] : "",
                        MobileNo = data.ContainsKey("mobileno") ? data["mobileno"] : "",
                        TariffCode = data.ContainsKey("tariffcode") ? data["tariffcode"] : "",
                        Connection_Category = data.ContainsKey("connection_category") ? data["connection_category"] : "",
                        ConsumerStatus = data.ContainsKey("consumerstatus") ? data["consumerstatus"] : "",
                        CONLOAD = Convert.ToDecimal(data.ContainsKey("conload") ? data["conload"] : ""),
                        SANLOAD = Convert.ToDecimal(data.ContainsKey("sanload") ? data["sanload"] : ""),
                        DTCCODE = data.ContainsKey("dtccode") ? data["dtccode"] : "",
                        XIKVACODE = data.ContainsKey("xikvacode") ? data["xikvacode"] : "",
                        SUBSTATIONCODE = data.ContainsKey("substationcode") ? data["substationcode"] : "",
                        KWORHP = data.ContainsKey("kworhp") ? data["kworhp"] : "",
                        PHASE = data.ContainsKey("phase") ? data["phase"] : "",
                        METERNO = data.ContainsKey("meterno") ? data["meterno"] : "",
                        METERMAKE = data.ContainsKey("metermake") ? data["metermake"] : "",
                        MTRSTATUS = data.ContainsKey("mtrstatus") ? data["mtrstatus"] : "",
                        INSTALLATION_DATE = Convert.ToString(installation_date),
                        METERING_VOLTAGE = Convert.ToDecimal(data.ContainsKey("metering_voltage") ? data["metering_voltage"] : "0"),
                        SUPPLY_VOLTAGE = data.ContainsKey("supply_voltage") ? data["supply_voltage"] : "",
                        CONTRACTDEMAND = Convert.ToDecimal(data.ContainsKey("contractdemand") ? data["contractdemand"] : ""),
                        MF = Convert.ToSingle(data.ContainsKey("mf") ? data["mf"] : ""),
                        TransactionID = data.ContainsKey("transactionid") ? data["transactionid"] : "",
                        isSmartMeter = data.ContainsKey("issmartmeter") ? data["issmartmeter"] : "",
                        UpdateBy = data.ContainsKey("updateby") ? data["updateby"] : "",
                        Status = data.ContainsKey("status") ? data["status"] : "",
                        StatusRemarks = data.ContainsKey("statusremarks") ? data["statusremarks"] : "",
                        Sync1 = data.ContainsKey("sync1") ? data["sync1"] : "",
                        Sync1Remarks = data.ContainsKey("sync1remarks") ? data["sync1remarks"] : "",
                        Sync2 = data.ContainsKey("sync2") ? data["sync2"] : "",
                        Sync2Remarks = data.ContainsKey("sync2remarks") ? data["sync2remarks"] : "",
                        Sync3 = data.ContainsKey("sync3") ? data["sync3"] : "",
                        Sync3Remarks = data.ContainsKey("sync3remarks") ? data["sync3remarks"] : "",
                        last12MonthAvgConsumption = Convert.ToDecimal(data.ContainsKey("last12monthavgconsumption") ? data["last12monthavgconsumption"] : "0"),
                        lastFyAvgConsumption = Convert.ToDecimal(data.ContainsKey("lastfyavgconsumption") ? data["lastfyavgconsumption"] : "0"),
                        lastYrSameMonthConsumption = Convert.ToDecimal(data.ContainsKey("lastyrssamemonthconsumption") ? data["lastyrssamemonthconsumption"] : "0")
                    };
                    consumerEntity.Add(entity);
                    #endregion
                }

                catch (Exception ex)
                {
                    failure++;
                }
            }
            //  BULK INSERT CALL
            List<BulkUpdateResponse> responseList = null;
            if (consumerEntity.Count > 0)
            {
                responseList = new List<BulkUpdateResponse>();
                responseList = BulkInsertConsumers(consumerEntity);
            }
            return new BulkUpdateResponse
            {
                TotalRecords = responseList[0].SuccessCount + responseList[0].FailureCount + responseList[0].AlreadyExistCount,
                SuccessCount = responseList[0].SuccessCount,
                FailureCount = responseList[0].FailureCount,
                AlreadyExistCount = responseList[0].AlreadyExistCount,
                resultRowList = responseList[0].resultRowList,
                ResultFilePath = GenerateResultExcel(responseList[0].resultRowList)
            };
        }
        public BulkUpdateResponse BulkUpdateConsumerDetails(IFormFile file)
        {
            int success = 0, failure = 0;
            List<BulkResultRow> resultRows = new();
            List<InitialMasterSync_RJUpdate> consumerEntity = new List<InitialMasterSync_RJUpdate>();

            using var stream = file.OpenReadStream();
            var rows = ReadExcel(stream);
            // Skip header
            var headers = rows[0];
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                //  Skip empty rows
                if (row == null || row.All(string.IsNullOrWhiteSpace))
                    continue;

                // Skip duplicate header row
                if (row.Count > 0 && row[0].Trim().ToLower() == headers[0].Trim().ToLower())
                    continue;
                var data = new Dictionary<string, string>();
                for (int j = 0; j < headers.Count; j++)
                {
                    string header = headers[j];
                    string value = j < row.Count ? row[j] : "";
                    data[header] = value;
                }
                try
                {
                    DateTime? installation_date = null;
                    var rawDate = data.ContainsKey("installation_date") ? data["installation_date"] : "";
                    if (!string.IsNullOrWhiteSpace(rawDate))
                    {
                        if (double.TryParse(rawDate, out double oaDate))
                        {
                            installation_date = DateTime.FromOADate(oaDate);
                        }
                        else if (DateTime.TryParse(rawDate, out DateTime parsedDate))
                        {
                            installation_date = parsedDate;
                        }
                        else
                        {
                            throw new Exception("Invalid installation_date format");
                        }
                    }
                    #region Add Entity
                    var entity = new InitialMasterSync_RJUpdate
                    {
                        SDOCODE = data.ContainsKey("sdocode") ? data["sdocode"] : "",
                        KNO = data.ContainsKey("kno") ? data["kno"] : "",
                        Name = data.ContainsKey("name") ? data["name"] : "",
                        ACCNO = data.ContainsKey("accno") ? data["accno"] : "",
                        Address = data.ContainsKey("address") ? data["address"] : "",
                        EmailID = data.ContainsKey("emailid") ? data["emailid"] : "",
                        MobileNo = data.ContainsKey("mobileno") ? data["mobileno"] : "",
                        TariffCode = data.ContainsKey("tariffcode") ? data["tariffcode"] : "",
                        Connection_Category = data.ContainsKey("connection_category") ? data["connection_category"] : "",
                        ConsumerStatus = data.ContainsKey("consumerstatus") ? data["consumerstatus"] : "",
                        CONLOAD = Convert.ToDecimal(data.ContainsKey("conload") ? data["conload"] : ""),
                        SANLOAD = Convert.ToDecimal(data.ContainsKey("sanload") ? data["sanload"] : ""),
                        DTCCODE = data.ContainsKey("dtccode") ? data["dtccode"] : "",
                        XIKVACODE = data.ContainsKey("xikvacode") ? data["xikvacode"] : "",
                        SUBSTATIONCODE = data.ContainsKey("substationcode") ? data["substationcode"] : "",
                        KWORHP = data.ContainsKey("kworhp") ? data["kworhp"] : "",
                        PHASE = data.ContainsKey("phase") ? data["phase"] : "",
                        METERNO = data.ContainsKey("meterno") ? data["meterno"] : "",
                        METERMAKE = data.ContainsKey("metermake") ? data["metermake"] : "",
                        MTRSTATUS = data.ContainsKey("mtrstatus") ? data["mtrstatus"] : "",
                        INSTALLATION_DATE = Convert.ToString(installation_date),
                        METERING_VOLTAGE = Convert.ToDecimal(data.ContainsKey("metering_voltage") ? data["metering_voltage"] : "0"),
                        SUPPLY_VOLTAGE = data.ContainsKey("supply_voltage") ? data["supply_voltage"] : "",
                        CONTRACTDEMAND = Convert.ToDecimal(data.ContainsKey("contractdemand") ? data["contractdemand"] : ""),
                        MF = Convert.ToSingle(data.ContainsKey("mf") ? data["mf"] : ""),
                        TransactionID = data.ContainsKey("transactionid") ? data["transactionid"] : "",
                        isSmartMeter = data.ContainsKey("issmartmeter") ? data["issmartmeter"] : "",
                        CreatedBy = data.ContainsKey("createdby") ? data["createdby"] : "",
                        UpdateDate = data.ContainsKey("updatedate") ? data["updatedate"] : "",
                        UpdateBy = data.ContainsKey("updateby") ? data["updateby"] : "",
                        Status = data.ContainsKey("status") ? data["status"] : "",
                        StatusRemarks = data.ContainsKey("statusremarks") ? data["statusremarks"] : "",
                        Sync1 = data.ContainsKey("sync1") ? data["sync1"] : "",
                        Sync1Remarks = data.ContainsKey("sync1remarks") ? data["sync1remarks"] : "",
                        Sync2 = data.ContainsKey("sync2") ? data["sync2"] : "",
                        Sync2Remarks = data.ContainsKey("sync2remarks") ? data["sync2remarks"] : "",
                        Sync3 = data.ContainsKey("sync3") ? data["sync3"] : "",
                        Sync3Remarks = data.ContainsKey("sync3remarks") ? data["sync3remarks"] : "",
                        last12MonthAvgConsumption = Convert.ToDecimal(data.ContainsKey("last12monthavgconsumption") ? data["last12monthavgconsumption"] : "0"),
                        lastFyAvgConsumption = Convert.ToDecimal(data.ContainsKey("lastfyavgconsumption") ? data["lastfyavgconsumption"] : "0"),
                        lastYrSameMonthConsumption = Convert.ToDecimal(data.ContainsKey("lastyrssamemonthconsumption") ? data["lastyrssamemonthconsumption"] : "0")
                    };
                    consumerEntity.Add(entity);
                    #endregion
                }
                catch (Exception ex)
                {
                    failure++;
                }
            }
            //  BULK UPDATE CALL
            List<BulkUpdateResponse> responseList = null;
            if (consumerEntity.Count > 0)
            {
                responseList = new List<BulkUpdateResponse>();
                responseList = BulkUpdateConsumers(consumerEntity);
            }
            return new BulkUpdateResponse
            {
                TotalRecords = responseList[0].SuccessCount + responseList[0].FailureCount,
                SuccessCount = responseList[0].SuccessCount,
                FailureCount = responseList[0].FailureCount,
                AlreadyExistCount = responseList[0].AlreadyExistCount,
                resultRowList = responseList[0].resultRowList,
                ResultFilePath = GenerateResultExcel(responseList[0].resultRowList)
            };
        }
        public List<List<string>> ReadExcel(Stream stream)
        {
            var result = new List<List<string>>();

            using (Package package = Package.Open(stream, FileMode.Open, FileAccess.Read))
            {
                var sharedStrings = new List<string>();
                var sharedUri = new Uri("/xl/sharedStrings.xml", UriKind.Relative);

                if (package.PartExists(sharedUri))
                {
                    var sharedPart = package.GetPart(sharedUri);
                    var xml = new XmlDocument();
                    xml.Load(sharedPart.GetStream());

                    foreach (XmlNode node in xml.GetElementsByTagName("t"))
                    {
                        sharedStrings.Add(node.InnerText);
                    }
                }

                var sheetUri = new Uri("/xl/worksheets/sheet1.xml", UriKind.Relative);
                var sheetPart = package.GetPart(sheetUri);

                var sheetXml = new XmlDocument();
                sheetXml.Load(sheetPart.GetStream());

                foreach (XmlNode row in sheetXml.GetElementsByTagName("row"))
                {
                    var rowData = new List<string>();

                    foreach (XmlNode cell in row.ChildNodes)
                    {
                        var valueNode = cell["v"];

                        if (valueNode == null)
                        {
                            rowData.Add("");
                            continue;
                        }

                        string value = valueNode.InnerText;

                        if (cell.Attributes["t"] != null && cell.Attributes["t"].Value == "s")
                        {
                            int index = int.Parse(value);
                            value = sharedStrings[index];
                        }

                        rowData.Add(value);
                    }

                    result.Add(rowData);
                }
            }

            return result;
        }
        private string GenerateResultExcel(List<BulkResultRow> rows)
        {
            string fileName = $"BulkInitialMasterSyncRJUpdateResult_{DateTime.Now:yyyyMMddHHmmss}.xls"; // ?? change extension
            string folderPath = "BulkResults";
            string filePath = Path.Combine(folderPath, fileName);

            Directory.CreateDirectory(folderPath);

            using (var writer = new StreamWriter(filePath))
            {
                writer.WriteLine("ConsumerNumber\tStatus\tFailureReason"); // ?? TAB separated
                if (rows != null)
                {
                    var groupedData = rows
                      .GroupBy(x => x.ConsumerNumber)
                      .Select(g => new
                      {
                          ConsumerNumber = g.Key,
                          Status = g.First().Status,
                          FailureReason = string.Join(", ", g.Select(x => x.FailureReason))
                          // ?? comma separated (you can change to \n if needed)
                      });
                    foreach (var row in groupedData)
                    {
                        writer.WriteLine($"{row.ConsumerNumber}\t{row.Status}\t{row.FailureReason}");
                    }
                }
            }
            return filePath;
        }
        private List<BulkUpdateResponse> BulkInsertConsumers(List<InitialMasterSync_RJUpdate> list)
        {
            int success = 0, failure = 0, alreadyexist = 0;
            List<string> invalidConsumerLogs = new List<string>();
            List<BulkUpdateResponse> responseList = new List<BulkUpdateResponse>();
            BulkUpdateResponse response = new BulkUpdateResponse();
            List<BulkResultRow> resultRowList = new();
            BulkResultRow resultRow = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                foreach (var item in list)
                {
                    try
                    {
                        bool isValid = true;
                        List<string> rowErrors = new List<string>();
                        // Check Kno is already exist
                        string knoIsExistQuery = @"SELECT * FROM initialmastersyncrj WHERE LOWER(kno) = '" + item.KNO + "'";
                        ParameterCollection checkParams = new ParameterCollection();
                        checkParams.Add("@kno", item.KNO);
                        int knoIsExist = Convert.ToInt32(dataLibrary.ExecuteScalar(knoIsExistQuery, checkParams));
                        if (knoIsExist > 0)
                        {
                            rowErrors.Add($"KNO: {item.KNO} already exists.");
                            isValid = false;
                            alreadyexist++;
                            response.AlreadyExistCount = alreadyexist;
                            responseList.Add(response);
                            continue;
                        }
                        //  Future validations add here
                        #region Excel Validation
                        resultRow = new BulkResultRow();
                        if (item.METERNO == "" || item.METERNO == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Meter No is required: {item.METERNO}");
                            isValid = false;
                            resultRow.FailureReason = $"Meter No is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter No is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.SDOCODE == "" || item.SDOCODE == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"SDOCODE is required: {item.SDOCODE}");
                            isValid = false;
                            resultRow.FailureReason = $"SDOCODE {item.SDOCODE} is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter No is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.Name == "" || item.Name == null || item.Name.Length > 200)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Name is required.'\n' and Maximum length should be 200 characters. Current Length is ${item.Name.Length}");
                            isValid = false;

                            resultRow.FailureReason = $"Name is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Name is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.ACCNO == "" || item.ACCNO == null || item.ACCNO.Length > 8)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"ACCNO is required.'\n' and Maximum length should be 8 Digits. Current Length is ${item.ACCNO.Length}");
                            isValid = false;

                            resultRow.FailureReason = $"ACCNO is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "ACCNO is required"
                            });
                        }
                        if (item.SANLOAD == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Sanload is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"Sanload is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Sanload is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.PHASE == "" || item.PHASE == null || item.PHASE.Length > 15)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Phase is required.'\n' and Maximum length should be 15. Current Length is ${item.PHASE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Phase is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Phase is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.Address == "" || item.Address == null || item.Address.Length > 400)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Address is required.'\n' and Maximum length should be 400 characters. Current Length is ${item.Address.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Address is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Address is required"
                            });
                        }
                        if (item.EmailID.Length > 50)
                        {
                            rowErrors.Add($"Maximum length should be 50 characters. Current Length is ${item.EmailID.Length}");
                            isValid = false;

                        }
                        // Check if trimming changed value
                        if (item.MobileNo.Contains("TRIM"))
                        {
                            rowErrors.Add($"Invalid Mobile: {item.MobileNo}");
                            isValid = false;
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = $"Invalid Mobile No : {item.MobileNo}"
                            });

                        }
                        if (item.TariffCode == "" || item.TariffCode == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Tariff code is required.'\n' and Maximum length should be 6 characters. Current Length is ${item.TariffCode.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Tariff code is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Tariff code is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.TariffCode.Length > 6)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Maximum length should be 6 characters. Current Length is ${item.TariffCode.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Tariff code is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = $"Maximum length should be 6 characters. Current Length is ${item.TariffCode.Length}"
                            });
                        }
                        if (item.Connection_Category == "" || item.Connection_Category == null || item.Connection_Category.Length > 50)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Connection Category is required.'\n' and Maximum length should be 50 characters. Current Length is ${item.Connection_Category.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Connection Category is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Connection Category is required"
                            });
                        }
                        if (item.ConsumerStatus == "" || item.ConsumerStatus == null || item.ConsumerStatus.Length > 4)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Consumer Status is required.'\n' and Maximum length should be 4 characters. Current Length is ${item.ConsumerStatus.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Consumer Status is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Consumer Status is required"
                            });
                        }
                        if (item.CONLOAD == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"CONLOAD is required.'\n' andValue must be greater than 0.");
                            isValid = false;

                            //resultRow.FailureReason = $"CONLOAD is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "CONLOAD is required"
                            });
                        }
                        if (item.DTCCODE == "" || item.DTCCODE == null || item.DTCCODE.Length <= 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"DTC Code is required.'\n' and Value must be greater than 0. Current Length is ${item.DTCCODE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"DTC Code is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "DTC Code is required"
                            });
                        }
                        if (item.XIKVACODE == "" || item.XIKVACODE == null || item.XIKVACODE.Length <= 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"XIKVA Code is required.'\n' and Value must be greater than 0. Current Length is ${item.XIKVACODE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"XIKVA Code is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "XIKVA Code is required"
                            });
                        }
                        if (item.SUBSTATIONCODE == "" || item.SUBSTATIONCODE == null || item.SUBSTATIONCODE.Length <= 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Substation Code is required.'\n' and Value must be greater than 0. Current Length is ${item.SUBSTATIONCODE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Substation Code is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Substation Code is required"
                            });
                        }
                        if (item.KWORHP == "" || item.KWORHP == null || item.KWORHP.Length > 2)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"KWORHP is required.'\n' and Maximum length should be 2 characters. Current Length is ${item.KWORHP.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"KWORHP is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "KWORHP is required"
                            });
                        }
                        if (item.METERMAKE == "" || item.METERMAKE == null || item.METERMAKE.Length > 10)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Meter Make is required.'\n' and Maximum length should be 10 characters. Current Length is ${item.METERMAKE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Meter Make is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter Make is required"
                            });
                        }
                        if (item.MTRSTATUS == "" || item.MTRSTATUS == null || item.MTRSTATUS.Length > 2)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Meter Status is required.'\n' and Maximum length should be 2 characters. Current Length is ${item.MTRSTATUS.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Meter Status is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter Status is required"
                            });
                        }
                        if (item.INSTALLATION_DATE == "" || item.INSTALLATION_DATE == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Installation Date is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"Installation Date is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Installation Date is required"
                            });
                        }
                        if (item.METERING_VOLTAGE == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Metering Voltage is required.'\n' and Value must be greater than 0.");
                            isValid = false;

                            //resultRow.FailureReason = $"Metering Voltage is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Metering Voltage is required"
                            });
                        }
                        if (item.SUPPLY_VOLTAGE == "" || item.SUPPLY_VOLTAGE == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Supply Voltage is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"Supply Voltage is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Supply Voltage is required"
                            });
                        }
                        if (item.MF == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"MF is required.'\n' and Value must be greater than 0.");
                            isValid = false;

                            //resultRow.FailureReason = $"MF is required and Value must be greater than 0.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "MF is required and Value must be greater than 0."
                            });
                        }
                        if (item.TransactionID == "" || item.TransactionID == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"TransactionID is required.");
                            isValid = false;
                            failure++;
                            //resultRow.FailureReason = $"TransactionID is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "TransactionID is required."
                            });
                        }
                        if (item.isSmartMeter == "" || item.isSmartMeter == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"isSmartMeter is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"isSmartMeter is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "isSmartMeter is required."
                            });
                        }
                        else
                        {
                            resultRow = new BulkResultRow();
                            var value = item.isSmartMeter.Trim().ToUpper();
                            if (value != "YES" && value != "NO")
                            {
                                rowErrors.Add("Only YES or NO allowed.");
                                isValid = false;

                                //resultRow.FailureReason = $"Only YES or NO allowed.";
                                //resultRowList.Add(resultRow);
                                resultRowList.Add(new BulkResultRow
                                {
                                    ConsumerNumber = item.KNO,
                                    Status = "FAILED",
                                    FailureReason = "Only YES or NO allowed."
                                });
                            }
                        }
                        #endregion
                        //  Agar invalid hai ? log + skip
                        if (!isValid)
                        {
                            failure++;
                            invalidConsumerLogs.Add($"KNO: {item.KNO} => {string.Join(", ", rowErrors)}");
                            response.FailureCount = failure;
                            response.resultRowList = resultRowList.ToList();
                            responseList.Add(response);
                            continue;
                        }
                        #region Insert Query
                        string insertQuery = @"INSERT INTO initialmastersyncrj 
                    (kno, sdocode, name,accno,address,emailid,mobileno,tariffcode,connection_category,
                    consumerstatus,conload,sanload,dtccode,xikvacode,substationcode,kworhp,phase,meterno,
                    metermake,mtrstatus,installation_date,metering_voltage,supply_voltage,contractdemand,
                    mf,transactionid,issmartmeter,createdby,updateby,status,statusremarks,sync1,sync1remarks,
                    sync2,sync2remarks,sync3,sync3remarks,last12monthavgconsumption,lastfyavgconsumption,lastyrsamemonthconsumption)
                    VALUES(@kno,@sdocode,@name,@accno,@address,@emailid,@mobileno,@tariffcode,@connection_category,
                    @consumerstatus,@conload,@sanload,@dtccode,@xikvacode,@substationcode,@kworhp,@phase,@meterno,
                    @metermake,@mtrstatus,@installation_date,@metering_voltage,@supply_voltage,@contractdemand,
                    @mf,@transactionid,@issmartmeter,@createdby,@updateby,@status,@statusremarks,
                    @sync1,@sync1remarks,@sync2,@sync2remarks,@sync3,@sync3remarks,@last12monthavgconsumption,
                    @lastfyavgconsumption,@lastyrsamemonthconsumption)";
                        #endregion
                        #region Parameters Collection
                        ParameterCollection insertParams = new ParameterCollection();
                        insertParams.Add("@kno", item.KNO);
                        insertParams.Add("@sdocode", item.SDOCODE);
                        insertParams.Add("@name", item.Name);
                        insertParams.Add("@accno", item.ACCNO);
                        insertParams.Add("@address", item.Address);
                        insertParams.Add("@emailid", item.EmailID);
                        insertParams.Add("@mobileno", item.MobileNo);
                        insertParams.Add("@tariffcode", item.TariffCode);
                        insertParams.Add("@connection_category", item.Connection_Category);
                        insertParams.Add("@consumerstatus", item.ConsumerStatus == "Regular" ? "R" : "");
                        insertParams.Add("@conload", Convert.ToDecimal(item.CONLOAD));
                        insertParams.Add("@sanload", Convert.ToDecimal(item.SANLOAD));
                        insertParams.Add("@dtccode", item.DTCCODE);
                        insertParams.Add("@xikvacode", item.XIKVACODE);
                        insertParams.Add("@substationcode", item.SUBSTATIONCODE);
                        insertParams.Add("@kworhp", item.KWORHP);
                        insertParams.Add("@phase", item.PHASE);
                        insertParams.Add("@meterno", item.METERNO);
                        insertParams.Add("@metermake", item.METERMAKE);
                        insertParams.Add("@mtrstatus", item.MTRSTATUS);
                        insertParams.Add("@installation_date", Convert.ToDateTime(item.INSTALLATION_DATE));
                        insertParams.Add("@metering_voltage", Convert.ToDecimal(item.METERING_VOLTAGE));
                        insertParams.Add("@supply_voltage", item.SUPPLY_VOLTAGE);
                        insertParams.Add("@contractdemand", Convert.ToDecimal(item.CONTRACTDEMAND));
                        insertParams.Add("@mf", Convert.ToSingle(item.MF));
                        insertParams.Add("@transactionid", item.TransactionID);
                        insertParams.Add("@issmartmeter", item.isSmartMeter);
                        insertParams.Add("@createdby", " Excel Upload");
                        insertParams.Add("@updateby", item.UpdateBy);
                        insertParams.Add("@status", item.Status != null ? item.Status : DBNull.Value);
                        insertParams.Add("@statusremarks", item.StatusRemarks != null ? item.StatusRemarks : DBNull.Value);
                        insertParams.Add("@sync1", item.Sync1 != null ? item.Sync1 : DBNull.Value);
                        insertParams.Add("@sync1remarks", item.Sync1Remarks != null ? item.Sync1Remarks : DBNull.Value);
                        insertParams.Add("@sync2", item.Sync2 != null ? item.Sync2 : DBNull.Value);
                        insertParams.Add("@sync2remarks", item.Sync2Remarks != null ? item.Sync2Remarks : DBNull.Value);
                        insertParams.Add("@sync3", item.Sync3 != null ? item.Sync3 : DBNull.Value);
                        insertParams.Add("@sync3remarks", item.Sync3Remarks != null ? item.Sync3Remarks : DBNull.Value);
                        insertParams.Add("@last12monthavgconsumption", Convert.ToDecimal(item.last12MonthAvgConsumption));
                        insertParams.Add("@lastfyavgconsumption", Convert.ToDecimal(item.lastFyAvgConsumption));
                        insertParams.Add("@lastyrsamemonthconsumption", Convert.ToDecimal(item.lastYrSameMonthConsumption));
                        #endregion
                        dataLibrary.SQLExecuteNonQuery(insertQuery, insertParams);
                        success++;
                        response.SuccessCount = success;
                        responseList.Add(response);
                    }
                    catch (Exception ex)
                    {
                        throw (ex);
                    }
                }
                //  Create TXT file if any invalid details found
                if (invalidConsumerLogs.Count > 0)
                {
                    string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
                    Directory.CreateDirectory(folderPath);
                    string filePath = Path.Combine(folderPath, $"InvalidMobile_{DateTime.Now:yyyyMMddHHmmss}.txt");
                    File.WriteAllLines(filePath, invalidConsumerLogs);
                    // ?? Return this path to API response for download
                }
            }
            return responseList;
        }
        private List<BulkUpdateResponse> BulkUpdateConsumers(List<InitialMasterSync_RJUpdate> list)
        {
            int success = 0, failure = 0, notInserted = 0;
            List<string> invalidConsumerLogs = new List<string>();
            List<BulkUpdateResponse> responseList = new List<BulkUpdateResponse>();
            BulkUpdateResponse response = new BulkUpdateResponse();
            List<BulkResultRow> resultRowList = new();
            BulkResultRow resultRow = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                foreach (var item in list)
                {
                    try
                    {
                        bool isValid = true;
                        List<string> rowErrors = new List<string>();
                        // Check Kno is already exist
                        string knoIsExistQuery = @"SELECT * FROM initialmastersyncrj WHERE LOWER(kno) = '" + item.KNO + "'";
                        ParameterCollection checkParams = new ParameterCollection();
                        resultRow = new BulkResultRow();
                        checkParams.Add("@kno", item.KNO);
                        int knoIsExist = Convert.ToInt32(dataLibrary.ExecuteScalar(knoIsExistQuery, checkParams));
                        if (knoIsExist == 0)
                        {
                            resultRow = new BulkResultRow();
                            isValid = false;
                            resultRow.FailureReason = $"KNO is Not Available.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = " " + item.KNO + " is not available in initial master syncrj table."
                            });
                        }
                        //  Future validations add here
                        #region Excel Validation

                        if (item.METERNO == "" || item.METERNO == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Meter No is required: {item.METERNO}");
                            isValid = false;
                            resultRow.FailureReason = $"Meter No is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter No is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.SDOCODE == "" || item.SDOCODE == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"SDOCODE is required: {item.SDOCODE}");
                            isValid = false;
                            resultRow.FailureReason = $"SDOCODE {item.SDOCODE} is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter No is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.Name == "" || item.Name == null || item.Name.Length > 200)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Name is required.'\n' and Maximum length should be 200 characters. Current Length is ${item.Name.Length}");
                            isValid = false;

                            resultRow.FailureReason = $"Name is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Name is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.ACCNO == "" || item.ACCNO == null || item.ACCNO.Length > 8)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"ACCNO is required.'\n' and Maximum length should be 8 Digits. Current Length is ${item.ACCNO.Length}");
                            isValid = false;

                            resultRow.FailureReason = $"ACCNO is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "ACCNO is required"
                            });
                        }
                        if (item.SANLOAD == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Sanload is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"Sanload is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Sanload is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.PHASE == "" || item.PHASE == null || item.PHASE.Length > 15)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Phase is required.'\n' and Maximum length should be 15. Current Length is ${item.PHASE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Phase is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Phase is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.Address == "" || item.Address == null || item.Address.Length > 400)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Address is required.'\n' and Maximum length should be 400 characters. Current Length is ${item.Address.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Address is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Address is required"
                            });
                        }
                        if (item.EmailID.Length > 50)
                        {
                            rowErrors.Add($"Maximum length should be 50 characters. Current Length is ${item.EmailID.Length}");
                            isValid = false;

                        }
                        // Check if trimming changed value
                        if (item.MobileNo.Contains("TRIM"))
                        {
                            rowErrors.Add($"Invalid Mobile: {item.MobileNo}");
                            isValid = false;
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = $"Invalid Mobile No : {item.MobileNo}"
                            });

                        }
                        if (item.TariffCode == "" || item.TariffCode == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Tariff code is required.'\n' and Maximum length should be 6 characters. Current Length is {item.TariffCode.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Tariff code is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Tariff code is required"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.TariffCode.Length > 6)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Tariff Code maximum length should be 6 characters. Current Length is ${item.TariffCode.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Tariff code is required.";
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = $"Tariff Code maximum length should be 6 characters. Current Length is ${item.TariffCode.Length}"
                            });
                            //resultRowList.Add(resultRow);
                        }
                        if (item.Connection_Category == "" || item.Connection_Category == null || item.Connection_Category.Length > 50)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Connection Category is required.'\n' and Maximum length should be 50 characters. Current Length is ${item.Connection_Category.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Connection Category is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Connection Category is required"
                            });
                        }
                        if (item.ConsumerStatus == "" || item.ConsumerStatus == null || item.ConsumerStatus.Length > 4)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Consumer Status is required.'\n' and Maximum length should be 4 characters. Current Length is ${item.ConsumerStatus.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Consumer Status is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Consumer Status is required"
                            });
                        }
                        if (item.CONLOAD == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"CONLOAD is required.'\n' andValue must be greater than 0.");
                            isValid = false;

                            //resultRow.FailureReason = $"CONLOAD is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "CONLOAD is required"
                            });
                        }
                        if (item.DTCCODE == "" || item.DTCCODE == null || item.DTCCODE.Length <= 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"DTC Code is required.'\n' and Value must be greater than 0. Current Length is ${item.DTCCODE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"DTC Code is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "DTC Code is required"
                            });
                        }
                        if (item.XIKVACODE == "" || item.XIKVACODE == null || item.XIKVACODE.Length <= 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"XIKVA Code is required.'\n' and Value must be greater than 0. Current Length is ${item.XIKVACODE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"XIKVA Code is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "XIKVA Code is required"
                            });
                        }
                        if (item.SUBSTATIONCODE == "" || item.SUBSTATIONCODE == null || item.SUBSTATIONCODE.Length <= 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Substation Code is required.'\n' and Value must be greater than 0. Current Length is ${item.SUBSTATIONCODE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Substation Code is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Substation Code is required"
                            });
                        }
                        if (item.KWORHP == "" || item.KWORHP == null || item.KWORHP.Length > 2)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"KWORHP is required.'\n' and Maximum length should be 2 characters. Current Length is ${item.KWORHP.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"KWORHP is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "KWORHP is required"
                            });
                        }
                        if (item.METERMAKE == "" || item.METERMAKE == null || item.METERMAKE.Length > 10)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Meter Make is required.'\n' and Maximum length should be 10 characters. Current Length is ${item.METERMAKE.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Meter Make is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter Make is required"
                            });
                        }
                        if (item.MTRSTATUS == "" || item.MTRSTATUS == null || item.MTRSTATUS.Length > 2)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Meter Status is required.'\n' and Maximum length should be 2 characters. Current Length is ${item.MTRSTATUS.Length}");
                            isValid = false;

                            //resultRow.FailureReason = $"Meter Status is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Meter Status is required"
                            });
                        }
                        if (item.INSTALLATION_DATE == "" || item.INSTALLATION_DATE == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Installation Date is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"Installation Date is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Installation Date is required"
                            });
                        }
                        if (item.METERING_VOLTAGE == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Metering Voltage is required.'\n' and Value must be greater than 0.");
                            isValid = false;

                            //resultRow.FailureReason = $"Metering Voltage is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Metering Voltage is required"
                            });
                        }
                        if (item.SUPPLY_VOLTAGE == "" || item.SUPPLY_VOLTAGE == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"Supply Voltage is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"Supply Voltage is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "Supply Voltage is required"
                            });
                        }
                        if (item.MF == 0)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"MF is required.'\n' and Value must be greater than 0.");
                            isValid = false;

                            //resultRow.FailureReason = $"MF is required and Value must be greater than 0.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "MF is required and Value must be greater than 0."
                            });
                        }
                        if (item.TransactionID == "" || item.TransactionID == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"TransactionID is required.");
                            isValid = false;
                            failure++;
                            //resultRow.FailureReason = $"TransactionID is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "TransactionID is required."
                            });
                        }
                        if (item.isSmartMeter == "" || item.isSmartMeter == null)
                        {
                            resultRow = new BulkResultRow();
                            rowErrors.Add($"isSmartMeter is required.");
                            isValid = false;

                            //resultRow.FailureReason = $"isSmartMeter is required.";
                            //resultRowList.Add(resultRow);
                            resultRowList.Add(new BulkResultRow
                            {
                                ConsumerNumber = item.KNO,
                                Status = "FAILED",
                                FailureReason = "isSmartMeter is required."
                            });
                        }
                        else
                        {
                            resultRow = new BulkResultRow();
                            var value = item.isSmartMeter.Trim().ToUpper();
                            if (value != "YES" && value != "NO")
                            {
                                rowErrors.Add("Only YES or NO allowed.");
                                isValid = false;

                                //resultRow.FailureReason = $"Only YES or NO allowed.";
                                //resultRowList.Add(resultRow);
                                resultRowList.Add(new BulkResultRow
                                {
                                    ConsumerNumber = item.KNO,
                                    Status = "FAILED",
                                    FailureReason = "Only YES or NO allowed."
                                });
                            }
                        }
                        #endregion
                        // ? Agar invalid hai ? log + skip
                        if (!isValid)
                        {
                            failure++;
                            notInserted++;
                            invalidConsumerLogs.Add($"KNO: {item.KNO} => {string.Join(", ", rowErrors)}");
                            response.FailureCount = failure;
                            response.NotInsertedCount = notInserted;
                            response.resultRowList = resultRowList.ToList();
                            responseList.Add(response);
                            continue;
                        }
                        #region Update Query
                        string updateQuery = @"UPDATE initialmastersyncrj
                        SET 
                        sdocode = @sdocode,
                        name = @name,
                        accno = @accno,
                        address = @address,
                        emailid = @emailid,
                        mobileno = @mobileno,
                        tariffcode = @tariffcode,
                        connection_category = @connection_category,
                        consumerstatus = @consumerstatus,
                        conload = @conload,
                        sanload = @sanload,
                        dtccode = @dtccode,
                        xikvacode = @xikvacode,
                        substationcode = @substationcode,
                        kworhp = @kworhp,
                        phase = @phase,
                        meterno = @meterno,
                        metermake = @metermake,
                        mtrstatus = @mtrstatus,
                        installation_date = @installation_date,
                        metering_voltage = @metering_voltage,
                        supply_voltage = @supply_voltage,
                        contractdemand = @contractdemand,
                        mf = @mf,
                        transactionid = @transactionid,
                        issmartmeter = @issmartmeter,
                        createdby = @createdby,
                        updateby = @updateby,
                        status = @status,
                        statusremarks = @statusremarks,
                        sync1 = @sync1,
                        sync1remarks = @sync1remarks,
                        sync2 = @sync2,
                        sync2remarks = @sync2remarks,
                        sync3 = @sync3,
                        sync3remarks = @sync3remarks,
                        last12monthavgconsumption = @last12monthavgconsumption,
                        lastfyavgconsumption = @lastfyavgconsumption,
                        lastyrsamemonthconsumption = @lastyrsamemonthconsumption
                        WHERE kno = @kno;";
                        #endregion
                        #region Parameters Collection
                        ParameterCollection updateParams = new ParameterCollection();
                        updateParams.Add("@kno", item.KNO);
                        updateParams.Add("@sdocode", item.SDOCODE);
                        updateParams.Add("@name", item.Name);
                        updateParams.Add("@accno", item.ACCNO);
                        updateParams.Add("@address", item.Address);
                        updateParams.Add("@emailid", item.EmailID);
                        updateParams.Add("@mobileno", item.MobileNo);
                        updateParams.Add("@tariffcode", item.TariffCode);
                        updateParams.Add("@connection_category", item.Connection_Category);
                        updateParams.Add("@consumerstatus", item.ConsumerStatus == "Regular" ? "R" : "");
                        updateParams.Add("@conload", Convert.ToDecimal(item.CONLOAD));
                        updateParams.Add("@sanload", Convert.ToDecimal(item.SANLOAD));
                        updateParams.Add("@dtccode", item.DTCCODE);
                        updateParams.Add("@xikvacode", Convert.ToDecimal(item.XIKVACODE));
                        updateParams.Add("@substationcode", item.SUBSTATIONCODE);
                        updateParams.Add("@kworhp", item.KWORHP);
                        updateParams.Add("@phase", item.PHASE);
                        updateParams.Add("@meterno", item.METERNO);
                        updateParams.Add("@metermake", item.METERMAKE);
                        updateParams.Add("@mtrstatus", item.MTRSTATUS);
                        updateParams.Add("@installation_date", Convert.ToDateTime(item.INSTALLATION_DATE));
                        updateParams.Add("@metering_voltage", Convert.ToDecimal(item.METERING_VOLTAGE));
                        updateParams.Add("@supply_voltage", item.SUPPLY_VOLTAGE);
                        updateParams.Add("@contractdemand", Convert.ToDecimal(item.CONTRACTDEMAND));
                        updateParams.Add("@mf", Convert.ToSingle(item.MF));
                        updateParams.Add("@transactionid", item.TransactionID);
                        updateParams.Add("@issmartmeter", item.isSmartMeter);
                        updateParams.Add("@createdby", " Excel Upload");
                        updateParams.Add("@updateby", item.UpdateBy != null ? item.UpdateBy : DBNull.Value);
                        updateParams.Add("@status", item.Status != null ? item.Status : DBNull.Value);
                        updateParams.Add("@statusremarks", item.StatusRemarks != null ? item.StatusRemarks : DBNull.Value);
                        updateParams.Add("@sync1", item.Sync1 != null ? item.Sync1 : DBNull.Value);
                        updateParams.Add("@sync1remarks", item.Sync1Remarks != null ? item.Sync1Remarks : DBNull.Value);
                        updateParams.Add("@sync2", item.Sync2 != null ? item.Sync2 : DBNull.Value);
                        updateParams.Add("@sync2remarks", item.Sync2Remarks != null ? item.Sync2Remarks : DBNull.Value);
                        updateParams.Add("@sync3", item.Sync3 != null ? item.Sync3 : DBNull.Value);
                        updateParams.Add("@sync3remarks", item.Sync3Remarks != null ? item.Sync3Remarks : DBNull.Value);
                        updateParams.Add("@last12monthavgconsumption", Convert.ToDecimal(item.last12MonthAvgConsumption));
                        updateParams.Add("@lastfyavgconsumption", Convert.ToDecimal(item.lastFyAvgConsumption));
                        updateParams.Add("@lastyrsamemonthconsumption", Convert.ToDecimal(item.lastYrSameMonthConsumption));
                        #endregion
                        dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams);
                        success++;
                        response.SuccessCount = success;
                        responseList.Add(response);
                    }
                    catch (Exception ex)
                    {
                        throw (ex);
                    }
                }
                // ? Create TXT file if any invalid details found
                if (invalidConsumerLogs.Count > 0)
                {
                    string folderPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
                    Directory.CreateDirectory(folderPath);
                    string filePath = Path.Combine(folderPath, $"InvalidMobile_{DateTime.Now:yyyyMMddHHmmss}.txt");
                    File.WriteAllLines(filePath, invalidConsumerLogs);
                    // ?? Return this path to API response for download
                }
            }
            return responseList;
        }
        #endregion

        #endregion RJ

        #region Common
        public async Task<List<dynamic>> GetMcoStatusAsync()
        {
            string query = @"
                   SELECT 
                       CASE 
                           WHEN im.newmetertypecode IN ('1PH-STSM','NSM1-PH','NBSM-1PH') 
                               THEN '1-Phase Meter'
                           WHEN im.newmetertypecode IN ('3PH-STSM','NSM3-PH','NBSM-3PH',
                                                        '3PLTCTSM','3PNMLTSM',
                                                        'HTNBTOUS','HTCTPTSM')
                               THEN '3-Phase Meter'
                           ELSE 'Not Available'
                       END AS phase_type,
                   
                       CASE 
                           WHEN im.newmetertypecode IN ('1PH-STSM','NSM1-PH','NSM3-PH',
                                                        '3PH-STSM','NBSM-1PH','NBSM-3PH')
                               THEN 'WC Meter'
                           WHEN im.newmetertypecode IN ('3PLTCTSM','3PNMLTSM')
                               THEN 'LTCT Meter'
                           WHEN im.newmetertypecode IN ('HTNBTOUS','HTCTPTSM')
                               THEN 'HTCT Meter'
                           ELSE 'Not Available'
                       END AS installation_type,
                   
                       COUNT(im.newmeterserialno) AS mco_sent,
                       COUNT(ims.metersrno) AS mco_received
                   
                   FROM initialmaster im
                   LEFT JOIN initialmastersync ims 
                          ON im.newmeterserialno = ims.metersrno
                   
                   GROUP BY phase_type, installation_type ";

            var parameters = new ParameterCollection(); // No parameters required here

            DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly();

            var resultTable = await dataLibrary.ExecuteReaderAsync(query, parameters);

            List<dynamic> result = new List<dynamic>();

            if (resultTable != null)
            {
                foreach (System.Data.DataRow row in resultTable.Rows)
                {
                    result.Add(new
                    {
                        phase_type = row["phase_type"]?.ToString(),
                        installation_type = row["installation_type"]?.ToString(),
                        mco_sent = Convert.ToInt32(row["mco_sent"]),
                        mco_received = Convert.ToInt32(row["mco_received"])
                    });
                }
            }

            return result;
        }

        //For UPPCL
        public async Task<List<dynamic>> GetMcoStatusAsyncMonthly(DateOnly fromDate, DateOnly toDate)
        {
            string query = @"
        SELECT 
            CASE 
                WHEN im.newmetertypecode IN ('1PH-STSM','NSM1-PH','NBSM-1PH') 
                    THEN '1-Phase Meter'
                WHEN im.newmetertypecode IN ('3PH-STSM','NSM3-PH','NBSM-3PH',
                                             '3PLTCTSM','3PNMLTSM',
                                             'HTNBTOUS','HTCTPTSM')
                    THEN '3-Phase Meter'
                ELSE 'Not Available'
            END AS phase_type,
        
            CASE 
                WHEN im.newmetertypecode IN ('1PH-STSM','NSM1-PH','NSM3-PH',
                                             '3PH-STSM','NBSM-1PH','NBSM-3PH')
                    THEN 'WC Meter'
                WHEN im.newmetertypecode IN ('3PLTCTSM','3PNMLTSM')
                    THEN 'LTCT Meter'
                WHEN im.newmetertypecode IN ('HTNBTOUS','HTCTPTSM')
                    THEN 'HTCT Meter'
                ELSE 'Not Available'
            END AS installation_type,
        
            COUNT(im.newmeterserialno) AS mco_sent,
            COUNT(ims.metersrno) AS mco_received
        
        FROM initialmaster im

        LEFT JOIN initialmastersync ims 
               ON im.newmeterserialno = ims.metersrno
               AND ims.createddate >= :from_date
               AND ims.createddate <  :to_date

        WHERE im.createddate >= :from_date
          AND im.createddate <  :to_date

        GROUP BY 
            CASE 
                WHEN im.newmetertypecode IN ('1PH-STSM','NSM1-PH','NBSM-1PH') 
                    THEN '1-Phase Meter'
                WHEN im.newmetertypecode IN ('3PH-STSM','NSM3-PH','NBSM-3PH',
                                             '3PLTCTSM','3PNMLTSM',
                                             'HTNBTOUS','HTCTPTSM')
                    THEN '3-Phase Meter'
                ELSE 'Not Available'
            END,
            CASE 
                WHEN im.newmetertypecode IN ('1PH-STSM','NSM1-PH','NSM3-PH',
                                             '3PH-STSM','NBSM-1PH','NBSM-3PH')
                    THEN 'WC Meter'
                WHEN im.newmetertypecode IN ('3PLTCTSM','3PNMLTSM')
                    THEN 'LTCT Meter'
                WHEN im.newmetertypecode IN ('HTNBTOUS','HTCTPTSM')
                    THEN 'HTCT Meter'
                ELSE 'Not Available'
            END

        ORDER BY 1, 2";

            var parameters = new ParameterCollection();

            // Convert DateOnly ? DateTime
            DateTime fromDateTime = fromDate.ToDateTime(TimeOnly.MinValue);
            DateTime toDateTime = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue); // exclusive upper bound

            parameters.Add(":from_date", fromDateTime);
            parameters.Add(":to_date", toDateTime);

            DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly();

            var resultTable = await dataLibrary.ExecuteReaderAsync(query, parameters);

            List<dynamic> result = new List<dynamic>();

            if (resultTable != null)
            {
                foreach (System.Data.DataRow row in resultTable.Rows)
                {
                    result.Add(new
                    {
                        phase_type = row["phase_type"]?.ToString(),
                        installation_type = row["installation_type"]?.ToString(),
                        mco_sent = Convert.ToInt32(row["mco_sent"]),
                        mco_received = Convert.ToInt32(row["mco_received"])
                    });
                }
            }

            return result;
        }

        #endregion

        #region UPPCL
        //TODO: Pinpoints postgres error - Server encounter error
        public string Add(InitialMasterSync installationDetails, int tenantID, int userID)
        {
            int identity = -1;
            string newRequestID = null;
            string currentField = "";

            if (installationDetails.RequestId != null)
            {
                newRequestID = GenerateNewRequestId();
            }

            string sqlQuery = @"INSERT INTO public.initialmastersync(
                           requestid, accountid, consumername, address1, address2, address3, postcode, 
                           mobilenumber, whatsappnumber, email, badgenumber, supplytypecode, metersrno, 
                           sanctionedload, loadunit, meterinstalldate, customerentrydate, connectionstatus, 
                           prepaidpostpaidflag, netmeterflag, shuntcapacitorflag, greenenergyflag, powerloomcount, 
                           rateschedule, metertype, metermake, multiplyingfactor, meterstatus, arrears, 
                           prepaidopeningbalance, divisioncode, subdivcode, dtrcode, feedercode, substaioncode, 
                           serviceagreementid, billcycle, edapplicable, lpsc, param1, param2, param3, param4, param5, param6, param7, param8, openAccess,
                           createddate, createdby, status,
                           consumertype, fromdate, todate, offseasonstartdate, offseasonenddate, 
                           offseasonbenifitflag, offseasonviolationcount, offseasonload
                           ) VALUES (
                           @requestid, @accountid, @consumername, @address1, @address2, @address3, @postcode, 
                           @mobilenumber, @whatsappnumber, @email, @badgenumber, @supplytypecode, @metersrno, 
                           @sanctionedload, @loadunit, @meterinstalldate, @customerentrydate, @connectionstatus, 
                           @prepaidpostpaidflag, @netmeterflag, @shuntcapacitorflag, @greenenergyflag, @powerloomcount, 
                           @rateschedule, @metertype, @metermake, @multiplyingfactor, @meterstatus, @arrears, 
                           @prepaidopeningbalance, @divisioncode, @subdivcode, @dtrcode, @feedercode, @substaioncode, 
                           @serviceagreementid, @billcycle, @edapplicable, @lpsc, @param1, @param2, @param3, @param4, @param5, @param6, @param7, @param8, @openAccess,
                           @CreatedDate, @CreatedBy, @status,
                           @consumertype, @fromdate, @todate, @offseasonstartdate, @offseasonenddate, 
                           @offseasonbenifitflag, @offseasonviolationcount, @offseasonload
                           )";

            ParameterCollection parameters = new ParameterCollection();
            try
            {
                currentField = "RequestId";
                parameters.Add("@requestid", string.IsNullOrEmpty(installationDetails.RequestId) ? newRequestID : installationDetails.RequestId);

                currentField = "AccountId";
                parameters.Add("@accountid", installationDetails.AccountId);

                currentField = "ConsumerName";
                parameters.Add("@consumername", installationDetails.ConsumerName);

                currentField = "Address1";
                parameters.Add("@address1", installationDetails.Address1);

                currentField = "Address2";
                parameters.Add("@address2", installationDetails.Address2);

                currentField = "Address3";
                parameters.Add("@address3", installationDetails.Address3);

                currentField = "Postcode";
                parameters.Add("@postcode", installationDetails.Postcode.GetValueOrDefault());

                currentField = "MobileNumber";
                parameters.Add("@mobilenumber", installationDetails.MobileNumber.GetValueOrDefault());

                currentField = "WhatsappNumber";
                parameters.Add("@whatsappnumber", installationDetails.WhatsappNumber.GetValueOrDefault());

                currentField = "Email";
                parameters.Add("@email", installationDetails.Email);

                currentField = "BadgeNumber";
                parameters.Add("@badgenumber", installationDetails.BadgeNumber);

                currentField = "SupplyTypeCode";
                parameters.Add("@supplytypecode", installationDetails.SupplyTypecode);

                currentField = "MeterSrNo";
                parameters.Add("@metersrno", installationDetails.MeterSrno);

                currentField = "SanctionedLoad";
                parameters.Add("@sanctionedload", installationDetails.SanctionedLoad.GetValueOrDefault());

                currentField = "LoadUnit";
                parameters.Add("@loadunit", installationDetails.LoadUnit);

                currentField = "MeterInstallDate";
                parameters.Add("@meterinstalldate", installationDetails.MeterInstalldate.GetValueOrDefault());

                currentField = "CustomerEntryDate";
                parameters.Add("@customerentrydate", installationDetails.CustomerEntrydate.GetValueOrDefault());

                currentField = "ConnectionStatus";
                parameters.Add("@connectionstatus", installationDetails.ConnectionStatus);

                currentField = "PrepaidPostpaidFlag";
                parameters.Add("@prepaidpostpaidflag", installationDetails.PrepaidPostpaidflag);

                currentField = "NetMeterFlag";
                parameters.Add("@netmeterflag", installationDetails.NetMeterflag);

                currentField = "ShuntCapacitorFlag";
                parameters.Add("@shuntcapacitorflag", installationDetails.ShuntCapacitorflag);

                currentField = "GreenEnergyFlag";
                parameters.Add("@greenenergyflag", installationDetails.GreenEnergyflag);

                currentField = "PowerLoomCount";
                parameters.Add("@powerloomcount", installationDetails.PowerLoomcount.GetValueOrDefault());

                currentField = "RateSchedule";
                parameters.Add("@rateschedule", installationDetails.RateSchedule);

                currentField = "MeterType";
                parameters.Add("@metertype", installationDetails.MeterType);

                currentField = "MeterMake";
                parameters.Add("@metermake", installationDetails.MeterMake);

                currentField = "MultiplyingFactor";
                parameters.Add("@multiplyingfactor", installationDetails.MultiplyingFactor.GetValueOrDefault());

                currentField = "MeterStatus";
                parameters.Add("@meterstatus", installationDetails.Meterstatus);

                currentField = "Arrears";
                parameters.Add("@arrears", installationDetails.Arrears.GetValueOrDefault());

                currentField = "PrepaidOpeningBalance";
                parameters.Add("@prepaidopeningbalance", installationDetails.PrepaidOpeningbalance.GetValueOrDefault());

                currentField = "DivisionCode";
                parameters.Add("@divisioncode", installationDetails.DivisionCode);

                currentField = "SubDivCode";
                parameters.Add("@subdivcode", installationDetails.SubDivCode);

                currentField = "DtrCode";
                parameters.Add("@dtrcode", installationDetails.DtrCode);

                currentField = "FeederCode";
                parameters.Add("@feedercode", installationDetails.FeederCode);

                currentField = "SubstationCode";
                parameters.Add("@substaioncode", installationDetails.SubstaionCode);

                currentField = "ServiceAgreementId";
                parameters.Add("@serviceagreementid", installationDetails.ServiceAgreementid);

                currentField = "BillCycle";
                parameters.Add("@billcycle", installationDetails.BillCycle);

                currentField = "EdApplicable";
                parameters.Add("@edapplicable", installationDetails.EdApplicable);

                currentField = "LPSC";
                parameters.Add("@lpsc", installationDetails.LPSC.GetValueOrDefault());

                currentField = "Param1";
                parameters.Add("@param1", installationDetails.Param1);

                currentField = "Param2";
                parameters.Add("@param2", installationDetails.Param2);

                currentField = "Param3";
                parameters.Add("@param3", installationDetails.Param3);

                currentField = "Param4";
                parameters.Add("@param4", installationDetails.Param4);

                currentField = "Param5";
                parameters.Add("@param5", installationDetails.Param5);

                currentField = "Param6";
                parameters.Add("@param6", installationDetails.Param6);

                currentField = "Param7";
                parameters.Add("@param7", installationDetails.Param7);

                currentField = "Param8";
                parameters.Add("@param8", installationDetails.Param8);

                currentField = "openAccess";
                parameters.Add("@openAccess", installationDetails.openAccess);

                currentField = "Status";
                parameters.Add("@status", "RECEIVED");

                currentField = "CreatedDate";
                parameters.Add("@CreatedDate", DateTime.Now);

                currentField = "CreatedBy";
                parameters.Add("@CreatedBy", userID);

                currentField = "ConsumerType";
                parameters.Add("@consumertype", installationDetails.ConsumerType);

                currentField = "FromDate";
                parameters.Add("@fromdate", installationDetails.FromDate.GetValueOrDefault());

                currentField = "ToDate";
                parameters.Add("@todate", installationDetails.ToDate.GetValueOrDefault());

                currentField = "OffSeasonStartDate";
                parameters.Add("@offseasonstartdate", installationDetails.OffSeasonstartDate);

                currentField = "OffSeasonEndDate";
                parameters.Add("@offseasonenddate", installationDetails.OffSeasonendDate);

                currentField = "OffSeasonBenefitFlag";
                parameters.Add("@offseasonbenifitflag", installationDetails.OffSeasonbenifitFlag);

                currentField = "OffSeasonViolationCount";
                parameters.Add("@offseasonviolationcount", installationDetails.OffSeasonviolationCount);

                currentField = "OffSeasonLoad";
                parameters.Add("@offseasonload", installationDetails.OffSeasonload);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    //Akash: This check is already using before calling repository.add-------------------------------------
                    if (SourceNSCMeterNumberExists(installationDetails.MeterSrno) != "NSC")
                    {
                        if (!IsMeterNumberExists(installationDetails.MeterSrno, installationDetails.AccountId, dataLibrary))
                            return "2"; // meter already exists
                    }

                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));

                }
            }
            catch (Exception ex)
            {
                string errorMessage = ex.Message.Length > 40 ? ex.Message.Substring(0, 40) + "..." : ex.Message;
                throw new Exception($"Parameter creation failed at field: {currentField}. Error: {errorMessage}", ex);
            }

            if (identity > 0)
            {
                return "6"; // successful insert
            }

            return identity.ToString();
        }

        public async Task<string> AddAsync(InitialMasterSync installationDetails, int tenantID, int userID)
        {
            int identity = -1;
            string newRequestID = null;
            string currentField = "";

            if (installationDetails.RequestId != null)
            {
                newRequestID = GenerateNewRequestId();
            }

            string sqlQuery = @"INSERT INTO public.initialmastersync(
                           requestid, accountid, consumername, address1, address2, address3, postcode, 
                           mobilenumber, whatsappnumber, email, badgenumber, supplytypecode, metersrno, 
                           sanctionedload, loadunit, meterinstalldate, customerentrydate, connectionstatus, 
                           prepaidpostpaidflag, netmeterflag, shuntcapacitorflag, greenenergyflag, powerloomcount, 
                           rateschedule, metertype, metermake, multiplyingfactor, meterstatus, arrears, 
                           prepaidopeningbalance, divisioncode, subdivcode, dtrcode, feedercode, substaioncode, 
                           serviceagreementid, billcycle, edapplicable, lpsc, param1, param2, param3, param4, param5, param6, param7, param8, openAccess,
                           createddate, createdby, status,
                           consumertype, fromdate, todate, offseasonstartdate, offseasonenddate, 
                           offseasonbenifitflag, offseasonviolationcount, offseasonload
                           ) VALUES (
                           @requestid, @accountid, @consumername, @address1, @address2, @address3, @postcode, 
                           @mobilenumber, @whatsappnumber, @email, @badgenumber, @supplytypecode, @metersrno, 
                           @sanctionedload, @loadunit, @meterinstalldate, @customerentrydate, @connectionstatus, 
                           @prepaidpostpaidflag, @netmeterflag, @shuntcapacitorflag, @greenenergyflag, @powerloomcount, 
                           @rateschedule, @metertype, @metermake, @multiplyingfactor, @meterstatus, @arrears, 
                           @prepaidopeningbalance, @divisioncode, @subdivcode, @dtrcode, @feedercode, @substaioncode, 
                           @serviceagreementid, @billcycle, @edapplicable, @lpsc, @param1, @param2, @param3, @param4, @param5, @param6, @param7, @param8, @openAccess,
                           @CreatedDate, @CreatedBy, @status,
                           @consumertype, @fromdate, @todate, @offseasonstartdate, @offseasonenddate, 
                           @offseasonbenifitflag, @offseasonviolationcount, @offseasonload
                           )";

            ParameterCollection parameters = new ParameterCollection();
            try
            {
                currentField = "RequestId";
                parameters.Add("@requestid", string.IsNullOrEmpty(installationDetails.RequestId) ? newRequestID : installationDetails.RequestId);

                currentField = "AccountId";
                parameters.Add("@accountid", installationDetails.AccountId);

                currentField = "ConsumerName";
                parameters.Add("@consumername", installationDetails.ConsumerName);

                currentField = "Address1";
                parameters.Add("@address1", installationDetails.Address1);

                currentField = "Address2";
                parameters.Add("@address2", installationDetails.Address2);

                currentField = "Address3";
                parameters.Add("@address3", installationDetails.Address3);

                currentField = "Postcode";
                parameters.Add("@postcode", installationDetails.Postcode.GetValueOrDefault());

                currentField = "MobileNumber";
                parameters.Add("@mobilenumber", installationDetails.MobileNumber.GetValueOrDefault());

                currentField = "WhatsappNumber";
                parameters.Add("@whatsappnumber", installationDetails.WhatsappNumber.GetValueOrDefault());

                currentField = "Email";
                parameters.Add("@email", installationDetails.Email);

                currentField = "BadgeNumber";
                parameters.Add("@badgenumber", installationDetails.BadgeNumber);

                currentField = "SupplyTypeCode";
                parameters.Add("@supplytypecode", installationDetails.SupplyTypecode);

                currentField = "MeterSrNo";
                parameters.Add("@metersrno", installationDetails.MeterSrno);

                currentField = "SanctionedLoad";
                parameters.Add("@sanctionedload", installationDetails.SanctionedLoad.GetValueOrDefault());

                currentField = "LoadUnit";
                parameters.Add("@loadunit", installationDetails.LoadUnit);

                currentField = "MeterInstallDate";
                parameters.Add("@meterinstalldate", installationDetails.MeterInstalldate.GetValueOrDefault());

                currentField = "CustomerEntryDate";
                parameters.Add("@customerentrydate", installationDetails.CustomerEntrydate.GetValueOrDefault());

                currentField = "ConnectionStatus";
                parameters.Add("@connectionstatus", installationDetails.ConnectionStatus);

                currentField = "PrepaidPostpaidFlag";
                parameters.Add("@prepaidpostpaidflag", installationDetails.PrepaidPostpaidflag);

                currentField = "NetMeterFlag";
                parameters.Add("@netmeterflag", installationDetails.NetMeterflag);

                currentField = "ShuntCapacitorFlag";
                parameters.Add("@shuntcapacitorflag", installationDetails.ShuntCapacitorflag);

                currentField = "GreenEnergyFlag";
                parameters.Add("@greenenergyflag", installationDetails.GreenEnergyflag);

                currentField = "PowerLoomCount";
                parameters.Add("@powerloomcount", installationDetails.PowerLoomcount.GetValueOrDefault());

                currentField = "RateSchedule";
                parameters.Add("@rateschedule", installationDetails.RateSchedule);

                currentField = "MeterType";
                parameters.Add("@metertype", installationDetails.MeterType);

                currentField = "MeterMake";
                parameters.Add("@metermake", installationDetails.MeterMake);

                currentField = "MultiplyingFactor";
                parameters.Add("@multiplyingfactor", installationDetails.MultiplyingFactor.GetValueOrDefault());

                currentField = "MeterStatus";
                parameters.Add("@meterstatus", installationDetails.Meterstatus);

                currentField = "Arrears";
                parameters.Add("@arrears", installationDetails.Arrears.GetValueOrDefault());

                currentField = "PrepaidOpeningBalance";
                parameters.Add("@prepaidopeningbalance", installationDetails.PrepaidOpeningbalance.GetValueOrDefault());

                currentField = "DivisionCode";
                parameters.Add("@divisioncode", installationDetails.DivisionCode);

                currentField = "SubDivCode";
                parameters.Add("@subdivcode", installationDetails.SubDivCode);

                currentField = "DtrCode";
                parameters.Add("@dtrcode", installationDetails.DtrCode);

                currentField = "FeederCode";
                parameters.Add("@feedercode", installationDetails.FeederCode);

                currentField = "SubstationCode";
                parameters.Add("@substaioncode", installationDetails.SubstaionCode);

                currentField = "ServiceAgreementId";
                parameters.Add("@serviceagreementid", installationDetails.ServiceAgreementid);

                currentField = "BillCycle";
                parameters.Add("@billcycle", installationDetails.BillCycle);

                currentField = "EdApplicable";
                parameters.Add("@edapplicable", installationDetails.EdApplicable);

                currentField = "LPSC";
                parameters.Add("@lpsc", installationDetails.LPSC.GetValueOrDefault());

                currentField = "Param1";
                parameters.Add("@param1", installationDetails.Param1);

                currentField = "Param2";
                parameters.Add("@param2", installationDetails.Param2);

                currentField = "Param3";
                parameters.Add("@param3", installationDetails.Param3);

                currentField = "Param4";
                parameters.Add("@param4", installationDetails.Param4);

                currentField = "Param5";
                parameters.Add("@param5", installationDetails.Param5);

                currentField = "Param6";
                parameters.Add("@param6", installationDetails.Param6);

                currentField = "Param7";
                parameters.Add("@param7", installationDetails.Param7);

                currentField = "Param8";
                parameters.Add("@param8", installationDetails.Param8);

                currentField = "openAccess";
                parameters.Add("@openAccess", installationDetails.openAccess);

                currentField = "Status";
                parameters.Add("@status", "RECEIVED");

                currentField = "CreatedDate";
                parameters.Add("@CreatedDate", DateTime.Now);

                currentField = "CreatedBy";
                parameters.Add("@CreatedBy", userID);

                currentField = "ConsumerType";
                parameters.Add("@consumertype", installationDetails.ConsumerType);

                currentField = "FromDate";
                parameters.Add("@fromdate", installationDetails.FromDate.GetValueOrDefault());

                currentField = "ToDate";
                parameters.Add("@todate", installationDetails.ToDate.GetValueOrDefault());

                currentField = "OffSeasonStartDate";
                parameters.Add("@offseasonstartdate", installationDetails.OffSeasonstartDate);

                currentField = "OffSeasonEndDate";
                parameters.Add("@offseasonenddate", installationDetails.OffSeasonendDate);

                currentField = "OffSeasonBenefitFlag";
                parameters.Add("@offseasonbenifitflag", installationDetails.OffSeasonbenifitFlag);

                currentField = "OffSeasonViolationCount";
                parameters.Add("@offseasonviolationcount", installationDetails.OffSeasonviolationCount);

                currentField = "OffSeasonLoad";
                parameters.Add("@offseasonload", installationDetails.OffSeasonload);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    object result = await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                    identity = Convert.ToInt32(result);

                }
            }
            catch (Exception ex)
            {
                string errorMessage = ex.Message.Length > 40 ? ex.Message.Substring(0, 40) + "..." : ex.Message;
                throw new Exception($"Parameter creation failed at field: {currentField}. Error: {errorMessage}", ex);
            }

            if (identity > 0)
            {
                return "6"; // successful insert
            }

            return identity.ToString();
        }

        private string GenerateNewTransactionId()
        {
            string maxRequestIDQuery = "SELECT MAX(transactionId) FROM public.conversiondetails";
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = dataLibrary.ExecuteScalar(maxRequestIDQuery, new ParameterCollection());
                if (result != null && result != DBNull.Value && result.ToString().StartsWith("TXN"))
                {
                    if (int.TryParse(result.ToString().Substring(3), out int numericPart))
                        return "TXN" + (++numericPart);
                }
            }
            return "TXN1";
        }
        public string AddConversionDetails(ConversionDetails conversionDetails, int tenantID, int userID)
        {
            int identity = -1;
            string newTransactionID = null;

            if (string.IsNullOrEmpty(conversionDetails.TransactionId))
            {
                newTransactionID = GenerateNewTransactionId(); // Function to generate a unique transaction ID
            }
            else
            {
                newTransactionID = conversionDetails.TransactionId;
            }

            string sqlQuery = @"INSERT INTO public.conversiondetails(
                                    accountNo, Arrear, Lpsc, meterNumber, prepaidOpeningBalance, conversionDate, 
                                    postpaidPrepaidFlag, exportUnit, transactionId, param1, param2, statusremarks, 
                                    sync1, sync1remarks, sync2, sync2remarks, sync3, sync3remarks
                                )
                                VALUES(
                                    @accountNo, @Arrear, @Lpsc, @meterNumber, @prepaidOpeningBalance, @conversionDate, 
                                    @postpaidPrepaidFlag, @exportUnit, @transactionId, @param1, @param2, @statusremarks, 
                                    @sync1, @sync1remarks, @sync2, @sync2remarks, @sync3, @sync3remarks
                                )";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@accountNo", conversionDetails.AccountNo);
            parameters.Add("@Arrear", conversionDetails.Arrear ?? 0);
            parameters.Add("@Lpsc", conversionDetails.Lpsc ?? 0);
            parameters.Add("@meterNumber", conversionDetails.MeterNumber);
            parameters.Add("@prepaidOpeningBalance", conversionDetails.PrepaidOpeningBalance ?? 0);
            parameters.Add("@conversionDate", conversionDetails.ConversionDate);
            parameters.Add("@postpaidPrepaidFlag", conversionDetails.PostpaidPrepaidFlag);
            parameters.Add("@exportUnit", conversionDetails.ExportUnit ?? 0);
            parameters.Add("@transactionId", newTransactionID);
            parameters.Add("@param1", conversionDetails.Param1);
            parameters.Add("@param2", conversionDetails.Param2);
            parameters.Add("@statusremarks", conversionDetails.StatusRemarks);
            parameters.Add("@sync1", conversionDetails.Sync1 ?? "RECEIVED");
            parameters.Add("@sync1remarks", conversionDetails.Sync1Remarks);
            parameters.Add("@sync2", conversionDetails.Sync2 ?? "RECEIVED");
            parameters.Add("@sync2remarks", conversionDetails.Sync2Remarks);
            parameters.Add("@sync3", conversionDetails.Sync3 ?? "RECEIVED");
            parameters.Add("@sync3remarks", conversionDetails.Sync3Remarks);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    if (!IsMeterNumberExists(conversionDetails.MeterNumber, conversionDetails.AccountNo, dataLibrary))
                        return "2"; // Return "2" if meter number does not exist

                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }
                catch (Exception)
                {
                    throw;
                }
            }

            return identity > 0 ? identity.ToString() : "0";
        }

        public (bool, string) AddAttributeChange(AttributeChange installationDetails, int tenantID, int userID)
        {
            bool identity = false;
            string newRequestID = null;
            string currentField = "";  // <-- Add this line
            if (installationDetails.RequestId != null)
            {
                newRequestID = GenerateNewRequestId();
            }
            string sqlQuery = @"INSERT INTO public.attributechange(requestid, type, effectivedate, accountid, changevalue, meternumber, param1, param2, param3, param4, param5, status, createddate, createdby)
                         VALUES (@requestid, @type, @effectivedate, @accountid, @changevalue, @meternumber, @param1, @param2, @param3, @param4, @param5, @status, @createddate, @createdby)";

            ParameterCollection parameters = new ParameterCollection();

            try
            {
                

                currentField = "RequestId";
                parameters.Add("@requestid", string.IsNullOrEmpty(installationDetails.RequestId) ? newRequestID : installationDetails.RequestId);

                currentField = "Type";
                parameters.Add("@type", installationDetails.Type);

                currentField = "EffectiveDate";
                parameters.Add<DateTime>("@effectivedate", installationDetails.EffectiveDate);

                currentField = "AccountId";
                parameters.Add("@accountid", installationDetails.AccountId);

                currentField = "ChangeValue";
                parameters.Add("@changevalue", installationDetails.ChangeValue);

                currentField = "MeterNumber";
                parameters.Add("@meternumber", installationDetails.MeterNumber);

                currentField = "Param1";
                parameters.Add("@param1", installationDetails.Param1);

                currentField = "Param2";
                parameters.Add("@param2", installationDetails.Param2);

                currentField = "Param3";
                parameters.Add("@param3", installationDetails.Param3);

                currentField = "Param4";
                parameters.Add("@param4", installationDetails.Param4);

                currentField = "Param5";
                parameters.Add("@param5", installationDetails.Param5);

                currentField = "Status";
                parameters.Add("@status", "RECEIVED");

                currentField = "CreatedDate";
                parameters.Add<DateTime>("@createddate", DateTime.Now);

                currentField = "CreatedBy";
                parameters.Add("@createdby", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // Check if the meter exists
                    if (!CheckMeterExists(installationDetails.MeterNumber, installationDetails.AccountId))
                    {
                        return (false, "2"); // Meter not found
                    }
                    identity = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }

            }
            catch (Exception ex)
            {
                string errorMessage = ex.Message.Length > 40 ? ex.Message.Substring(0, 40) + "..." : ex.Message;
                throw new Exception($"Parameter creation failed at field: {currentField}. Error: {errorMessage}", ex);
            }

            string message = "";
            bool isSuccess = false;

            if (identity)
            {
                (isSuccess, message) = UpdateInitialMasterOperation(userID, installationDetails.AccountId);
                //UpdateInitialMasterOperation( installationDetails.RequestId, userID);
            }

            return (isSuccess, message);
        }

        public (bool, string) MultiplyingFactorSync(MultiplyingFactorSync installationDetails, int tenantID, int userID)
        {
            bool identity = false;
            string newRequestID = null;
            string currentField = "";
            string payload = System.Text.Json.JsonSerializer.Serialize(installationDetails);
            if (installationDetails.TransactionId != null)
            {
                newRequestID = GenerateNewRequestId();
            }
            //string sqlQuery = @"INSERT INTO public.meter_mf_transactions (accountno, mtrno, meterctratio, meterlineptratio, linectratio, lineptratio, multiplyingfactor, transactionid, createddate, createdby, status)
            //             VALUES (@accountno, @mtrno, @meterctratio, @meterlineptratio, @linectratio, @lineptratio, @multiplyingfactor, @transactionid, @createddate, @createdby, @status)";

            string sqlQuery = @"INSERT INTO public.meter_mf_transactions 
                                (accountno, mtrno, meterctratio, meterlineptratio, linectratio, lineptratio, multiplyingfactor, transactionid, createddate, createdby, status, request_payload)
                                VALUES 
                                (@accountno, @mtrno, @meterctratio, @meterlineptratio, @linectratio, @lineptratio, @multiplyingfactor, @transactionid, @createddate, @createdby, @status, @request_payload::jsonb)";

            ParameterCollection parameters = new ParameterCollection();

            try
            {

                currentField = "AccountNo";
                parameters.Add("@accountno", installationDetails.AccountNo);

                currentField = "MeterNumber";
                parameters.Add("@mtrno", installationDetails.MeterNumber);

                currentField = "MeterCtRatio";
                parameters.Add("@meterctratio", installationDetails.MeterCtRatio);

                currentField = "MeterPtRatio";
                parameters.Add("@meterlineptratio", installationDetails.MeterPtRatio);

                currentField = "LineCtRatio";
                parameters.Add("@linectratio", installationDetails.LineCtRatio);

                currentField = "LinePtRatio";
                parameters.Add("@lineptratio", installationDetails.LinePtRatio);

                currentField = "MultiplyingFactor";
                parameters.Add("@multiplyingfactor", installationDetails.MultiplyingFactor);

                currentField = "TransactionId";
                parameters.Add("@transactionid", string.IsNullOrEmpty(installationDetails.TransactionId) ? newRequestID : installationDetails.TransactionId);

                currentField = "Status";
                parameters.Add("@status", "RECEIVED");

                currentField = "CreatedDate";
                parameters.Add<DateTime>("@createddate", DateTime.Now);

                currentField = "CreatedBy";
                parameters.Add("@createdby", userID);

                currentField = "RequestPayload";
                parameters.Add("@request_payload", payload);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    //if (!CheckMeterExists(installationDetails.MeterNumber, installationDetails.AccountNo))
                    //{
                    //    return (false, "2"); 
                    //}
                    identity = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }

            }
            catch (Exception ex)
            {
                string errorMessage = ex.Message.Length > 40 ? ex.Message.Substring(0, 40) + "..." : ex.Message;
                throw new Exception($"Parameter creation failed at field: {currentField}. Error: {errorMessage}", ex);
            }

            string message = "";
            bool isSuccess = false;

            if (identity)
            {
                (isSuccess, message) = UpdateMultiplyingFactorSync(userID, installationDetails.AccountNo);
            }

            return (isSuccess, message);
        }

        public string AddSMToSM(InitialMasterSyncSM installationDetails, int tenantID, int userID)
        {
            int identity = -1;
            //string newRequestID = null;
            string sqlQuery = @"INSERT INTO public.initialmastersyncsm (changedate, changereason, accountid, meteringmode, newmtrkva, newmtrkvahexp, newmtrkvahimp, newmtrkw, newmtrkwhexp, newmtrkwhimp, 
                                newmtrcekwht0511, newmtrcekwht1117, newmtrcekwht1723, newmtrcekwht2305, newmtrcekvah0511, newmtrcekvah1117, newmtrcekvaht1723, newmtrcekvaht2305, newmtrcekvaht0618, 
                                newmtrcekvaht1806, ratingofnewmeter, newmetermanufacturer, newmetertype, newmeterbadgenumber, newmtrmf, newmtrnumber, newmtrreadingdate, oldmtrestkvahunits, oldmtrestkwhunits, 
                                oldmtrkva, oldmtrkvahexp, oldmtrkvahimp, oldmtrkw, oldmtrkwhexp, oldmtrkwhimp, oldmtrnumber, oldmtrcekwht0511, oldmtrcekwht1117, oldmtrcekwht1723, oldmtrcekwht2305, 
                                oldmtrcekvah0511, oldmtrcekvah1117, oldmtrcekvaht1723, oldmtrcekvaht2305, oldmtrcekvaht0617, oldmtrcekvaht1722, oldmtrcekvaht2206, oldmtrcekvaht0618, oldmtrcekvaht1806, 
                                oldmtrrdgdate, param1, param2, param3, param4, param5, param6) 
                                VALUES (@changedate, @changereason, @accountid, @meteringmode, @newmtrkva, @newmtrkvahexp, @newmtrkvahimp, @newmtrkw, @newmtrkwhexp, @newmtrkwhimp, @newmtrcekwht0511, 
                                @newmtrcekwht1117, @newmtrcekwht1723, @newmtrcekwht2305, @newmtrcekvah0511, @newmtrcekvah1117, @newmtrcekvaht1723, @newmtrcekvaht2305, @newmtrcekvaht0618, @newmtrcekvaht1806, 
                                @ratingofnewmeter, @newmetermanufacturer, @newmetertype, @newmeterbadgenumber, @newmtrmf, @newmtrnumber, @newmtrreadingdate, @oldmtrestkvahunits, @oldmtrestkwhunits, @oldmtrkva, 
                                @oldmtrkvahexp, @oldmtrkvahimp, @oldmtrkw, @oldmtrkwhexp, @oldmtrkwhimp, @oldmtrnumber, @oldmtrcekwht0511, @oldmtrcekwht1117, @oldmtrcekwht1723, @oldmtrcekwht2305, 
                                @oldmtrcekvah0511, @oldmtrcekvah1117, @oldmtrcekvaht1723, @oldmtrcekvaht2305, @oldmtrcekvaht0617, @oldmtrcekvaht1722, @oldmtrcekvaht2206, @oldmtrcekvaht0618, @oldmtrcekvaht1806, 
                                @oldmtrrdgdate, @param1, @param2, @param3, @param4, @param5, @param6) ";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@changedate", installationDetails.ChangeDate);
            parameters.Add("@changereason", installationDetails.ChangeReason);
            parameters.Add("@accountid", installationDetails.AccountId);
            parameters.Add("@meteringmode", installationDetails.MeteringMode);
            parameters.Add("@newmtrkva", installationDetails.NewMtrKVA);
            parameters.Add("@newmtrkvahexp", installationDetails.NewMtrKvahExp);
            parameters.Add("@newmtrkvahimp", installationDetails.NewMtrKvahImp);
            parameters.Add("@newmtrkw", installationDetails.NewMtrKw);
            parameters.Add("@newmtrkwhexp", installationDetails.NewMtrKwhExp);
            parameters.Add("@newmtrkwhimp", installationDetails.NewMtrKwhImp);
            parameters.Add("@newmtrcekwht0511", installationDetails.NewMtrCEKWhT0511);
            parameters.Add("@newmtrcekwht1117", installationDetails.NewMtrCEKWhT1117);
            parameters.Add("@newmtrcekwht1723", installationDetails.NewMtrCEKWhT1723);
            parameters.Add("@newmtrcekwht2305", installationDetails.NewMtrCEKWhT2305);
            parameters.Add("@newmtrcekvah0511", installationDetails.NewMtrCEKVAhT0511);
            parameters.Add("@newmtrcekvah1117", installationDetails.NewMtrCEKVAh1117);
            parameters.Add("@newmtrcekvaht1723", installationDetails.NewMtrCEKVAhT1723);
            parameters.Add("@newmtrcekvaht2305", installationDetails.NewMtrCEKVAhT2305);
            parameters.Add("@newmtrcekvaht0618", installationDetails.NewMtrCEKVAhT0618);
            parameters.Add("@newmtrcekvaht1806", installationDetails.NewMtrCEKVAhT1806);
            parameters.Add("@ratingofnewmeter", installationDetails.RatingOfNewMeter);
            parameters.Add("@newmetermanufacturer", installationDetails.NewMeterManufacturer);
            parameters.Add("@newmetertype", installationDetails.NewMeterType);
            parameters.Add("@newmeterbadgenumber", installationDetails.NewMeterBadgeNumber);
            parameters.Add("@newmtrmf", installationDetails.NewMtrMF);
            parameters.Add("@newmtrnumber", installationDetails.NewMtrNumber);
            parameters.Add("@newmtrreadingdate", installationDetails.NewMtrReadingDate);
            parameters.Add("@oldmtrestkvahunits", installationDetails.OldMtrEstKvahUnits);
            parameters.Add("@oldmtrestkwhunits", installationDetails.OldMtrEstKwhUnits);
            parameters.Add("@oldmtrkva", installationDetails.OldMtrKva);
            parameters.Add("@oldmtrkvahexp", installationDetails.OldMtrKvahExp);
            parameters.Add("@oldmtrkvahimp", installationDetails.OldMtrKvahImp);
            parameters.Add("@oldmtrkw", installationDetails.OldMtrKw);
            parameters.Add("@oldmtrkwhexp", installationDetails.OldMtrKwhExp);
            parameters.Add("@oldmtrkwhimp", installationDetails.OldMtrKwhImp);
            parameters.Add("@oldmtrnumber", installationDetails.OldMtrNumber);
            parameters.Add("@oldmtrcekwht0511", installationDetails.OldMtrCEKWhT0511);
            parameters.Add("@oldmtrcekwht1117", installationDetails.OldMtrCEKWhT1117);
            parameters.Add("@oldmtrcekwht1723", installationDetails.OldMtrCEKWhT1723);
            parameters.Add("@oldmtrcekwht2305", installationDetails.OldMtrCEKWhT2305);
            parameters.Add("@oldmtrcekvah0511", installationDetails.OldMtrCEKVAhT0511);
            parameters.Add("@oldmtrcekvah1117", installationDetails.OldMtrCEKVAh1117);
            parameters.Add("@oldmtrcekvaht1723", installationDetails.OldMtrCEKVAhT1723);
            parameters.Add("@oldmtrcekvaht2305", installationDetails.OldMtrCEKVAhT2305);
            parameters.Add("@oldmtrcekvaht0617", installationDetails.OldMtrCEKVAhT0617);
            parameters.Add("@oldmtrcekvaht1722", installationDetails.OldMtrCEKVAhT1722);
            parameters.Add("@oldmtrcekvaht2206", installationDetails.OldMtrCEKVAhT2206);
            parameters.Add("@oldmtrcekvaht0618", installationDetails.OldMtrCEKVAhT0618);
            parameters.Add("@oldmtrcekvaht1806", installationDetails.OldMtrCEKVAhT1806);
            parameters.Add("@oldmtrrdgdate", installationDetails.OldMtrRdgDate);
            parameters.Add("@param1", installationDetails.Param1);
            parameters.Add("@param2", installationDetails.Param2);
            parameters.Add("@param3", installationDetails.Param3);
            parameters.Add("@param4", installationDetails.Param4);
            parameters.Add("@param5", installationDetails.Param5);
            parameters.Add("@param6", installationDetails.Param6);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    if (!IsMeterNumberExists(installationDetails.NewMtrNumber, installationDetails.AccountId, dataLibrary))
                        return "2";

                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }
                catch (Exception)
                {
                    throw;
                }
            }

            //if (identity > 0)
            //{
            //    UpdateInitialMasterWithAsset(installationDetails, tenantID, userID);
            //}

            return identity.ToString();
        }

        public InitialMasterSync CallConsumer(InitialMasterSync initialMasterSync)
        {
            return initialMasterSync;
        }

        //TODO: Check if it source ="NSC" from meter table
        //public string UpdateInitialMasterWithAsset(InitialMasterSync installationDetails, int tenantID, int userID)
        //{
        //    int identity = -1;
        //    string sqlQuery = @"UPDATE public.meterinstallation SET snctndload = @snctndload, trffctgry = @trffctgry, isprepaid = @isprepaid, rechgamt = @rechgamt,
        //                        consumername = @consumername, consumno=@accountid ,meteringmode = @meteringmode, mf = @mf WHERE mtrno = @mtrno ";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@snctndload", installationDetails.SanctionedLoad);

        //    bool isPrepaid = installationDetails.PrepaidPostpaidflag.Equals("1") ? true : false;
        //    parameters.Add<bool>("@isprepaid", isPrepaid);
        //    parameters.Add("@rechgamt", installationDetails.PrepaidOpeningbalance);
        //    parameters.Add("@trffctgry", installationDetails.SupplyTypecode);
        //    parameters.Add("@consumername", installationDetails.ConsumerName);
        //    parameters.Add("@accountid", installationDetails.AccountId);
        //    string meteringMode;
        //    if (installationDetails.NetMeterflag == null)
        //    {
        //        throw new ArgumentNullException(nameof(installationDetails.NetMeterflag), "NetMeterflag cannot be null");
        //    }
        //    else if (installationDetails.NetMeterflag == "N")
        //    {
        //        meteringMode = "Fwd";
        //    }
        //    else if (installationDetails.NetMeterflag == "Y")
        //    {
        //        meteringMode = "Net";
        //    }
        //    else if (installationDetails.NetMeterflag == "B")
        //    {
        //        meteringMode = "NetBill";
        //    }
        //    else
        //    {
        //        meteringMode = null;
        //    }
        //    parameters.Add("@meteringmode", meteringMode);
        //    parameters.Add("@mf", installationDetails.MultiplyingFactor);
        //    parameters.Add("@mtrno", installationDetails.MeterSrno);

        //    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        //    {

        //        identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
        //    }
        //    if (identity > -1)
        //    {

        //        try
        //        {
        //            //TODO: Asset Update
        //            string source = SourceNSCMeterNumberExists(installationDetails.MeterSrno);
        //            if (source == "NSC")
        //                ModifyConsumerNoAsset(installationDetails);
        //        }
        //        catch
        //        {
        //        }
        //        UpdateInitialMasterSyncStatusWithOtherSystem(installationDetails.AccountId, userID, "ASSET", "");
        //    }
        //    return identity.ToString();
        //}

        public string UpdateInitialMasterWithAsset(InitialMasterSync installationDetails, int tenantID, int userID)
        {
            int identity = -1;

            try
            {
                // ---------------------------
                // Build SQL query
                // ---------------------------
                string sqlQuery = @"UPDATE public.meterinstallation 
                            SET snctndload   = @snctndload, 
                                trffctgry    = @trffctgry, 
                                isprepaid    = @isprepaid, 
                                rechgamt     = @rechgamt,
                                consumername = @consumername, 
                                consumno     = @accountid,
                                meteringmode = @meteringmode, 
                                mf           = @mf 
                            WHERE mtrno = @mtrno ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@snctndload", installationDetails.SanctionedLoad);

                bool isPrepaid = installationDetails.PrepaidPostpaidflag.Equals("1");
                parameters.Add<bool>("@isprepaid", isPrepaid);
                parameters.Add("@rechgamt", installationDetails.PrepaidOpeningbalance);
                parameters.Add("@trffctgry", installationDetails.SupplyTypecode);
                parameters.Add("@consumername", installationDetails.ConsumerName);
                parameters.Add("@accountid", installationDetails.AccountId);

                // ---------------------------
                // Validate NetMeterflag
                // ---------------------------
                if (installationDetails.NetMeterflag == null)
                {
                    throw new ArgumentNullException(nameof(installationDetails.NetMeterflag),
                                                    "NetMeterflag cannot be null.");
                }

                string meteringMode = installationDetails.NetMeterflag switch
                {
                    "N" => "Fwd",
                    "Y" => "Net",
                    "B" => "NetBill",
                    _ => null
                };

                parameters.Add("@meteringmode", meteringMode);
                parameters.Add("@mf", installationDetails.MultiplyingFactor);
                parameters.Add("@mtrno", installationDetails.MeterSrno);

                // ---------------------------
                // Execute update
                // ---------------------------
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                }

                // ---------------------------
                // Post-update logic
                // ---------------------------
                if (identity > -1)
                {
                    try
                    {
                        // Update Asset if meter belongs to NSC
                        string source = SourceNSCMeterNumberExists(installationDetails.MeterSrno);
                        if (source == "NSC")
                        {
                            ModifyConsumerNoAsset(installationDetails);
                        }
                    }
                    catch (Exception)
                    {
                        // Log asset update failure but don’t stop flow
                        // logger.LogError(assetEx, "Error while updating Asset system for MeterNo: {0}", installationDetails.MeterSrno);
                    }

                    // Update sync status after main update
                    UpdateInitialMasterSyncStatusWithOtherSystem(
                        installationDetails.AccountId,
                        userID,
                        "ASSET",
                        ""
                    );
                }
            }
            catch (ArgumentNullException argEx)
            {
                return $"Validation Error: {argEx.Message}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }

            return identity.ToString();
        }

        public async Task<string> UpdateInitialMasterWithAssetAsync(InitialMasterSync installationDetails, int tenantID, int userID)
        {
            int identity = -1;

            try
            {
                // ---------------------------
                // Build SQL query
                // ---------------------------
                string sqlQuery = @"UPDATE public.meterinstallation 
                            SET snctndload   = @snctndload,
                                snctndloadunit = @snctndloadunit,
                                trffctgry    = @trffctgry, 
                                isprepaid    = @isprepaid, 
                                rechgamt     = @rechgamt,
                                consumername = @consumername, 
                                consumno     = @accountid,
                                meteringmode = @meteringmode, 
                                mf           = @mf 
                            WHERE mtrno = @mtrno ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@snctndload", installationDetails.SanctionedLoad);

                bool isPrepaid = installationDetails.PrepaidPostpaidflag.Equals("1");
                parameters.Add<bool>("@isprepaid", isPrepaid);
                parameters.Add("@rechgamt", installationDetails.PrepaidOpeningbalance);
                parameters.Add("@trffctgry", installationDetails.SupplyTypecode);
                parameters.Add("@consumername", installationDetails.ConsumerName);
                parameters.Add("@accountid", installationDetails.AccountId);
                parameters.Add("@snctndloadunit", installationDetails.LoadUnit);

                // ---------------------------
                // Validate NetMeterflag
                // ---------------------------
                if (installationDetails.NetMeterflag == null)
                {
                    throw new ArgumentNullException(nameof(installationDetails.NetMeterflag),
                                                    "NetMeterflag cannot be null.");
                }

                string meteringMode = installationDetails.NetMeterflag switch
                {
                    "N" => "Fwd",
                    "Y" => "Net",
                    "B" => "NetBill",
                    _ => null
                };

                parameters.Add("@meteringmode", meteringMode);
                parameters.Add("@mf", installationDetails.MultiplyingFactor);
                parameters.Add("@mtrno", installationDetails.MeterSrno);

                // ---------------------------
                // Execute update
                // ---------------------------
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    object result = await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                    identity = Convert.ToInt32(result);
                }

                // ---------------------------
                // Post-update logic
                // ---------------------------
                if (identity > -1)
                {
                    try
                    {
                        // Update Asset if meter belongs to NSC
                        string source = await SourceNSCMeterNumberExistsAsync(installationDetails.MeterSrno);
                        if (source == "NSC")
                        {
                            await ModifyConsumerNoAssetAsync(installationDetails);
                        }
                    }
                    catch (Exception)
                    {
                        // Log asset update failure but don’t stop flow
                        // logger.LogError(assetEx, "Error while updating Asset system for MeterNo: {0}", installationDetails.MeterSrno);
                    }

                    // Update sync status after main update
                    await UpdateInitialMasterSyncStatusWithOtherSystemAsync(
                        installationDetails.AccountId,
                        userID,
                        "ASSET",
                        ""
                    );
                }
            }
            catch (ArgumentNullException argEx)
            {
                return $"Validation Error: {argEx.Message}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }

            return identity.ToString();
        }


        private void ModifyConsumerNoAsset(InitialMasterSync initialMasterSync)
        {
            int identity = -1;
            string sqlQuery = @"UPDATE public.meterinstallation SET consumno = @consumno WHERE mtrno = @mtrno ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@mtrno", initialMasterSync.MeterSrno);
            parameters.Add("@consumno", initialMasterSync.AccountId);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            //PostInstallationOpration(installationDetails, "Installed", tenantID, userID);
        }

        private async Task ModifyConsumerNoAssetAsync(InitialMasterSync initialMasterSync)
        {
            int identity = -1;
            string sqlQuery = @"UPDATE public.meterinstallation SET consumno = @consumno WHERE mtrno = @mtrno ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@mtrno", initialMasterSync.MeterSrno);
            parameters.Add("@consumno", initialMasterSync.AccountId);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                identity = Convert.ToInt32(result);
            }
            //PostInstallationOpration(installationDetails, "Installed", tenantID, userID);
        }
        public string SourceNSCMeterNumberExists(string meterNo)
        {
            string query = @"
                  SELECT extension::jsonb ->> 'source' AS source
                  FROM meterinstallation 
                  WHERE mtrno = @MeterNo 
                    AND extension::jsonb ->> 'source' = 'NSC'
                  LIMIT 1";

            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            var result = dataLibrary.ExecuteScalar(query, parameters);
            return result != null ? result.ToString() : string.Empty;
        }

        public async Task<string> SourceNSCMeterNumberExistsAsync(string meterNo)
        {
            string query = @"
                  SELECT extension::jsonb ->> 'source' AS source
                  FROM meterinstallation 
                  WHERE mtrno = @MeterNo 
                    AND extension::jsonb ->> 'source' = 'NSC'
                  LIMIT 1";

            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            object result = await dataLibrary.ExecuteScalarAsync(query, parameters);
            return result != null ? result.ToString() : string.Empty;
        }

        public string GetConsumerNumberNSCMeterNumberExists(string meterNo)
        {
            string query = @"
                  SELECT consumno 
                  FROM meterinstallation 
                  WHERE mtrno = @MeterNo 
                    AND extension::jsonb ->> 'source' = 'NSC'
                  LIMIT 1";

            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            var result = dataLibrary.ExecuteScalar(query, parameters);
            return result != null ? result.ToString() : string.Empty;
        }
        public async Task<string> GetConsumerNumberNSCMeterNumberExistsAsync(string meterNo)
        {
            string query = @"
                  SELECT consumno 
                  FROM meterinstallation 
                  WHERE mtrno = @MeterNo 
                    AND extension::jsonb ->> 'source' = 'NSC'
                  LIMIT 1";

            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            object result = await dataLibrary.ExecuteScalarAsync(query, parameters);
            return result != null ? result.ToString() : string.Empty;
        }

        private string GenerateNewRequestId()
        {
            string maxRequestIDQuery = "SELECT MAX(requestid) FROM public.initialmastersync";
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                object result = dataLibrary.ExecuteScalar(maxRequestIDQuery, new ParameterCollection());
                if (result != null && result != DBNull.Value && result.ToString().StartsWith("REQ"))
                {
                    if (int.TryParse(result.ToString().Substring(3), out int numericPart))
                        return "REQ" + (++numericPart);
                }
            }
            return "REQ1";
        }
        public bool IsMeterNumberExists(string meterNo, string consumerNo, DataLibraryHelper dataLibrary)
        {

            string query = "SELECT COUNT(1) FROM meterinstallation WHERE mtrno = @MeterNo AND consumno=@ConsumerNo";
            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            parameters.Add("@ConsumerNo", consumerNo);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }
        public bool IsRequestIdExistsInSM(string requestId)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.initialmastersyncsm WHERE param1 = @requestid";
            var parameters = new ParameterCollection();
            parameters.Add("@requestid", requestId);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }
        public bool IsRequestIdExists(string requestId)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.initialmastersync WHERE requestId = @requestid";
            var parameters = new ParameterCollection();
            parameters.Add("@requestid", requestId);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }
        public bool TransactionIdExists(string requestId)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.meter_mf_transactions WHERE transactionid = @requestid";
            var parameters = new ParameterCollection();
            parameters.Add("@requestid", requestId);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }
        public async Task<bool> IsRequestIdExistsAsync(string requestId)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.initialmastersync WHERE requestId = @requestid";
            var parameters = new ParameterCollection();
            parameters.Add("@requestid", requestId);

            object result = await dataLibrary.ExecuteScalarAsync(query, parameters);
            return result != null && Convert.ToInt32(result) > 0;
        }

        public bool IsTranscationIdExists(string transcationId)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.conversiondetails WHERE transactionId = @transcationId";
            var parameters = new ParameterCollection();
            parameters.Add("@transcationId", transcationId);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }
        public bool IsMeterNumberExists(string meterNo, string consumerNo)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM meterinstallation WHERE mtrno = @MeterNo AND consumno=@ConsumerNo";
            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            parameters.Add("@ConsumerNo", consumerNo);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }
        public async Task<bool> IsMeterNumberExistsAsync(string meterNo, string consumerNo)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM meterinstallation WHERE mtrno = @MeterNo AND consumno=@ConsumerNo";
            var parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNo);
            parameters.Add("@ConsumerNo", consumerNo);

            object result = await dataLibrary.ExecuteScalarAsync(query, parameters);
            return result != null && Convert.ToInt32(result) > 0;
        }

        public bool IsTokanIdExists(string transactionID, string meterNo, string consumerNo, out bool IsUpdateRequired)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.initialmastersyncRJ WHERE transactionID = @transactionID";
            var parameters = new ParameterCollection();
            parameters.Add("@transactionID", transactionID);
            IsUpdateRequired = false;
            if (Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0)
            {
                query = "SELECT COUNT(1) FROM public.initialmastersyncRJ WHERE kno = @kno AND meterno = @meterno AND transactionID = @transactionID";
                parameters = new ParameterCollection();
                parameters.Add("@kno", consumerNo);
                parameters.Add("@meterno", meterNo);
                parameters.Add("@transactionID", transactionID);

                IsUpdateRequired = Convert.ToBoolean(dataLibrary.ExecuteScalar(query, parameters));
                if (IsUpdateRequired)
                    return false;
                else
                    return true;
            }
            else
            {
                return false;
            }
        }

        public string AddInitialMaster_MSEDCL(InitialMaster_MSEDCL installationDetails, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO initialmaster_msedcl(request_id, bu, ss_no, fed_no, dtc_code, feeder_dtc_meter_flag, add_replace_flag, ctpt_flag, meter_reference, meter_type_id, mf, digits, install_date, initial_reading_imp, initial_reading_exp, initial_reading_date, scheme_code, scheme_name, seal_details, meter_phase_id, meter_amp, lab_no, testing_date, received_date, created_by, created_date, updated_by, updated_date, install_by, from_bu, to_bu, from_town_id, to_town_id, meter_ct_ratio_num, meter_ct_ratio_den, meter_pt_ratio_num, meter_pt_ratio_den, import_export, meter_at_ehvside, meter_install_from, unit_of_measurement, check_meter_flag, within_guarantee, reusable_meter, source, remarks, material_code, emf, connected_pt_ratio_num, connected_pt_ratio_den, connected_ct_ratio_num, connected_ct_ratio_den, old_meter_reference, replaced_date, reading_at_disconn_imp, reading_at_disconn_exp, assessment_imp, assessment_exp, consumption_at_disconn_imp, consumption_at_disconn_exp, replaced_by_reference, replacement_reason, meter_status_at_disconn, old_connected_pt_ratio_num, old_connected_pt_ratio_den, old_connected_ct_ratio_num, old_connected_ct_ratio_den, old_calculated_mf, ct_replaced_by, ct_replaced_date, status)
                        VALUES (@request_id,@bu,@ss_no,@fed_no,@dtc_code,@feeder_dtc_meter_flag,@add_replace_flag,@ctpt_flag,@meter_reference,@meter_type_id,@mf,@digits,@install_date,@initial_reading_imp,@initial_reading_exp,@initial_reading_date,@scheme_code,@scheme_name,@seal_details,@meter_phase_id,@meter_amp,@lab_no,@testing_date,@received_date,@created_by,@created_date,@updated_by,@updated_date,@install_by,@from_bu,@to_bu,@from_town_id,@to_town_id,@meter_ct_ratio_num,@meter_ct_ratio_den,@meter_pt_ratio_num,@meter_pt_ratio_den,@import_export,@meter_at_ehvside,@meter_install_from,@unit_of_measurement,@check_meter_flag,@within_guarantee,@reusable_meter,@source,@remarks,@material_code,@emf,@connected_pt_ratio_num,@connected_pt_ratio_den,@connected_ct_ratio_num,@connected_ct_ratio_den,@old_meter_reference,@replaced_date,@reading_at_disconn_imp,@reading_at_disconn_exp,@assessment_imp,@assessment_exp,@consumption_at_disconn_imp,@consumption_at_disconn_exp,@replaced_by_reference,@replacement_reason,@meter_status_at_disconn,@old_connected_pt_ratio_num,@old_connected_pt_ratio_den,@old_connected_ct_ratio_num,@old_connected_ct_ratio_den,@old_calculated_mf,@ct_replaced_by,@ct_replaced_date,@status)";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@request_id", installationDetails.REQUEST_ID);
            parameters.Add("@bu", installationDetails.BU);
            parameters.Add("@ss_no", installationDetails.SS_NO);
            parameters.Add("@fed_no", installationDetails.FED_NO);
            parameters.Add("@dtc_code", installationDetails.DTC_CODE);
            parameters.Add("@feeder_dtc_meter_flag", installationDetails.FEEDER_DTC_METER_FLAG);
            parameters.Add("@add_replace_flag", installationDetails.ADD_REPLACE_FLAG);
            parameters.Add("@ctpt_flag", installationDetails.CTPT_FLAG);
            parameters.Add("@meter_reference", installationDetails.METER_REFERENCE);
            parameters.Add<Int64>("@meter_type_id", Convert.ToInt64(installationDetails.METER_TYPE_ID));
            parameters.Add<Int64>("@mf", Convert.ToInt64(installationDetails.MF));
            parameters.Add<Int64>("@digits", Convert.ToInt64(installationDetails.DIGITS));
            parameters.Add<DateTime>("@install_date", installationDetails.INSTALL_DATE);
            parameters.Add<Int64>("@initial_reading_imp", Convert.ToInt64(installationDetails.INITIAL_READING_IMP));
            parameters.Add<Int64>("@initial_reading_exp", Convert.ToInt64(installationDetails.INITIAL_READING_EXP));
            parameters.Add<DateTime>("@initial_reading_date", installationDetails.INITIAL_READING_DATE);
            parameters.Add("@scheme_code", installationDetails.SCHEME_CODE);
            parameters.Add("@scheme_name", installationDetails.SCHEME_NAME);
            parameters.Add("@seal_details", installationDetails.SEAL_DETAILS);
            parameters.Add<Int64>("@meter_phase_id", Convert.ToInt64(installationDetails.METER_PHASE_ID));
            parameters.Add<Int64>("@meter_amp", Convert.ToInt64(installationDetails.METER_AMP));
            parameters.Add("@lab_no", installationDetails.LAB_NO);
            parameters.Add<DateTime>("@testing_date", installationDetails.TESTING_DATE);
            parameters.Add<DateTime>("@received_date", installationDetails.RECEIVED_DATE);
            parameters.Add("@created_by", installationDetails.CREATED_BY);
            parameters.Add<DateTime>("@created_date", installationDetails.CREATED_DATE);
            parameters.Add("@updated_by", installationDetails.UPDATED_BY);
            parameters.Add<DateTime>("@updated_date", installationDetails.UPDATED_DATE);
            parameters.Add("@install_by", installationDetails.INSTALL_BY);
            parameters.Add("@from_bu", installationDetails.FROM_BU);
            parameters.Add("@to_bu", installationDetails.TO_BU);
            parameters.Add("@from_town_id", installationDetails.FROM_TOWN_ID);
            parameters.Add("@to_town_id", installationDetails.TO_TOWN_ID);
            parameters.Add<Int64>("@meter_ct_ratio_num", Convert.ToInt64(installationDetails.METER_CT_RATIO_NUM));
            parameters.Add<Int64>("@meter_ct_ratio_den", Convert.ToInt64(installationDetails.METER_CT_RATIO_DEN));
            parameters.Add<Int64>("@meter_pt_ratio_num", Convert.ToInt64(installationDetails.METER_PT_RATIO_NUM));
            parameters.Add<Int64>("@meter_pt_ratio_den", Convert.ToInt64(installationDetails.METER_PT_RATIO_DEN));
            parameters.Add("@import_export", installationDetails.IMPORT_EXPORT);
            parameters.Add("@meter_at_ehvside", installationDetails.METER_AT_EHVSIDE);
            parameters.Add("@meter_install_from", installationDetails.METER_INSTALL_FROM);
            parameters.Add("@unit_of_measurement", installationDetails.UNIT_OF_MEASUREMENT);
            parameters.Add("@check_meter_flag", installationDetails.CHECK_METER_FLAG);
            parameters.Add("@within_guarantee", installationDetails.WITHIN_GUARANTEE);
            parameters.Add("@reusable_meter", installationDetails.REUSABLE_METER);
            parameters.Add("@source", installationDetails.SOURCE);
            parameters.Add("@remarks", installationDetails.REMARKS);
            parameters.Add("@material_code", installationDetails.MATERIAL_CODE);
            parameters.Add<Int64>("@emf", Convert.ToInt64(installationDetails.EMF));
            parameters.Add<Int64>("@connected_pt_ratio_num", Convert.ToInt64(installationDetails.CONNECTED_PT_RATIO_NUM));
            parameters.Add<Int64>("@connected_pt_ratio_den", Convert.ToInt64(installationDetails.CONNECTED_PT_RATIO_DEN));
            parameters.Add<Int64>("@connected_ct_ratio_num", Convert.ToInt64(installationDetails.CONNECTED_CT_RATIO_NUM));
            parameters.Add<Int64>("@connected_ct_ratio_den", Convert.ToInt64(installationDetails.CONNECTED_CT_RATIO_DEN));
            parameters.Add("@old_meter_reference", installationDetails.OLD_METER_REFERENCE);
            parameters.Add<DateTime>("@replaced_date", installationDetails.REPLACED_DATE);
            parameters.Add<Int64>("@reading_at_disconn_imp", Convert.ToInt64(installationDetails.READING_AT_DISCONN_IMP));
            parameters.Add<Int64>("@reading_at_disconn_exp", Convert.ToInt64(installationDetails.READING_AT_DISCONN_EXP));
            parameters.Add<Int64>("@assessment_imp", Convert.ToInt64(installationDetails.ASSESSMENT_IMP));
            parameters.Add<Int64>("@assessment_exp", Convert.ToInt64(installationDetails.ASSESSMENT_EXP));
            parameters.Add<Int64>("@consumption_at_disconn_imp", Convert.ToInt64(installationDetails.CONSUMPTION_AT_DISCONN_IMP));
            parameters.Add<Int64>("@consumption_at_disconn_exp", Convert.ToInt64(installationDetails.CONSUMPTION_AT_DISCONN_EXP));
            parameters.Add("@replaced_by_reference", installationDetails.REPLACED_BY_REFERENCE);
            parameters.Add("@replacement_reason", installationDetails.REPLACEMENT_REASON);
            parameters.Add<Int64>("@meter_status_at_disconn", Convert.ToInt64(installationDetails.METER_STATUS_AT_DISCONN));
            parameters.Add<Int64>("@old_connected_pt_ratio_num", Convert.ToInt64(installationDetails.OLD_CONNECTED_PT_RATIO_NUM));
            parameters.Add<Int64>("@old_connected_pt_ratio_den", Convert.ToInt64(installationDetails.OLD_CONNECTED_PT_RATIO_DEN));
            parameters.Add<Int64>("@old_connected_ct_ratio_num", Convert.ToInt64(installationDetails.OLD_CONNECTED_CT_RATIO_NUM));
            parameters.Add<Int64>("@old_connected_ct_ratio_den", Convert.ToInt64(installationDetails.OLD_CONNECTED_CT_RATIO_DEN));
            parameters.Add<Int64>("@old_calculated_mf", Convert.ToInt64(installationDetails.OLD_CALCULATED_MF));
            parameters.Add("@ct_replaced_by", installationDetails.CT_REPLACED_BY);
            parameters.Add<DateTime>("@ct_replaced_date", installationDetails.CT_REPLACED_DATE);
            parameters.Add("@status", "WFM");
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            //if (identity > 0)
            //{
            //    PostInstallationOpration(installationDetails, updateStatus, tenantID, userID);
            //}
            return identity.ToString();
        }
        public string AddInitialMaster(InitialMaster installationDetails, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO public.initialmaster (accountid, oldbadgenumber, newbadgenumber, newmetertypecode, manufacturercode, newmeterserialno, netmetering, ratingofmeter, meterreplacementdate, finalreadkw, finalreadkwh, finalreadkvah, finalreadkva, finalreadkwhx, finalreadkvhx, finalreadkwhe, finalreadkv_e, initialreadkw, initialreadkwh, initialreadkvah, initialreadkva, initialreadkwhx, initialreadkvhx, initialreadkv_e, 
                        initialreadkwhe, sealingcertificateno, meterbodysealtype01, meterbodysealnumber01, meterboxsealtype01, meterboxsealnumber01, meterchambersealtype, meterchambersealnumber, ctchambersealtype, ctchambersealno, metertpsealtype, metertpsealno, nicsealtype, nicsealno, meterctratio, meterptratio, linectratio, lineptratio, kvaassessedunits, kvahassessedunits, kwassessedunits, kwhassessedunits, prepaidpostpaidflag, oldmeterstatus, district, townname, villagename, habitationcode, amispcode, createddate, createdby, updatedate, updateby, meterbodysealtype02, meterbodysealnumber02, meterboxsealtype02, meterboxsealnumber02, metermanufacturesealtype, metermanufacturersealnumber) 
                        VALUES (@accountid, @oldbadgenumber, @newbadgenumber, @newmetertypecode, @manufacturercode, @newmeterserialno, @netmetering, @ratingofmeter, @meterreplacementdate, @finalreadkw, @finalreadkwh, @finalreadkvah, @finalreadkva, @finalreadkwhx, @finalreadkvhx, @finalreadkwhe, @finalreadkv_e, @initialreadkw, @initialreadkwh, @initialreadkvah, @initialreadkva, @initialreadkwhx, @initialreadkvhx, @initialreadkv_e, @initialreadkwhe, @sealingcertificateno, @meterbodysealtype01, @meterbodysealnumber01, @meterboxsealtype01, @meterboxsealnumber01, @meterchambersealtype, @meterchambersealnumber, @ctchambersealtype, @ctchambersealno, @metertpsealtype, @metertpsealno, @nicsealtype, @nicsealno, @meterctratio, @meterptratio, @linectratio, @lineptratio, @kvaassessedunits, 
                        @kvahassessedunits, @kwassessedunits, @kwhassessedunits, @prepaidpostpaidflag, @oldmeterstatus, @district, @townname, @villagename, @habitationcode, @amispcode, @createddate, @createdby, @updatedate, @updateby, @meterbodysealtype02, @meterbodysealnumber02, @meterboxsealtype02, @meterboxsealnumber02, @metermanufacturesealtype, @metermanufacturersealnumber)";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@accountid", installationDetails.AccountID);
            parameters.Add("@oldbadgenumber", installationDetails.OldBadgeNumber);
            parameters.Add("@newbadgenumber", installationDetails.NewBadgeNumber);
            parameters.Add("@newmetertypecode", installationDetails.NewMeterTypecode);
            parameters.Add("@manufacturercode", installationDetails.ManufacturerCode);
            parameters.Add("@newmeterserialno", installationDetails.NewMeterSerialNo);
            parameters.Add("@netmetering", installationDetails.NETMetering);
            parameters.Add("@ratingofmeter", installationDetails.RatingOfMeter);
            parameters.Add("@meterreplacementdate", installationDetails.MeterReplacementDate);
            parameters.Add("@finalreadkw", installationDetails.FinalReadKW);
            parameters.Add("@finalreadkwh", installationDetails.FinalReadKWH);
            parameters.Add("@finalreadkvah", installationDetails.FinalReadKVAH);
            parameters.Add("@finalreadkva", installationDetails.FinalReadKVA);
            parameters.Add("@finalreadkwhx", installationDetails.FinalReadKWHX);
            parameters.Add("@finalreadkvhx", installationDetails.FinalReadKVHX);
            parameters.Add("@finalreadkwhe", installationDetails.FinalReadKWHE);
            parameters.Add("@finalreadkv_e", installationDetails.FinalReadKV_E);
            parameters.Add("@initialreadkw", installationDetails.initialReadKW);
            parameters.Add("@initialreadkwh", installationDetails.initialReadKWH);
            parameters.Add("@initialreadkvah", installationDetails.initialReadKVAH);
            parameters.Add("@initialreadkva", installationDetails.initialReadKVA);
            parameters.Add("@initialreadkwhx", installationDetails.initialReadKWHX);
            parameters.Add("@initialreadkvhx", installationDetails.initialReadKVHX);
            parameters.Add("@initialreadkv_e", installationDetails.initialReadKV_E);
            parameters.Add("@initialreadkwhe", installationDetails.initialReadKWHE);
            parameters.Add("@sealingcertificateno", installationDetails.SealingCertificateNo);
            parameters.Add("@meterbodysealtype01", installationDetails.MeterBodySealType01);
            parameters.Add("@meterbodysealnumber01", installationDetails.MeterBodySealNumber01);
            parameters.Add("@meterboxsealtype01", installationDetails.MeterBoxSealType01);
            parameters.Add("@meterboxsealnumber01", installationDetails.MeterBoxSealNumber01);
            parameters.Add("@meterchambersealtype", installationDetails.MeterChamberSealType);
            parameters.Add("@meterchambersealnumber", installationDetails.MeterChamberSealNumber);
            parameters.Add("@ctchambersealtype", installationDetails.CTChamberSealType);
            parameters.Add("@ctchambersealno", installationDetails.CTChamberSealNo);
            parameters.Add("@metertpsealtype", installationDetails.MeterTPSealType);
            parameters.Add("@metertpsealno", installationDetails.MeterTPSealNo);
            parameters.Add("@nicsealtype", installationDetails.NICSealType);
            parameters.Add("@nicsealno", installationDetails.NICSealNo);
            parameters.Add("@meterctratio", installationDetails.MeterCTRatio);
            parameters.Add("@meterptratio", installationDetails.MeterPTRatio);
            parameters.Add("@linectratio", installationDetails.LineCTRatio);
            parameters.Add("@lineptratio", installationDetails.LinePTRatio);
            parameters.Add("@kvaassessedunits", installationDetails.KVAAssessedUnits);
            parameters.Add("@kvahassessedunits", installationDetails.KVAHAssessedUnits);
            parameters.Add("@kwassessedunits", installationDetails.KWAssessedUnits);
            parameters.Add("@kwhassessedunits", installationDetails.KWHAssessedUnits);
            parameters.Add("@prepaidpostpaidflag", installationDetails.PrepaidPostpaidflag);
            parameters.Add("@oldmeterstatus", installationDetails.OldMeterStatus);
            parameters.Add("@district", installationDetails.District);
            parameters.Add("@townname", installationDetails.TownName);
            parameters.Add("@villagename", installationDetails.VillageName);
            parameters.Add("@habitationcode", installationDetails.HabitationCode);
            parameters.Add("@amispcode", installationDetails.AMISPCode);
            parameters.Add("@createddate", DateTime.Now);
            parameters.Add<int>("@createdby", userID);
            parameters.Add("@updatedate", DateTime.Now);
            parameters.Add<int>("@updateby", userID);
            parameters.Add("@meterbodysealtype02", installationDetails.MeterBodySealType02);
            parameters.Add("@meterbodysealnumber02", installationDetails.MeterBodySealNumber02);
            parameters.Add("@meterboxsealtype02", installationDetails.MeterBoxSealType02);
            parameters.Add("@meterboxsealnumber02", installationDetails.MeterBoxSealNumber02);
            parameters.Add("@metermanufacturesealtype", installationDetails.MeterManufactureSealType);
            parameters.Add("@metermanufacturersealnumber", installationDetails.MeterManufacturerSealNumber);

            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            return identity.ToString();
        }

        // Check if meter exists in the initialmaster
        public bool CheckMeterExists(string meterNumber, string accountId)
        {
            string query = "SELECT COUNT(1) FROM initialmastersync WHERE metersrno = @MeterNo AND accountid = @ConsumerNo";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNumber);
            parameters.Add("@ConsumerNo", accountId);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                int count = Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters));
                return count > 0;
            }
        }

        public InitialMasterSync GetInitialMasterSync(string accountID, string meterNumber)
        {
            InitialMasterSync initialMasterSync = null;

            string sqlQuery = @"SELECT id, requestid, accountid, consumername, address1, address2, address3, postcode, mobilenumber, 
                               whatsappnumber, email, badgenumber, supplytypecode, metersrno, sanctionedload, loadunit, meterinstalldate, 
                               customerentrydate, connectionstatus, prepaidpostpaidflag, netmeterflag, shuntcapacitorflag, 
                               greenenergyflag, powerloomcount, rateschedule, metertype, metermake, multiplyingfactor, meterstatus, 
                               arrears, prepaidopeningbalance, divisioncode, subdivcode, dtrcode, feedercode, substaioncode, 
                               serviceagreementid, billcycle, edapplicable, param1, param2, param3, param4, param5, param6, param7, param8, openAccess, createddate, 
                               createdby, updatedate, updateby, status, lpsc, statusremarks, sync1, sync1remarks, sync2, 
                               sync2remarks, sync3, sync3remarks,consumertype, fromdate, todate, offseasonstartdate, offseasonenddate, 
                               offseasonbenifitflag, offseasonviolationcount, offseasonload
                        FROM public.initialmastersync 
                        WHERE lower(accountid) = @accountid AND lower(metersrno) = @meternumber";

            try
            {
                // Define parameters
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@accountid", accountID.ToLower());
                parameters.Add("@meternumber", meterNumber.ToLower());

                // Execute the query and get the DataTable
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    DataTable dataTable = dataLibrary.SQLGetDataTable(sqlQuery, parameters);

                    if (dataTable.Rows.Count > 0)
                    {
                        DataRow row = dataTable.Rows[0];  // Get the first row

                        // Map result to InitialMasterSync object
                        initialMasterSync = new InitialMasterSync
                        {
                            RequestId = row["requestid"] as string ?? string.Empty,
                            AccountId = row["accountid"] as string ?? string.Empty,
                            ConsumerName = row["consumername"] as string ?? string.Empty,
                            Address1 = row["address1"] as string ?? string.Empty,
                            Address2 = row["address2"] as string ?? string.Empty,
                            Address3 = row["address3"] as string ?? string.Empty,
                            Postcode = row.IsNull("postcode") ? (long?)null : Convert.ToInt64(row["postcode"]),
                            MobileNumber = row.IsNull("mobilenumber") ? (long?)null : Convert.ToInt64(row["mobilenumber"]),  // Added MobileNumber
                            WhatsappNumber = row.IsNull("whatsappnumber") ? (long?)null : Convert.ToInt64(row["whatsappnumber"]), // Added WhatsappNumber
                            Email = row["email"] as string ?? string.Empty,
                            BadgeNumber = row["badgenumber"] as string ?? string.Empty,
                            SupplyTypecode = row["supplytypecode"] as string ?? string.Empty,
                            MeterSrno = row["metersrno"] as string ?? string.Empty,
                            SanctionedLoad = row.IsNull("sanctionedload") ? (float?)null : Convert.ToSingle(row["sanctionedload"]),
                            LoadUnit = row["loadunit"] as string ?? string.Empty,
                            MeterInstalldate = row.IsNull("meterinstalldate") ? (DateTime?)null : Convert.ToDateTime(row["meterinstalldate"]),
                            CustomerEntrydate = row.IsNull("customerentrydate") ? (DateTime?)null : Convert.ToDateTime(row["customerentrydate"]),
                            ConnectionStatus = row["connectionstatus"] as string ?? string.Empty,
                            PrepaidPostpaidflag = row["prepaidpostpaidflag"] as string ?? string.Empty,
                            NetMeterflag = row["netmeterflag"] as string ?? string.Empty,
                            ShuntCapacitorflag = row["shuntcapacitorflag"] as string ?? string.Empty,
                            GreenEnergyflag = row["greenenergyflag"] as string ?? string.Empty,
                            PowerLoomcount = row.IsNull("powerloomcount") ? (long?)null : Convert.ToInt64(row["powerloomcount"]),
                            RateSchedule = row["rateschedule"] as string ?? string.Empty,
                            MeterType = row["metertype"] as string ?? string.Empty,
                            MeterMake = row["metermake"] as string ?? string.Empty,
                            MultiplyingFactor = row.IsNull("multiplyingfactor") ? (float?)null : Convert.ToSingle(row["multiplyingfactor"]),
                            Meterstatus = row["meterstatus"] as string ?? string.Empty,
                            Arrears = row.IsNull("arrears") ? (float?)null : Convert.ToSingle(row["arrears"]),
                            PrepaidOpeningbalance = row.IsNull("prepaidopeningbalance") ? (float?)null : Convert.ToSingle(row["prepaidopeningbalance"]),
                            DivisionCode = row["divisioncode"] as string ?? string.Empty,
                            SubDivCode = row["subdivcode"] as string ?? string.Empty,
                            DtrCode = row["dtrcode"] as string ?? string.Empty,
                            FeederCode = row["feedercode"] as string ?? string.Empty,
                            SubstaionCode = row["substaioncode"] as string ?? string.Empty,
                            ServiceAgreementid = row["serviceagreementid"] as string ?? string.Empty,
                            BillCycle = row["billcycle"] as string ?? string.Empty,
                            EdApplicable = row["edapplicable"] as string ?? string.Empty,
                            LPSC = row.IsNull("lpsc") ? (float?)null : Convert.ToSingle(row["lpsc"]),
                            Param1 = row["param1"] as string ?? string.Empty,
                            Param2 = row["param2"] as string ?? string.Empty,
                            Param3 = row["param3"] as string ?? string.Empty,
                            Param4 = row["param4"] as string ?? string.Empty,
                            Param5 = row["param5"] as string ?? string.Empty,

                            Param6 = row["param6"] as string ?? string.Empty,
                            Param7 = row["param7"] as string ?? string.Empty,
                            Param8 = row["param8"] as string ?? string.Empty,
                            openAccess = row["openAccess"] as string ?? string.Empty,

                            CreatedDate = row.IsNull("createddate") ? (DateTime?)null : Convert.ToDateTime(row["createddate"]),
                            CreatedBy = row["createdby"] as string ?? string.Empty,
                            UpdateDate = row.IsNull("updatedate") ? (DateTime?)null : Convert.ToDateTime(row["updatedate"]),
                            UpdateBy = row["updateby"] as string ?? string.Empty,
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error retrieving InitialMasterSync data", ex);
            }

            return initialMasterSync;
        }

        public string AssetCallServices(string accountID, string meternumber)
        {
            int identity = -1;
            string sqlQuery = @"UPDATE meterinstallation SET 
                                snctndload = COALESCE(ims.sanctionedload, snctndload), 
                                trffctgry = COALESCE(ims.supplytypecode, trffctgry), 
                                isprepaid = CASE WHEN ims.PrepaidPostpaidflag = '1' THEN true ELSE false END, 
                                rechgamt = COALESCE( ims.prepaidopeningbalance, rechgamt ), 
                                consumername = COALESCE(   ims.consumername, meterinstallation.consumername ), 
                                meteringmode = CASE WHEN ims.NetMeterflag = 'N' THEN 'Fwd' WHEN ims.NetMeterflag = 'Y' THEN 'Net' WHEN ims.NetMeterflag = 'B' THEN 'NetBill' ELSE NULL END, 
                                mf = COALESCE(CAST(ims.multiplyingfactor AS VARCHAR), mf) 
                                FROM (select supplytypecode, sanctionedload, consumername, multiplyingfactor, PrepaidPostpaidflag, prepaidopeningbalance,  NetMeterflag, id as id1, metersrno, sync1, sync1remarks 
                                      from initialmastersync where sync1 = 'RECEIVED' and sync1remarks = 'ASSET' and metersrno = @meternumber and accountid = @accountid limit 1) ims 
                                WHERE meterinstallation.consumno = @accountid  AND meterinstallation.mtrno = @meternumber ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@accountid", accountID);
            parameters.Add("@meternumber", meternumber);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            return identity.ToString();
        }
        public DataTable SOMCallServicesAsync(string meternumber, string type, string changevalue)
        {
            DataTable dataTable = null;

            try
            {
                if (type == "LOADCHANGE")
                {
                    string query = @"select * from master.fn_check_meter_replacement(
                                @mtrno,
                                @new_load)";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@mtrno", meternumber);
                    parameters.Add("@new_load", Convert.ToDecimal(changevalue));

                    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                    {
                        dataTable = dataLibrary
                            .SQLGetDataTableAsync(query, parameters)
                            .GetAwaiter()
                            .GetResult();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NSCDashboard] Error: {ex}");
            }

            return dataTable;
        }

        public string SyncMFinAsset(string accountID, string meternumber)
        {
            int identity = -1;
            string sqlQuery = @"UPDATE meterinstallation SET 
                                snctndload = COALESCE(ims.sanctionedload, snctndload), 
                                trffctgry = COALESCE(ims.supplytypecode, trffctgry), 
                                isprepaid = CASE WHEN ims.PrepaidPostpaidflag = '1' THEN true ELSE false END, 
                                rechgamt = COALESCE( ims.prepaidopeningbalance, rechgamt ), 
                                consumername = COALESCE(   ims.consumername, meterinstallation.consumername ), 
                                meteringmode = CASE WHEN ims.NetMeterflag = 'N' THEN 'Fwd' WHEN ims.NetMeterflag = 'Y' THEN 'Net' WHEN ims.NetMeterflag = 'B' THEN 'NetBill' ELSE NULL END, 
                                mf = COALESCE(CAST(ims.multiplyingfactor AS VARCHAR), mf) 
                                FROM (select supplytypecode, sanctionedload, consumername, multiplyingfactor, PrepaidPostpaidflag, prepaidopeningbalance,  NetMeterflag, id as id1, metersrno, sync1, sync1remarks 
                                      from initialmastersync where sync1 = 'RECEIVED' and sync1remarks = 'ASSET' and metersrno = @meternumber and accountid = @accountid limit 1) ims 
                                WHERE meterinstallation.consumno = @accountid  AND meterinstallation.mtrno = @meternumber ";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@accountid", accountID);
            parameters.Add("@meternumber", meternumber);
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }
            return identity.ToString();
        }

        public (bool, string) UpdateInitialMasterOperation(int userID, string AccountId)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add<int>("@userid", userID);
            parameters.Add("@account_id", AccountId.ToString());
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    SuccessResponse data = System.Text.Json.JsonSerializer.Deserialize<SuccessResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("public.proc_initialmastersync", parameters, true)));
                    result = data.IsSuccess;
                    errorMessage = data.Message;

                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }
            }

            return (result, errorMessage);
        }

        public (bool, string) UpdateMultiplyingFactorSync(int userID, string AccountId)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add<int>("@userid", userID);
            parameters.Add("@account_id", AccountId.ToString());
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    SuccessResponse data = System.Text.Json.JsonSerializer.Deserialize<SuccessResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("public.proc_mf_transactionsync", parameters, true)));
                    result = data.IsSuccess;
                    errorMessage = data.Message;

                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }
            }

            return (result, errorMessage);
        }

        public DataTable GetAccountID(string accountid, int tenantID, int userID, bool isDebuggingEnabled = false, string optionalParam = null, string[] transactions = null)
        {
            string query = null;
            if (optionalParam == "PPC")
            {
                query = $@"SELECT 
                     ims.requestid,
                     --to_char(CURRENT_TIMESTAMP, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as requestDateTime,
                     TO_CHAR(DATE_TRUNC('day', conversionDate), 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') AS requestDateTime,
                     ims.accountid as consumerNumber,
                     ims.metersrno as meterNumber,
                     --to_char(cd.conversionDate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as prepaymentstartdate, -- Mapping conversionDate from conversiondetails
                     TO_CHAR(DATE_TRUNC('day', cd.conversionDate), 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') AS prepaymentstartdate,
                     ims.SanctionedLoad,
                     ims.loadunit as sanctionedLoadUnit,
                     ims.SupplyTypeCode as tariffCategory,
                     0.0001 as initialReading, -- Assuming this is default as per the class
                     COALESCE(cd.prepaidOpeningBalance, ims.PrepaidOpeningbalance, 0) as initialBalance, -- Mapping PrepaidOpeningbalance from conversiondetails
                     false as isprivilegeconsumer, -- Default value as false
                     COALESCE(cd.Arrear, ims.arrears, 0) as arrear, -- Mapping arrear from conversiondetails
                     COALESCE(cd.Lpsc, ims.lpsc, 0) as lpsc, -- Mapping lpsc from conversiondetails
                     ims.Greenenergyflag as greenEnergyflag,
                     ims.shuntcapacitorflag as shuntCapacitorflag,
                     ims.edApplicable,
                     ims.netmeterflag,
                     COALESCE(ims.mobilenumber, NULL) as mobileNumber, -- Mapping mobileNumber
                     COALESCE(ims.whatsappnumber, NULL) as whatsAppnumber, -- Mapping whatsAppnumber
                     COALESCE(ims.email, NULL) as emailid, -- Mapping emailid
                     NULL as meterPhase, -- Assuming there's no direct mapping for meterPhase
                     CONCAT(ims.divisioncode, '/', ims.subdivcode, '/', ims.DtrCode) as locationCode, -- Assuming the combination for LocationCode
                     ims.powerloomcount, 
                     ims.param1,
                     CASE 
                        WHEN cd.param2 ~ '^\d{{2}}-\d{{2}}-\d{{4}}$' 
                        THEN TO_CHAR(TO_TIMESTAMP(cd.param2, 'DD-MM-YYYY'), 'YYYY-MM-DD""T""HH24:MI:SS') 
                        ELSE NULL 
                     END as param2,
                     --TO_CHAR(TO_TIMESTAMP(cd.param2, 'DD-MM-YYYY'), 'YYYY-MM-DD""T""HH24:MI:SS') as param2,
                     ims.param3,
                     to_char(ims.customerentrydate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as customerEntrydate,
                     cd.postpaidPrepaidFlag as prepaidpostpaidflag,    
                     ims.consumertype,
                     to_char(ims.fromdate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as temp_fromDate,
                     to_char(ims.todate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as temp_toDate,
                     to_char(ims.offseasonstartdate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as offSeasonstartDate,
                     to_char(ims.offseasonenddate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as offSeasonendDate,
                     ims.offseasonbenifitflag,
                     ims.offseasonviolationcount,
                     ims.offseasonload,
                     ims.offSeasonbenifitFlag, -- Added from JSON mapping
                     ims.offSeasonviolationCount, -- Added from JSON mapping
                     ims.offSeasonload, -- Added from JSON mapping
                     COALESCE(cd.exportUnit) as param3 -- Mapping exportUnit from conversiondetails
                 FROM 
                     InitialMasterSync ims
                 LEFT JOIN 
                     conversiondetails cd 
                 ON 
                     cd.meterNumber = ims.metersrno
                 WHERE cd.transactionId = any(@transactions) ";
            }
            else
            {
                query = $@"SELECT 
              requestid,
              to_char(CURRENT_TIMESTAMP, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as requestDateTime,
              accountid as consumerNumber,
              metersrno as meterNumber,
              to_char(meterInstalldate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as prepaymentstartdate,
              SanctionedLoad,
              loadunit as sanctionedLoadUnit,
              SupplyTypeCode as tariffCategory,
              0 as initialReading, -- Assuming this is default as per the class
              COALESCE(PrepaidOpeningbalance, 0) as initialBalance, -- Mapping initialBalance
              false as isprivilegeconsumer, -- Default value as false
              COALESCE(arrears, 0) as arrear, -- Assuming arrears field represents 'arrear' in the class
              COALESCE(lpsc, 0) as lpsc, -- Default value of lpsc
              Greenenergyflag as greenEnergyflag,
              shuntcapacitorflag as shuntCapacitorflag,
              edApplicable,
              netmeterflag,
              COALESCE(mobilenumber, NULL) as mobileNumber, -- Mapping mobileNumber
              COALESCE(whatsappnumber, NULL) as whatsAppnumber, -- Mapping whatsAppnumber
              COALESCE(email, NULL) as emailid, -- Mapping emailid
              NULL as meterPhase, -- Assuming there's no direct mapping for meterPhase
              CONCAT(divisioncode, '/', subdivcode, '/', DtrCode) as locationCode, -- Assuming the combination for LocationCode
              powerloomcount, 
              param1,
              TO_CHAR(TO_TIMESTAMP(ims.param2, 'DD-MM-YYYY'), 'YYYY-MM-DD""T""HH24:MI:SS') as param2,
              param3,
              to_char(customerentrydate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as customerEntrydate,
              prepaidpostpaidflag,    
              consumertype,
              to_char(fromdate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as temp_fromDate,
              to_char(todate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as temp_toDate,
              to_char(offseasonstartdate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as offSeasonstartDate,
              to_char(offseasonenddate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as offSeasonendDate,
              offseasonbenifitflag,
              offseasonviolationcount,
              offseasonload
              FROM 
                  InitialMasterSync 
              WHERE accountid = @accountid and prepaidpostpaidflag='1' LIMIT 1 ";

            }


            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@accountid", accountid);
            parameters.Add("@transactions", transactions);
            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return dataTable;
        }


        public DataTable GetAccountIDAC(string accountid, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = $@"SELECT 
                        requestid,
                        type,
                        to_char(effectivedate, 'YYYY-MM-DD""T""HH24:MI:SS.MS""Z""') as effectiveDate,
                        accountid,
                        changevalue,
                        meternumber,
                        param1,
                        param2,
                        param3,
                        param4,
                        param5
                    FROM 
                        public.attributechange
                    WHERE 
                        accountid = @accountid
                        order by id desc
                    LIMIT 1";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@accountid", accountid);

            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        public DataTable GetMIShareData()
        {
            string query = @"SELECT
    COALESCE(LPAD(accountid::text, 10, '0'), '') AS accountId,
    COALESCE(oldbadgenumber, '') AS OldBadgeNumber,
    COALESCE(newbadgenumber, '') AS NewBadgeNumber,
    COALESCE(newmetertypecode, '') AS NewMeterTypecode,
    COALESCE(manufacturercode, '') AS ManufacturerCode,
    COALESCE(newmeterserialno, '') AS NewMeterSerialNo,
    COALESCE(netmetering, '') AS NETMetering,
    COALESCE(ratingofmeter, '') AS RatingOfMeter,
    COALESCE(TO_CHAR(meterreplacementdate, 'DD-MM-YYYY'), '') AS MeterReplacementDate,
    COALESCE(finalreadkw, 0) AS FinalReadKW,
    COALESCE(finalreadkwh, 0) AS FinalReadKWH,
    COALESCE(finalreadkvah, 0) AS FinalReadKVAH,
    COALESCE(finalreadkva, 0) AS FinalReadKVA,
    COALESCE(finalreadkwhx, 0) AS FinalReadKWHX,
    COALESCE(finalreadkvhx, 0) AS FinalReadKVHX,
    COALESCE(finalreadkwhe, 0) AS FinalReadKWHE,
    COALESCE(finalreadkv_e, 0) AS ""FinalReadKV-E"",
    COALESCE(initialreadkw, 0) AS initialReadKW,
    COALESCE(initialreadkwh, 0) AS initialReadKWH,
    COALESCE(initialreadkvah, 0) AS initialReadKVAH,
    COALESCE(initialreadkva, 0) AS initialReadKVA,
    COALESCE(initialreadkwhx, 0) AS initialReadKWHX,
    COALESCE(initialreadkvhx, 0) AS initialReadKVHX,
    COALESCE(initialreadkv_e, 0) AS ""initialReadKV-E"",
    COALESCE(initialreadkwhe, 0) AS initialReadKWHE,
    COALESCE(sealingcertificateno, '') AS SealingCertificateNo,
    COALESCE(meterbodysealtype01, '') AS MeterBodySealType,
    COALESCE(meterbodysealnumber01, '') AS MeterBodySealNumber,
    COALESCE(meterboxsealtype01, '') AS MeterBoxSealType,
    COALESCE(meterboxsealnumber01, '') AS MeterBoxSealNumber,
    COALESCE(meterchambersealtype, '') AS MeterChamberSealType,
    COALESCE(meterchambersealnumber, '') AS MeterChamberSealNumber,
    COALESCE(metermanufacturesealtype, '') AS MeterManufactureSealType,
    COALESCE(metermanufacturersealnumber, '') AS MeterManufacturerSealNumber,
    COALESCE(ctchambersealtype, '') AS CTChamberSealType,
    COALESCE(ctchambersealno, '') AS CTChamberSealNo,
    COALESCE(metertpsealtype, '') AS MeterTPSealType,
    COALESCE(metertpsealno, '') AS MeterTPSealNo,
    COALESCE(nicsealtype, '') AS NICSealType,
    COALESCE(nicsealno, '') AS NICSealNo,
    COALESCE(meterctratio, '') AS MeterCTratio,
    COALESCE(meterptratio, '') AS MeterPTratio,
    COALESCE(linectratio, '') AS LineCTRatio,
    COALESCE(lineptratio, '') AS LinePTRatio,
    COALESCE(kvaassessedunits, '') AS KVAAssessedUnits,
    COALESCE(kvahassessedunits, '') AS KVAHAssessedUnits,
    COALESCE(kwassessedunits, '') AS KWAssessedUnits,
    COALESCE(kwhassessedunits, '') AS KWHAssessedUnits,
    COALESCE(prepaidpostpaidflag, '') AS prepaidPostpaidflag,
    COALESCE(oldmeterstatus, '') AS OldMeterStatus,
    COALESCE(district, '') AS District,
    COALESCE(townname, '') AS TownName,
    COALESCE(villagename, '') AS VillageName,
    COALESCE(habitationcode, '') AS HabitationCode,
    COALESCE(amispcode, '') AS AMISPCode,
    COALESCE(meterbodysealtype02, '') AS MeterBodySealType02,
    COALESCE(meterbodysealnumber02, '') AS MeterBodySealNumber02,
    COALESCE(meterboxsealtype02, '') AS MeterBoxSealType02,
    COALESCE(meterboxsealnumber02, '') AS MeterBoxSealNumber02,
    COALESCE(oldmtrcekwht0511, 0) AS oldMtrCEKWhT0511,
    COALESCE(oldmtrcekwht1117, 0) AS oldMtrCEKWhT1117,
    COALESCE(oldmtrcekwht1723, 0) AS oldMtrCEKWhT1723,
    COALESCE(oldmtrcekwht2305, 0) AS oldMtrCEKWhT2305,
    COALESCE(oldmtrcekwht0510, 0) AS oldMtrCEKWhT0510,
    COALESCE(oldmtrcekwht1019, 0) AS oldMtrCEKWhT1019,
    COALESCE(oldmtrcekwht1903, 0) AS oldMtrCEKWhT1903,
    COALESCE(oldmtrcekwht0305, 0) AS oldMtrCEKWhT0305,
    COALESCE(newmtrcekwht0511, 0) AS newMtrCEKWhT0511,
    COALESCE(newmtrcekwht1117, 0) AS newMtrCEKWhT1117,
    COALESCE(newmtrcekwht1723, 0) AS newMtrCEKWhT1723,
    COALESCE(newmtrcekwht2305, '') AS newMtrCEKWhT2305,
    COALESCE(newmtrcekwht0510, 0) AS newMtrCEKWhT0510,
    COALESCE(newmtrcekwht1019, 0) AS newMtrCEKWhT1019,
    COALESCE(newmtrcekwht1903, 0) AS newMtrCEKWhT1903,
    COALESCE(newmtrcekwht0305, 0) AS newMtrCEKWhT0305,
    COALESCE(oldmtrcekvaht0511, 0) AS oldMtrCEKVAhT0511,
    COALESCE(oldmtrcekvah1117, 0) AS oldMtrCEKVAh1117,
    COALESCE(oldmtrcekvaht1723, 0) AS oldMtrCEKVAhT1723,
    COALESCE(oldmtrcekvaht2305, 0) AS oldMtrCEKVAhT2305,
    COALESCE(oldmtrcekvaht0510, 0) AS oldMtrCEKVAhT0510,
    COALESCE(oldmtrcekvah1019, 0) AS oldMtrCEKVAh1019,
    COALESCE(oldmtrcekvaht1903, 0) AS oldMtrCEKVAhT1903,
    COALESCE(oldmtrcekvaht0305, 0) AS oldMtrCEKVAhT0305,
    COALESCE(newmtrcekvaht0511, 0) AS newMtrCEKVAhT0511,
    COALESCE(newmtrcekvah1117, 0) AS newMtrCEKVAh1117,
    COALESCE(newmtrcekvaht1723, 0) AS newMtrCEKVAhT1723,
    COALESCE(newmtrcekvaht2305, 0) AS newMtrCEKVAhT2305,
    COALESCE(newmtrcekvaht0510, 0) AS newMtrCEKVAhT0510,
    COALESCE(newmtrcekvah1019, 0) AS newMtrCEKVAh1019,
    COALESCE(newmtrcekvaht1903, 0) AS newMtrCEKVAhT1903,
    COALESCE(newmtrcekvaht0305, 0) AS newMtrCEKVAhT0305,
    COALESCE(oldmtrcekvaht0618, 0) AS oldMtrCEKVAhT0618,
    COALESCE(oldmtrcekvaht1806, 0) AS oldMtrCEKVAhT1806,
    COALESCE(oldmtrcekvaht0617, 0) AS oldMtrCEKVAhT0617,
    COALESCE(oldmtrcekvaht1722, 0) AS oldMtrCEKVAhT1722,
    COALESCE(oldmtrcekvaht2206, 0) AS oldMtrCEKVAhT2206,
    COALESCE(assessedunitskvaht0511, 0) AS AssessedUnitsKVAhT0511,
    COALESCE(assessedunitskvah1117, 0) AS AssessedUnitsKVAh1117,
    COALESCE(assessedunitskvaht1723, 0) AS AssessedUnitsKVAhT1723,
    COALESCE(assessedunitskvaht2305, 0) AS AssessedUnitsKVAhT2305,
    COALESCE(assessedunitskvaht0510, 0) AS AssessedUnitsKVAhT0510,
    COALESCE(assessedunitskvaht1019, 0) AS AssessedUnitsKVAhT1019,
    COALESCE(assessedunitskvaht1903, 0) AS AssessedUnitsKVAhT1903,
    COALESCE(assessedunitskvaht0305, 0) AS AssessedUnitsKVAhT0305,
    COALESCE(assessedunitskwht0511, 0) AS AssessedUnitsKWhT0511,
    COALESCE(assessedunitskwh1117, 0) AS AssessedUnitsKWh1117,
    COALESCE(assessedunitskwht1723, 0) AS AssessedUnitsKWhT1723,
    COALESCE(assessedunitskwht2305, 0) AS AssessedUnitsKWhT2305,
    COALESCE(assessedunitskwht0510, 0) AS AssessedUnitsKWhT0510,
    COALESCE(assessedunitskwht1019, 0) AS AssessedUnitsKWhT1019,
    COALESCE(assessedunitskwht1903, 0) AS AssessedUnitsKWhT1903,
    COALESCE(assessedunitskwht0305, 0) AS AssessedUnitsKWhT0305,
    COALESCE(assessedunitskvaht0618, 0) AS AssessedUnitsKVAhT0618,
    COALESCE(assesedunitskvaht1806, 0) AS AssesedUnitsKVAhT1806,
    COALESCE(assessedunitskvaht0617, 0) AS AssessedUnitsKVAhT0617,
    COALESCE(assessedunitskvaht1722, 0) AS AssessedUnitsKVAhT1722,
    COALESCE(assessedunitskvaht2206, 0) AS AssessedUnitsKVAhT2206,
    COALESCE(oacekwht0511, 0) AS OACEKWhT0511,
    COALESCE(oacekwht1117, 0) AS OACEKWhT1117,
    COALESCE(oacekwht1723, 0) AS OACEKWhT1723,
    COALESCE(oacekwht2305, 0) AS OACEKWhT2305,
    COALESCE(oacekwht0510, 0) AS OACEKWhT0510,
    COALESCE(oacekwht1019, 0) AS OACEKWhT1019,
    COALESCE(oacekwht1903, 0) AS OACEKWhT1903,
    COALESCE(oacekwht0305, 0) AS OACEKWhT0305,
    COALESCE(oacekvaht0511, 0) AS OACEKVAhT0511,
    COALESCE(oacekvah1117, 0) AS OACEKVAh1117,
    COALESCE(oacekvaht1723, 0) AS OACEKVAhT1723,
    COALESCE(oacekvaht2305, 0) AS OACEKVAhT2305,
    COALESCE(oacekvaht0510, 0) AS OACEKVAhT0510,
    COALESCE(oacekvah1019, 0) AS OACEKVAh1019,
    COALESCE(oacekvaht1903, 0) AS OACEKVAhT1903,
    COALESCE(oacekvaht0305, 0) AS OACEKVAhT0305,
    COALESCE(oakwhx, 0) AS OAKWHX,
    COALESCE(oakvhx, 0) AS OAKVHX,
    COALESCE(oakwhe, 0) AS OAKWHE,
    COALESCE(oakv_e, 0) AS ""OAKV-E"",
	COALESCE(oakva, 0) AS OAKVA,
	COALESCE(oakvah, 0) AS OAKVAH,
    COALESCE(oakwh, 0) AS OAKWH,
    COALESCE(oakw, 0) AS OAKW,
    COALESCE(openaccess, '') AS openAccess
FROM initialmaster
                    WHERE syncrequired = true 
                      AND syncremarks = 'Meter Installation'";
            ParameterCollection parameters = new ParameterCollection();
            //parameters.Add("@requestid", requestid);
            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return dataTable;
        }

        public void BulkExportInitialMasterStatus(string fileName, List<string> meterList)
        {
            try
            {
                if (meterList == null || meterList.Count == 0)
                    return;

                string meterCsv = string.Join(",", meterList.Select(x => $"'{x}'"));

                String sqlQuery = $@"UPDATE Initialmaster SET syncrequired = false, syncremarks='Export CSV Successful', updatedate=now(), mcofilename = @filename Where newbadgenumber IN ({meterCsv}) and syncrequired=true and syncremarks='Meter Installation' ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@filename", fileName);
                //parameters.Add("@requestid", RequestId.ToLower());
                //parameters.Add<DateTime>("@updatedate", DateTime.Now);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DB Error: {ex.Message}");
                throw;
            }
        }
        //Version 1.17 SM to SM
        public DataTable GetMISMtoSMShareData()
        {
            string query = @" 
                    SELECT 
                    accountid AS ""accountid"",
                    oldbadgenumber AS ""oldbadgenumber"",
                    newbadgenumber AS ""newbadgenumber"",
                    newmetertypecode AS ""newmetertypecode"",
                    manufacturercode AS ""manufacturercode"",
                    newmeterserialno AS ""newmeterserialno"",
                    netmetering AS ""netmetering"",
                    ratingofmeter AS ""ratingofmeter"",
                    TO_CHAR(meterreplacementdate, 'DD-MM-YYYY') AS ""meterreplacementdate"",
                    
                    finalreadkw AS ""finalreadkw"",
                    finalreadkwh AS ""finalreadkwh"",
                    finalreadkvah AS ""finalreadkvah"",
                    finalreadkva AS ""finalreadkva"",
                    finalreadkwhx AS ""finalreadkwhx"",
                    finalreadkvhx AS ""finalreadkvhx"",
                    finalreadkwhe AS ""finalreadkwhe"",
                    finalreadkv_e AS ""finalreadkv-e"",
                    
                    initialreadkw AS ""initialreadkw"",
                    initialreadkwh AS ""initialreadkwh"",
                    initialreadkvah AS ""initialreadkvah"",
                    initialreadkva AS ""initialreadkva"",
                    initialreadkwhx AS ""initialreadkwhx"",
                    initialreadkvhx AS ""initialreadkvhx"",
                    initialreadkv_e AS ""initialreadkv-e"",
                    initialreadkwhe AS ""initialreadkwhe"",
                    
                    sealingcertificateno AS ""sealingcertificateno"",
                    meterbodysealtype AS ""meterbodysealtype"",
                    meterbodysealnumber AS ""meterbodysealnumber"",
                    meterboxsealtype AS ""meterboxsealtype"",
                    meterboxsealnumber AS ""meterboxsealnumber"",
                    meterchambersealtype AS ""meterchambersealtype"",
                    meterchambersealnumber AS ""meterchambersealnumber"",
                    metermanufacturesealtype AS ""metermanufacturesealtype"",
                    metermanufacturersealnumber AS ""metermanufacturersealnumber"",
                    ctchambersealtype AS ""ctchambersealtype"",
                    ctchambersealno AS ""ctchambersealno"",
                    metertpsealtype AS ""metertpsealtype"",
                    metertpsealno AS ""metertpsealno"",
                    nicsealtype AS ""nicsealtype"",
                    nicsealno AS ""nicsealno"",
                    
                    meterctratio AS ""meterctratio"",
                    meterptratio AS ""meterptratio"",
                    linectratio AS ""linectratio"",
                    lineptratio AS ""lineptratio"",
                    
                    kvaassessedunits AS ""kvaassessedunits"",
                    kvahassessedunits AS ""kvahassessedunits"",
                    kwassessedunits AS ""kwassessedunits"",
                    kwhassessedunits AS ""kwhassessedunits"",
                    
                    prepaidpostpaidflag AS ""prepaidpostpaidflag"",
                    oldmeterstatus AS ""oldmeterstatus"",
                    
                    district AS ""district"",
                    townname AS ""townname"",
                    villagename AS ""villagename"",
                    habitationcode AS ""habitationcode"",
                    amispcode AS ""amispcode"",
                    
                    meterbodysealtype02 AS ""meterbodysealtype02"",
                    meterbodysealnumber02 AS ""meterbodysealnumber02"",
                    meterboxsealtype02 AS ""meterboxsealtype02"",
                    meterboxsealnumber02 AS ""meterboxsealnumber02"",

                    oldmtrcekwht0511 AS ""oldmtrcekwht0511"",
                    oldmtrcekwht1117 AS ""oldmtrcekwht1117"",
                    oldmtrcekwht1723 AS ""oldmtrcekwht1723"",
                    oldmtrcekwht2305 AS ""oldmtrcekwht2305"",
                    oldmtrcekwht0510 AS ""oldmtrcekwht0510"",
                    oldmtrcekwht1019 AS ""oldmtrcekwht1019"",
                    oldmtrcekwht1903 AS ""oldmtrcekwht1903"",
                    oldmtrcekwht0305 AS ""oldmtrcekwht0305"",

                    newmtrcekwht0511 AS ""newmtrcekwht0511"",
                    newmtrcekwht1117 AS ""newmtrcekwht1117"",
                    newmtrcekwht1723 AS ""newmtrcekwht1723"",
                    newmtrcekwht2305 AS ""newmtrcekwht2305"",
                    newmtrcekwht0510 AS ""newmtrcekwht0510"",
                    newmtrcekwht1019 AS ""newmtrcekwht1019"",
                    newmtrcekwht1903 AS ""newmtrcekwht1903"",
                    newmtrcekwht0305 AS ""newmtrcekwht0305"",

                    oldmtrcekvaht0511 AS ""oldmtrcekvaht0511"",
                    oldmtrcekvah1117 AS ""oldmtrcekvah1117"",
                    oldmtrcekvaht1723 AS ""oldmtrcekvaht1723"",
                    oldmtrcekvaht2305 AS ""oldmtrcekvaht2305"",
                    oldmtrcekvaht0510 AS ""oldmtrcekvaht0510"",
                    oldmtrcekvah1019 AS ""oldmtrcekvah1019"",
                    oldmtrcekvaht1903 AS ""oldmtrcekvaht1903"",
                    oldmtrcekvaht0305 AS ""oldmtrcekvaht0305"",

                    newmtrcekvaht0511 AS ""newmtrcekvaht0511"",
                    newmtrcekvah1117 AS ""newmtrcekvah1117"",
                    newmtrcekvaht1723 AS ""newmtrcekvaht1723"",
                    newmtrcekvaht2305 AS ""newmtrcekvaht2305"",
                    newmtrcekvaht0510 AS ""newmtrcekvaht0510"",
                    newmtrcekvah1019 AS ""newmtrcekvah1019"",
                    newmtrcekvaht1903 AS ""newmtrcekvaht1903"",
                    newmtrcekvaht0305 AS ""newmtrcekvaht0305"",

                    oldmtrcekvaht0618 AS ""oldmtrcekvaht0618"",
                    oldmtrcekvaht1806 AS ""oldmtrcekvaht1806"",
                    oldmtrcekvaht0617 AS ""oldmtrcekvaht0617"",
                    oldmtrcekvaht1722 AS ""oldmtrcekvaht1722"",
                    oldmtrcekvaht2206 AS ""oldmtrcekvaht2206"",

                    assessedunitskvaht0511 AS ""assessedunitskvaht0511"",
                    assessedunitskvah1117 AS ""assessedunitskvah1117"",
                    assessedunitskvaht1723 AS ""assessedunitskvaht1723"",
                    assessedunitskvaht2305 AS ""assessedunitskvaht2305"",
                    assessedunitskvaht0510 AS ""assessedunitskvaht0510"",
                    assessedunitskvaht1019 AS ""assessedunitskvaht1019"",
                    assessedunitskvaht1903 AS ""assessedunitskvaht1903"",
                    assessedunitskvaht0305 AS ""assessedunitskvaht0305"",

                    assessedunitskwht0511 AS ""assessedunitskwht0511"",
                    assessedunitskwh1117 AS ""assessedunitskwh1117"",
                    assessedunitskwht1723 AS ""assessedunitskwht1723"",
                    assessedunitskwht2305 AS ""assessedunitskwht2305"",
                    assessedunitskwht0510 AS ""assessedunitskwht0510"",
                    assessedunitskwht1019 AS ""assessedunitskwht1019"",
                    assessedunitskwht1903 AS ""assessedunitskwht1903"",
                    assessedunitskwht0305 AS ""assessedunitskwht0305"",

                    assessedunitskvaht0618 AS ""assessedunitskvaht0618"",
                    assesedunitskvaht1806 AS ""assesedunitskvaht1806"",
                    assessedunitskvaht0617 AS ""assessedunitskvaht0617"",
                    assessedunitskvaht1722 AS ""assessedunitskvaht1722"",
                    assessedunitskvaht2206 AS ""assessedunitskvaht2206"",

                    oacekwht0511 AS ""oacekwht0511"",
                    oacekwht1117 AS ""oacekwht1117"",
                    oacekwht1723 AS ""oacekwht1723"",
                    oacekwht2305 AS ""oacekwht2305"",
                    oacekwht0510 AS ""oacekwht0510"",
                    oacekwht1019 AS ""oacekwht1019"",
                    oacekwht1903 AS ""oacekwht1903"",
                    oacekwht0305 AS ""oacekwht0305"",

                    oacekvaht0511 AS ""oacekvaht0511"",
                    oacekvah1117 AS ""oacekvah1117"",
                    oacekvaht1723 AS ""oacekvaht1723"",
                    oacekvaht2305 AS ""oacekvaht2305"",
                    oacekvaht0510 AS ""oacekvaht0510"",
                    oacekvah1019 AS ""oacekvah1019"",
                    oacekvaht1903 AS ""oacekvaht1903"",
                    oacekvaht0305 AS ""oacekvaht0305"",

                    oakwhx AS ""oakwhx"",
                    oakvhx AS ""oakvhx"",
                    oakwhe AS ""oakwhe"",
                    oakv_e AS ""oakv-e"",
                    oakva AS ""oakva"",
                    oakvah AS ""oakvah"",
                    oakwh AS ""oakwh"",
                    oakw AS ""oakw"",
                    openaccess AS ""openaccess""
            
                    FROM public.initialmastersm
                    WHERE syncrequired = true 
                    AND syncremarks = 'Meter Installation'";
            ParameterCollection parameters = new ParameterCollection();
            //parameters.Add("@requestid", requestid);
            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return dataTable;
        }

        public void BulkExportInitialMasterSMStatus(string fileName, List<string> meterList)
        {
            try
            {
                if (meterList == null || meterList.Count == 0)
                    return;

                string meterCsv = string.Join(",", meterList.Select(x => $"'{x}'"));

                String sqlQuery = $@"UPDATE InitialmasterSM SET syncrequired = false, syncremarks='Export CSV Successful', updatedate=now(), mcofilename = @filename Where newbadgenumber IN ({meterCsv}) and syncrequired=true and syncremarks='Meter Installation' ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@filename", fileName);
                //parameters.Add("@requestid", RequestId.ToLower());
                //parameters.Add<DateTime>("@updatedate", DateTime.Now);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
                return;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DB Error: {ex.Message}");
                throw;
            }
        }
        public DataTable GetConsumerRegistrations(List<string> RegisterIDs)
        {
            string query = $@"SELECT accountid FROM initialmastersync where Status = 'RECEIVED' ";

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            return dataTable;

        }
        public void UpdateInitialMasterSyncStatusWithOtherSystem(string accountId, int userID, string status, string response)
        {
            String sqlQuery;
            ParameterCollection parameters = new ParameterCollection();
            try
            {
                if (status.Equals("SPM", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, status = @update, statusremarks = @response WHERE lower(accountid) = @accountId ";
                    parameters.Add("@response", response);
                    parameters.Add("@update", response == "200" ? "UPDATED" : "RECEIVED");
                }
                else if (status.Equals("SPM-AC", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, sync3 = @update, sync3remarks = @response WHERE lower(accountid) = @accountId ";
                    parameters.Add("@response", response);
                    parameters.Add("@update", response == "200" ? "UPDATED" : "RECEIVED");
                }
                else if (status.Equals("ASSET", StringComparison.OrdinalIgnoreCase))
                {

                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, sync1 = 'UPDATED', sync1remarks = 'ASSET' WHERE lower(accountid) = @accountId ";
                }
                else if (status.Equals("CONSUMER", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, sync2 = 'UPDATED', sync2remarks = 'CONSUMER' WHERE lower(accountid) = @accountId ";
                }
                else
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, status = 'UPDATED' WHERE lower(accountid) = @accountId ";
                }

                parameters.Add("@accountId", accountId.ToLower());
                parameters.Add<DateTime>("@updatedate", DateTime.Now);
                parameters.Add("@updateby", userID);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
                return;
            }
            catch (Exception ex)
            {
                // Update remarks to indicate failure
                try
                {
                    if (status.Equals("SPM", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'SPM:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    else if (status.Equals("ASSET", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersync SET sync1 = 'ASSET:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    else if (status.Equals("CONSUMER", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersync SET sync2 = 'CONSUMER:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    else
                    {
                        sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    //sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    ParameterCollection errorParameters = new ParameterCollection();
                    errorParameters.Add("@error", ex.Message); // Error message
                    errorParameters.Add("@accountId", accountId.ToLower());
                    errorParameters.Add<DateTime>("@updatedate", DateTime.Now);
                    errorParameters.Add("@updateby", userID);

                    // Execute error update query
                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        dataLibrary.SQLExecuteNonQuery(sqlQuery, errorParameters, true);
                    }
                }
                catch (Exception)
                {
                    // Log inner exception (optional)
                    // Log(innerEx);
                }
            }
        }

        public async Task UpdateInitialMasterSyncStatusWithOtherSystemAsync(string accountId, int userID, string status, string response)
        {
            String sqlQuery;
            ParameterCollection parameters = new ParameterCollection();
            try
            {
                if (status.Equals("SPM", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, status = @update, statusremarks = @response WHERE lower(accountid) = @accountId ";
                    parameters.Add("@response", response);
                    parameters.Add("@update", response == "200" ? "UPDATED" : "RECEIVED");
                }
                else if (status.Equals("SPM-AC", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, sync3 = @update, sync3remarks = @response WHERE lower(accountid) = @accountId ";
                    parameters.Add("@response", response);
                    parameters.Add("@update", response == "200" ? "UPDATED" : "RECEIVED");
                }
                else if (status.Equals("ASSET", StringComparison.OrdinalIgnoreCase))
                {

                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, sync1 = 'UPDATED', sync1remarks = 'ASSET' WHERE lower(accountid) = @accountId ";
                }
                else if (status.Equals("CONSUMER", StringComparison.OrdinalIgnoreCase))
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, sync2 = 'UPDATED', sync2remarks = 'CONSUMER' WHERE lower(accountid) = @accountId ";
                }
                else
                {
                    sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @updateby, status = 'UPDATED' WHERE lower(accountid) = @accountId ";
                }

                parameters.Add("@accountId", accountId.ToLower());
                parameters.Add<DateTime>("@updatedate", DateTime.Now);
                parameters.Add("@updateby", userID);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
                return;
            }
            catch (Exception ex)
            {
                // Update remarks to indicate failure
                try
                {
                    if (status.Equals("SPM", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'SPM:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    else if (status.Equals("ASSET", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersync SET sync1 = 'ASSET:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    else if (status.Equals("CONSUMER", StringComparison.OrdinalIgnoreCase))
                    {
                        sqlQuery = @"UPDATE initialmastersync SET sync2 = 'CONSUMER:Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    else
                    {
                        sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    }
                    //sqlQuery = @"UPDATE initialmastersync SET statusremarks = 'Failed: @error', updatedate = @updatedate, updateby = @updateby WHERE lower(accountid) = @accountId";
                    ParameterCollection errorParameters = new ParameterCollection();
                    errorParameters.Add("@error", ex.Message); // Error message
                    errorParameters.Add("@accountId", accountId.ToLower());
                    errorParameters.Add<DateTime>("@updatedate", DateTime.Now);
                    errorParameters.Add("@updateby", userID);

                    // Execute error update query
                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, errorParameters, true);
                    }
                }
                catch (Exception)
                {
                    // Log inner exception (optional)
                    // Log(innerEx);
                }
            }
        }

        #endregion UPPCL

        #region MSEDCL
        //public string AddInitialMaster_MSEDCL(InitialMaster_MSEDCL installationDetails, int tenantID, int userID)
        //{
        //    int identity = -1;
        //    string sqlQuery = @"INSERT INTO initialmaster_msedcl(request_id, bu, ss_no, fed_no, dtc_code, feeder_dtc_meter_flag, add_replace_flag, ctpt_flag, meter_reference, meter_type_id, mf, digits, install_date, initial_reading_imp, initial_reading_exp, initial_reading_date, scheme_code, scheme_name, seal_details, meter_phase_id, meter_amp, lab_no, testing_date, received_date, created_by, created_date, updated_by, updated_date, install_by, from_bu, to_bu, from_town_id, to_town_id, meter_ct_ratio_num, meter_ct_ratio_den, meter_pt_ratio_num, meter_pt_ratio_den, import_export, meter_at_ehvside, meter_install_from, unit_of_measurement, check_meter_flag, within_guarantee, reusable_meter, source, remarks, material_code, emf, connected_pt_ratio_num, connected_pt_ratio_den, connected_ct_ratio_num, connected_ct_ratio_den, old_meter_reference, replaced_date, reading_at_disconn_imp, reading_at_disconn_exp, assessment_imp, assessment_exp, consumption_at_disconn_imp, consumption_at_disconn_exp, replaced_by_reference, replacement_reason, meter_status_at_disconn, old_connected_pt_ratio_num, old_connected_pt_ratio_den, old_connected_ct_ratio_num, old_connected_ct_ratio_den, old_calculated_mf, ct_replaced_by, ct_replaced_date, status)
        //                VALUES (@request_id,@bu,@ss_no,@fed_no,@dtc_code,@feeder_dtc_meter_flag,@add_replace_flag,@ctpt_flag,@meter_reference,@meter_type_id,@mf,@digits,@install_date,@initial_reading_imp,@initial_reading_exp,@initial_reading_date,@scheme_code,@scheme_name,@seal_details,@meter_phase_id,@meter_amp,@lab_no,@testing_date,@received_date,@created_by,@created_date,@updated_by,@updated_date,@install_by,@from_bu,@to_bu,@from_town_id,@to_town_id,@meter_ct_ratio_num,@meter_ct_ratio_den,@meter_pt_ratio_num,@meter_pt_ratio_den,@import_export,@meter_at_ehvside,@meter_install_from,@unit_of_measurement,@check_meter_flag,@within_guarantee,@reusable_meter,@source,@remarks,@material_code,@emf,@connected_pt_ratio_num,@connected_pt_ratio_den,@connected_ct_ratio_num,@connected_ct_ratio_den,@old_meter_reference,@replaced_date,@reading_at_disconn_imp,@reading_at_disconn_exp,@assessment_imp,@assessment_exp,@consumption_at_disconn_imp,@consumption_at_disconn_exp,@replaced_by_reference,@replacement_reason,@meter_status_at_disconn,@old_connected_pt_ratio_num,@old_connected_pt_ratio_den,@old_connected_ct_ratio_num,@old_connected_ct_ratio_den,@old_calculated_mf,@ct_replaced_by,@ct_replaced_date,@status)";

        //    ParameterCollection parameters = new ParameterCollection();

        //    parameters.Add("@request_id", installationDetails.REQUEST_ID);
        //    parameters.Add("@bu", installationDetails.BU);
        //    parameters.Add("@ss_no", installationDetails.SS_NO);
        //    parameters.Add("@fed_no", installationDetails.FED_NO);
        //    parameters.Add("@dtc_code", installationDetails.DTC_CODE);
        //    parameters.Add("@feeder_dtc_meter_flag", installationDetails.FEEDER_DTC_METER_FLAG);
        //    parameters.Add("@add_replace_flag", installationDetails.ADD_REPLACE_FLAG);
        //    parameters.Add("@ctpt_flag", installationDetails.CTPT_FLAG);
        //    parameters.Add("@meter_reference", installationDetails.METER_REFERENCE);
        //    parameters.Add<Int64>("@meter_type_id", Convert.ToInt64(installationDetails.METER_TYPE_ID));
        //    parameters.Add<Int64>("@mf", Convert.ToInt64(installationDetails.MF));
        //    parameters.Add<Int64>("@digits", Convert.ToInt64(installationDetails.DIGITS));
        //    parameters.Add<DateTime>("@install_date", installationDetails.INSTALL_DATE);
        //    parameters.Add<Int64>("@initial_reading_imp", Convert.ToInt64(installationDetails.INITIAL_READING_IMP));
        //    parameters.Add<Int64>("@initial_reading_exp", Convert.ToInt64(installationDetails.INITIAL_READING_EXP));
        //    parameters.Add<DateTime>("@initial_reading_date", installationDetails.INITIAL_READING_DATE);
        //    parameters.Add("@scheme_code", installationDetails.SCHEME_CODE);
        //    parameters.Add("@scheme_name", installationDetails.SCHEME_NAME);
        //    parameters.Add("@seal_details", installationDetails.SEAL_DETAILS);
        //    parameters.Add<Int64>("@meter_phase_id", Convert.ToInt64(installationDetails.METER_PHASE_ID));
        //    parameters.Add<Int64>("@meter_amp", Convert.ToInt64(installationDetails.METER_AMP));
        //    parameters.Add("@lab_no", installationDetails.LAB_NO);
        //    parameters.Add<DateTime>("@testing_date", installationDetails.TESTING_DATE);
        //    parameters.Add<DateTime>("@received_date", installationDetails.RECEIVED_DATE);
        //    parameters.Add("@created_by", installationDetails.CREATED_BY);
        //    parameters.Add<DateTime>("@created_date", installationDetails.CREATED_DATE);
        //    parameters.Add("@updated_by", installationDetails.UPDATED_BY);
        //    parameters.Add<DateTime>("@updated_date", installationDetails.UPDATED_DATE);
        //    parameters.Add("@install_by", installationDetails.INSTALL_BY);
        //    parameters.Add("@from_bu", installationDetails.FROM_BU);
        //    parameters.Add("@to_bu", installationDetails.TO_BU);
        //    parameters.Add("@from_town_id", installationDetails.FROM_TOWN_ID);
        //    parameters.Add("@to_town_id", installationDetails.TO_TOWN_ID);
        //    parameters.Add<Int64>("@meter_ct_ratio_num", Convert.ToInt64(installationDetails.METER_CT_RATIO_NUM));
        //    parameters.Add<Int64>("@meter_ct_ratio_den", Convert.ToInt64(installationDetails.METER_CT_RATIO_DEN));
        //    parameters.Add<Int64>("@meter_pt_ratio_num", Convert.ToInt64(installationDetails.METER_PT_RATIO_NUM));
        //    parameters.Add<Int64>("@meter_pt_ratio_den", Convert.ToInt64(installationDetails.METER_PT_RATIO_DEN));
        //    parameters.Add("@import_export", installationDetails.IMPORT_EXPORT);
        //    parameters.Add("@meter_at_ehvside", installationDetails.METER_AT_EHVSIDE);
        //    parameters.Add("@meter_install_from", installationDetails.METER_INSTALL_FROM);
        //    parameters.Add("@unit_of_measurement", installationDetails.UNIT_OF_MEASUREMENT);
        //    parameters.Add("@check_meter_flag", installationDetails.CHECK_METER_FLAG);
        //    parameters.Add("@within_guarantee", installationDetails.WITHIN_GUARANTEE);
        //    parameters.Add("@reusable_meter", installationDetails.REUSABLE_METER);
        //    parameters.Add("@source", installationDetails.SOURCE);
        //    parameters.Add("@remarks", installationDetails.REMARKS);
        //    parameters.Add("@material_code", installationDetails.MATERIAL_CODE);
        //    parameters.Add<Int64>("@emf", Convert.ToInt64(installationDetails.EMF));
        //    parameters.Add<Int64>("@connected_pt_ratio_num", Convert.ToInt64(installationDetails.CONNECTED_PT_RATIO_NUM));
        //    parameters.Add<Int64>("@connected_pt_ratio_den", Convert.ToInt64(installationDetails.CONNECTED_PT_RATIO_DEN));
        //    parameters.Add<Int64>("@connected_ct_ratio_num", Convert.ToInt64(installationDetails.CONNECTED_CT_RATIO_NUM));
        //    parameters.Add<Int64>("@connected_ct_ratio_den", Convert.ToInt64(installationDetails.CONNECTED_CT_RATIO_DEN));
        //    parameters.Add("@old_meter_reference", installationDetails.OLD_METER_REFERENCE);
        //    parameters.Add<DateTime>("@replaced_date", installationDetails.REPLACED_DATE);
        //    parameters.Add<Int64>("@reading_at_disconn_imp", Convert.ToInt64(installationDetails.READING_AT_DISCONN_IMP));
        //    parameters.Add<Int64>("@reading_at_disconn_exp", Convert.ToInt64(installationDetails.READING_AT_DISCONN_EXP));
        //    parameters.Add<Int64>("@assessment_imp", Convert.ToInt64(installationDetails.ASSESSMENT_IMP));
        //    parameters.Add<Int64>("@assessment_exp", Convert.ToInt64(installationDetails.ASSESSMENT_EXP));
        //    parameters.Add<Int64>("@consumption_at_disconn_imp", Convert.ToInt64(installationDetails.CONSUMPTION_AT_DISCONN_IMP));
        //    parameters.Add<Int64>("@consumption_at_disconn_exp", Convert.ToInt64(installationDetails.CONSUMPTION_AT_DISCONN_EXP));
        //    parameters.Add("@replaced_by_reference", installationDetails.REPLACED_BY_REFERENCE);
        //    parameters.Add("@replacement_reason", installationDetails.REPLACEMENT_REASON);
        //    parameters.Add<Int64>("@meter_status_at_disconn", Convert.ToInt64(installationDetails.METER_STATUS_AT_DISCONN));
        //    parameters.Add<Int64>("@old_connected_pt_ratio_num", Convert.ToInt64(installationDetails.OLD_CONNECTED_PT_RATIO_NUM));
        //    parameters.Add<Int64>("@old_connected_pt_ratio_den", Convert.ToInt64(installationDetails.OLD_CONNECTED_PT_RATIO_DEN));
        //    parameters.Add<Int64>("@old_connected_ct_ratio_num", Convert.ToInt64(installationDetails.OLD_CONNECTED_CT_RATIO_NUM));
        //    parameters.Add<Int64>("@old_connected_ct_ratio_den", Convert.ToInt64(installationDetails.OLD_CONNECTED_CT_RATIO_DEN));
        //    parameters.Add<Int64>("@old_calculated_mf", Convert.ToInt64(installationDetails.OLD_CALCULATED_MF));
        //    parameters.Add("@ct_replaced_by", installationDetails.CT_REPLACED_BY);
        //    parameters.Add<DateTime>("@ct_replaced_date", installationDetails.CT_REPLACED_DATE);
        //    parameters.Add("@status", "WFM");
        //    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        //    {
        //        identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
        //    }
        //    //if (identity > 0)
        //    //{
        //    //    PostInstallationOpration(installationDetails, updateStatus, tenantID, userID);
        //    //}
        //    return identity.ToString();
        //}
        public DataTable GetConsumerRegistrations_MSEDCL(List<string> RegisterIDs)
        {
            string query = $@"SELECT request_id FROM initialmaster_msedcl where Status = 'RECIEVED' ";

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }
            return dataTable;
        }
        public void UpdateInitialMasterSyncStatusWithMSEDCL(string RequestId, int userID)
        {
            try
            {
                String sqlQuery = $@"UPDATE Initialmaster_MSEDCL SET status = 'UPDATED' WHERE lower(request_id) = @requestid ";
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@requestid", RequestId.ToLower());
                //parameters.Add<DateTime>("@updatedate", DateTime.Now);
                //parameters.Add("@updateby", userID);
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
                return;
            }
            catch (Exception)
            {
            }
        }
        public DataTable GetRequestID_MSEDCL(string requestid)
        {
            string query = null;
            ParameterCollection parameters = new ParameterCollection();

            if (string.IsNullOrEmpty(requestid))
            {
                query = $@"SELECT request_id, bu, ss_no, fed_no, dtc_code, feeder_dtc_meter_flag, add_replace_flag, ctpt_flag, meter_reference, meter_type_id, mf, digits, install_date, initial_reading, initial_reading_date, scheme_code, scheme_name, seal_details, meter_phase_id, meter_amp, lab_no, testing_date, received_date, created_by, created_date, updated_by, updated_date, install_by, from_bu, to_bu, from_town_id, to_town_id, meter_ct_ratio_num, meter_ct_ratio_den, meter_pt_ratio_num, meter_pt_ratio_den, import_export, meter_at_ehvside, meter_install_from, unit_of_measurement, check_meter_flag, within_guarantee, reusable_meter, source, remarks, material_code, emf, connected_pt_ratio_num, connected_pt_ratio_den, connected_ct_ratio_num, connected_ct_ratio_den, old_meter_reference, replaced_date, reading_at_disconn, consumption_at_disconn, replaced_by_reference, replacement_reason, meter_status_at_disconn, old_connected_pt_ratio_num, old_connected_pt_ratio_den, old_connected_ct_ratio_num, old_connected_ct_ratio_den, old_calculated_mf, ct_replaced_by, ct_replaced_date FROM  Initialmaster_MSEDCL where status='RECIEVED' ";
            }
            else
            {
                query = $@"SELECT request_id, bu, ss_no, fed_no, dtc_code, feeder_dtc_meter_flag, add_replace_flag, ctpt_flag, meter_reference, meter_type_id, mf, digits, install_date, initial_reading, initial_reading_date, scheme_code, scheme_name, seal_details, meter_phase_id, meter_amp, lab_no, testing_date, received_date, created_by, created_date, updated_by, updated_date, install_by, from_bu, to_bu, from_town_id, to_town_id, meter_ct_ratio_num, meter_ct_ratio_den, meter_pt_ratio_num, meter_pt_ratio_den, import_export, meter_at_ehvside, meter_install_from, unit_of_measurement, check_meter_flag, within_guarantee, reusable_meter, source, remarks, material_code, emf, connected_pt_ratio_num, connected_pt_ratio_den, connected_ct_ratio_num, connected_ct_ratio_den, old_meter_reference, replaced_date, reading_at_disconn, consumption_at_disconn, replaced_by_reference, replacement_reason, meter_status_at_disconn, old_connected_pt_ratio_num, old_connected_pt_ratio_den, old_connected_ct_ratio_num, old_connected_ct_ratio_den, old_calculated_mf, ct_replaced_by, ct_replaced_date FROM  Initialmaster_MSEDCL where status='RECIEVED' AND request_id=@requestid ";
                parameters.Add("@requestid", requestid);

            }
            DataTable dataTable = null;
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return dataTable;
        }

        public string UpdatePN33ConsumerAssets(PN33ConsumerSync consumerDetails, string consumerNo)
        {
            int rowsUpdated = -1;

            try
            {
                if (string.IsNullOrEmpty(consumerNo))
                {
                    throw new ArgumentNullException(nameof(consumerNo), "Consumer number cannot be null or empty.");
                }

                // Serialize consumer object into JSON
                string jsonString = JsonConvert.SerializeObject(consumerDetails);

                // SQL query
                const string sqlQuery = @"
                    UPDATE public.pn33_new
                    SET json_data = @JsonData::jsonb,
                        updated_on = CURRENT_TIMESTAMP
                    WHERE conumsernno = @ConsumerNo;
                ";

                // Prepare parameters
                var parameters = new ParameterCollection();
                parameters.Add("@ConsumerNo", consumerNo);
                parameters.Add("@JsonData", jsonString ?? (object)DBNull.Value);

                // Execute update
                using (var dataLibrary = base.GetDataLibraryInstance())
                {
                    rowsUpdated = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }
            }
            catch (ArgumentNullException argEx)
            {
                return $"Validation Error: {argEx.Message}";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }

            return rowsUpdated.ToString();
        }
        public bool IsConsumerExistsInPN33(string conumsernno)
        {
            // Get database helper instance
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();

            // SQL query to check if consumer exists in PN33 table
            string query = "SELECT COUNT(1) FROM pn33_new WHERE conumsernno = @ConsumerNo";

            // Set parameter
            var parameters = new ParameterCollection();
            parameters.Add("@ConsumerNo", conumsernno);

            // Execute query and check if count > 0
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }


        public int AddPN33Consumer(
            PN33ConsumerSync consumerDetails,
            int tenantID,
            int userID)
        {
            int rowsInserted = -1;

            // 1. TransactionID generation
            string newTransactionId = string.IsNullOrEmpty(consumerDetails.TransactionID)
                ? GenerateNewRequestId()
                : consumerDetails.TransactionID;

            // 2. Serialize the consumerDetails object into JSON
            string jsonString = JsonConvert.SerializeObject(consumerDetails);

            // 3. Extract the consumer number
            string consumerNo = consumerDetails.CONSUMER_NO;

            // 4. SQL: cast JSON string to JSONB
            const string sqlQuery = @"
             INSERT INTO public.pn33_new (requestid, conumsernno, json_data)
             VALUES (@RequestId, @ConsumerNo, @JsonData::jsonb);
         ";

            // 5. Prepare parameters
            var parameters = new ParameterCollection();
            parameters.Add("@RequestId", newTransactionId ?? (object)DBNull.Value);  // or use a fallback value
            parameters.Add("@ConsumerNo", consumerNo ?? (object)DBNull.Value);
            parameters.Add("@JsonData", jsonString ?? (object)DBNull.Value);  // cast in SQL

            using (var dataLibrary = base.GetDataLibraryInstance())
            {
                // Execute insert and get affected rows
                rowsInserted = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            return rowsInserted > 0 ? 1 : 0;
        }

        #endregion MSEDCL


        #region JBVVNL

        public async Task<string> SaveDataAttributeChangeAsync(AttributeChangeRequest installationDetails, int tenantId, int userId)
        {
            long newRequestID = 0;
            string sql = @"
            INSERT INTO public.attributechange(
                requestid, type, effectivedate, accountid,meternumber,utilitycode, kva, kvah, kwh, md_kw, newattributevalue, oldattributevalue, newattributevalue1, oldattributevalue1, externalctratio, oldexternalctratio, externalptratio, oldexternalptratio, meterctratio,
                oldmeterctratio, meterptratio, oldmeterptratio,status,changevalue)
            VALUES 
                 (@requestid, @type, @effectivedate, @accountid,@meternumber,@utilitycode,
                 @kva,@kvah,@kwh,@md_kw,@newattributevalue,@oldattributevalue,@newattributevalue1,
                 @oldattributevalue1,@externalctratio,@oldexternalctratio,@externalptratio,@oldexternalptratio,
                 @meterctratio,@oldmeterctratio,@meterptratio,@oldmeterptratio,@status,@changevalue)";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@requestid", installationDetails.RequestID > 0 ? installationDetails.RequestID : Convert.ToInt64(newRequestID));
            parameters.Add("@type", installationDetails.attributeType);
            parameters.Add<DateTime>("@effectivedate", DateTime.ParseExact(installationDetails.effectiveDate, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            //parameters.Add<DateTime>("@effectivedate", installationDetails.effectiveDate);
            parameters.Add("@accountid", installationDetails.accountNo);
            parameters.Add("@meternumber", installationDetails.meterNo);
            parameters.Add("@utilitycode", installationDetails.UtilityCode);
            parameters.Add("@kva", installationDetails.kva);
            parameters.Add("@kvah", installationDetails.kvah);
            parameters.Add("@kwh", installationDetails.kwh);
            parameters.Add("@md_kw", installationDetails.md_kw);
            parameters.Add("@newattributevalue", installationDetails.newAttributeValue);
            parameters.Add("@oldattributevalue", installationDetails.oldAttributeValue);
            parameters.Add("@newattributevalue1", installationDetails.newAttributeValue1);
            parameters.Add("@oldattributevalue1", installationDetails.oldAttributeValue1);
            parameters.Add("@externalctratio", installationDetails.ExternalCTRatio);
            parameters.Add("@oldexternalctratio", installationDetails.oldExternalCTRatio);

            parameters.Add("@externalptratio", installationDetails.ExternalPTRatio);
            parameters.Add("@oldexternalptratio", installationDetails.oldExternalPTRatio);
            parameters.Add("@meterctratio", installationDetails.MeterCTRatio);
            parameters.Add("@oldmeterctratio", installationDetails.oldMeterCTRatio);
            parameters.Add("@meterptratio", installationDetails.MeterPTRatio);
            parameters.Add("@oldmeterptratio", installationDetails.oldMeterPTRatio);
            parameters.Add("@status", "RECEIVED");
            parameters.Add("@changevalue", installationDetails.newAttributeValue);

            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    var result = await dataLibrary.SQLExecuteNonQueryAsync(sql, parameters, true);

                    int identity = Convert.ToInt32(result);

                    return identity > 0
                        ? $"Success: Record inserted with ID {identity}"
                        : "Error: Insert failed.";
                }
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Database Error: {ex.Message}", ex);
            }
        }

        public async Task<string> SaveDataOnboardingAsync(OnboardingRequest request, int tenantId, int userId)
        {
            string sql = @"
             INSERT INTO public.onboardingdata 
             (
                 requestid, utilitycode, accountno, servicetype, divisionid, subdivisionid, sectionid, 
                 feedercode, dtcode, areatype, effectivefromdate, consumername, address1, address2, 
                 mobilenumber, emailaddress, category, categorycode, phasetype, loadunit, contractdemand, 
                 sanctionload, accountstatus, consumertype, privilegegroup, latitude, longitude, postaladdress,
                 netmetering, tod, meternumber, metermake, metertype, meterphase, multiplyingfactor, 
                 meterbodysealno, meterterminalsealno, meterrecycleunit, oldmeterinstalled, externalctratio, 
                 externalptratio, totalimportkvah, totalimportkva, totalimportkw, ed, mrunumber, supplyvoltage, 
                 govtconsumerflag, meterinstallationdate, meterboxsealno, metercommunicationsealno, 
                 oldmeternumber, oldmetermake, oldmeterphase, oldmeterreadnote, meterctratio, meterptratio, 
                 connectiontype, meterreadingdate, totalimportkwh, importkwhtod1, importkwhtod2, importkwhtod3, 
                 importkwhtod4, totalexportkwh, exportkwhtod1, exportkwhtod2, exportkwhtod3, exportkwhtod4,
                 importkvahtod1, importkvahtod2, importkvahtod3, importkvahtod4, totalexportkvah, 
                 exportkvahtod1, exportkvahtod2, exportkvahtod3, exportkvahtod4, oldtotalimportkwh, 
                 oldimportkwhtod1, oldimportkwhtod2, oldimportkwhtod3, oldimportkwhtod4, oldtotalexportkwh, 
                 oldexportkwhtod1, oldexportkwhtod2, oldexportkwhtod3, oldexportkwhtod4, oldtotalimportkvah, 
                 oldimportkvahtod1, oldimportkvahtod2, oldimportkvahtod3, oldimportkvahtod4, oldtotalexportkvah, 
                 oldexportkvahtod1, oldexportkvahtod2, oldexportkvahtod3, oldexportkvahtod4, oldtotalimportkva, 
                 oldtotalimportkw, meterreplacementtype, replacementreason, replacementinitiatedby
             ) 
             VALUES 
             (
                 @requestid, @utilitycode, @accountno, @servicetype, @divisionid, @subdivisionid, @sectionid, 
                 @feedercode, @dtcode, @areatype, @effectivefromdate, @consumername, @address1, @address2, 
                 @mobilenumber, @emailaddress, @category, @categorycode, @phasetype, @loadunit, @contractdemand, 
                 @sanctionload, @accountstatus, @consumertype, @privilegegroup, @latitude, @longitude, @postaladdress,
                 @netmetering, @tod, @meternumber, @metermake, @metertype, @meterphase, @multiplyingfactor, 
                 @meterbodysealno, @meterterminalsealno, @meterrecycleunit, @oldmeterinstalled, @externalctratio, 
                 @externalptratio, @totalimportkvah, @totalimportkva, @totalimportkw, @ed, @mrunumber, @supplyvoltage, 
                 @govtconsumerflag, @meterinstallationdate, @meterboxsealno, @metercommunicationsealno, 
                 @oldmeternumber, @oldmetermake, @oldmeterphase, @oldmeterreadnote, @meterctratio, @meterptratio, 
                 @connectiontype, @meterreadingdate, @totalimportkwh, @importkwhtod1, @importkwhtod2, @importkwhtod3, 
                 @importkwhtod4, @totalexportkwh, @exportkwhtod1, @exportkwhtod2, @exportkwhtod3, @exportkwhtod4,
                 @importkvahtod1, @importkvahtod2, @importkvahtod3, @importkvahtod4, @totalexportkvah, 
                 @exportkvahtod1, @exportkvahtod2, @exportkvahtod3, @exportkvahtod4, @oldtotalimportkwh, 
                 @oldimportkwhtod1, @oldimportkwhtod2, @oldimportkwhtod3, @oldimportkwhtod4, @oldtotalexportkwh, 
                 @oldexportkwhtod1, @oldexportkwhtod2, @oldexportkwhtod3, @oldexportkwhtod4, @oldtotalimportkvah, 
                 @oldimportkvahtod1, @oldimportkvahtod2, @oldimportkvahtod3, @oldimportkvahtod4, @oldtotalexportkvah, 
                 @oldexportkvahtod1, @oldexportkvahtod2, @oldexportkvahtod3, @oldexportkvahtod4, @oldtotalimportkva, 
                 @oldtotalimportkw, @meterreplacementtype, @replacementreason, @replacementinitiatedby
             )";

            var parameters = MapOnboardingParameters(request);

            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    var result = await dataLibrary.SQLExecuteNonQueryAsync(sql, parameters, true);

                    int identity = Convert.ToInt32(result);

                    return identity > 0
                        ? $"Success: Record inserted with ID {identity}"
                        : "Error: Insert failed.";
                }
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Database Error: {ex.Message}", ex);
            }
        }

        //Maps OnboardingRequest properties to SQL parameters safely.
        private ParameterCollection MapOnboardingParameters(OnboardingRequest request)
        {
            ParameterCollection parameters = new ParameterCollection();

            // Longs / Ints (Non-nullable) => Add directly
            parameters.Add("@requestid", request.RequestID);
            parameters.Add("@divisionid", request.DivisionID);
            parameters.Add("@subdivisionid", request.SubDivisionID);
            parameters.Add("@sectionid", request.SectionID);

            // Strings (nullable)
#nullable enable
            parameters.Add("@utilitycode", (object?)request.UtilityCode ?? DBNull.Value);
            parameters.Add("@accountno", (object?)request.AccountNo ?? DBNull.Value);
            parameters.Add("@servicetype", (object?)request.ServiceType ?? DBNull.Value);
            parameters.Add("@feedercode", (object?)request.FeederCode ?? DBNull.Value);
            parameters.Add("@dtcode", (object?)request.DTCode ?? DBNull.Value);
            parameters.Add("@areatype", (object?)request.AreaType ?? DBNull.Value);
            parameters.Add("@consumername", (object?)request.ConsumerName ?? DBNull.Value);
            parameters.Add("@address1", (object?)request.Address1 ?? DBNull.Value);
            parameters.Add("@address2", (object?)request.Address2 ?? DBNull.Value);
            parameters.Add("@mobilenumber", (object?)request.MobileNumber ?? DBNull.Value);
            parameters.Add("@emailaddress", (object?)request.EmailAddress ?? DBNull.Value);
            parameters.Add("@category", (object?)request.Category ?? DBNull.Value);
            parameters.Add("@categorycode", (object?)request.CategoryCode ?? DBNull.Value);
            parameters.Add("@phasetype", (object?)request.PhaseType ?? DBNull.Value);
            parameters.Add("@loadunit", (object?)request.LoadUnit ?? DBNull.Value);
            parameters.Add("@accountstatus", (object?)request.AccountStatus ?? DBNull.Value);
            parameters.Add("@consumertype", (object?)request.ConsumerType ?? DBNull.Value);
            parameters.Add("@privilegegroup", (object?)request.PrivilegeGroup ?? DBNull.Value);
            parameters.Add("@postaladdress", (object?)request.PostalAddress ?? DBNull.Value);
            parameters.Add("@netmetering", (object?)request.NetMetering ?? DBNull.Value);
            parameters.Add("@tod", (object?)request.TOD ?? DBNull.Value);
            parameters.Add("@meternumber", (object?)request.MeterNumber ?? DBNull.Value);
            parameters.Add("@metermake", (object?)request.MeterMake ?? DBNull.Value);
            parameters.Add("@metertype", (object?)request.MeterType ?? DBNull.Value);
            parameters.Add("@meterphase", (object?)request.MeterPhase ?? DBNull.Value);
            parameters.Add("@meterbodysealno", (object?)request.MeterBodySealNo ?? DBNull.Value);
            parameters.Add("@meterterminalsealno", (object?)request.MeterTerminalSealNo ?? DBNull.Value);
            parameters.Add("@oldmeterinstalled", (object?)request.OldMeterInstalled ?? DBNull.Value);
            parameters.Add("@externalctratio", (object?)request.ExternalCTRatio ?? DBNull.Value);
            parameters.Add("@externalptratio", (object?)request.ExternalPTRatio ?? DBNull.Value);
            parameters.Add("@ed", (object?)request.ED ?? DBNull.Value);
            parameters.Add("@govtconsumerflag", (object?)request.GovtConsumerFlag ?? DBNull.Value);

            // Nullable strings
            parameters.Add("@mrunumber", (object?)request.MRUNumber ?? DBNull.Value);
            parameters.Add("@supplyvoltage", (object?)request.SupplyVoltage ?? DBNull.Value);
            parameters.Add("@meterboxsealno", (object?)request.MeterBoxSealNo ?? DBNull.Value);
            parameters.Add("@metercommunicationsealno", (object?)request.MeterCommunicationSealNo ?? DBNull.Value);
            parameters.Add("@oldmeternumber", (object?)request.OldMeterNumber ?? DBNull.Value);
            parameters.Add("@oldmetermake", (object?)request.OldMeterMake ?? DBNull.Value);
            parameters.Add("@oldmeterphase", (object?)request.OldMeterPhase ?? DBNull.Value);
            parameters.Add("@oldmeterreadnote", (object?)request.OldMeterReadNote ?? DBNull.Value);
            parameters.Add("@meterctratio", (object?)request.MeterCTRatio ?? DBNull.Value);
            parameters.Add("@meterptratio", (object?)request.MeterPTRatio ?? DBNull.Value);
            parameters.Add("@connectiontype", (object?)request.ConnectionType ?? DBNull.Value);
            parameters.Add("@meterreplacementtype", (object?)request.MeterReplacmentType ?? DBNull.Value);
            parameters.Add("@replacementreason", (object?)request.ReplacementReason ?? DBNull.Value);
            parameters.Add("@replacementinitiatedby", (object?)request.ReplacementInitiatedBy ?? DBNull.Value);

            //// DateTime (non-nullable)
            //parameters.Add("@effectivefromdate", request.EffectiveFromDate);
            //parameters.Add("@meterinstallationdate", request.MeterInstallationDate);

            //// Nullable DateTime
            //parameters.Add("@meterreadingdate", (object?)request.MeterReadingDate ?? DBNull.Value);

            // Dates
            parameters.Add("@effectivefromdate", ParseDateOrThrow(request.EffectiveFromDate, "EffectiveFromDate"));
            parameters.Add("@meterinstallationdate", ParseDateOrThrow(request.MeterInstallationDate, "MeterInstallationDate"));
            parameters.Add("@meterreadingdate", ParseNullableDate(request.MeterReadingDate));

            // Floats / Doubles (non-nullable)
            parameters.Add("@contractdemand", request.ContractDemand);
            parameters.Add("@sanctionload", request.SanctionLoad);
            parameters.Add("@latitude", request.Latitude);
            parameters.Add("@longitude", request.Longitude);
            parameters.Add("@multiplyingfactor", request.MultiplyingFactor);
            parameters.Add("@meterrecycleunit", request.MeterRecycleUnit);
            parameters.Add("@totalimportkwh", request.TotalImportkwh);
            parameters.Add("@totalimportkvah", request.TotalImportkvah);
            parameters.Add("@totalimportkva", request.TotalImportkva);
            parameters.Add("@totalimportkw", request.TotalImportkw);

            // Nullable doubles
            parameters.Add("@importkwhtod1", (object?)request.ImportkwhTOD1 ?? DBNull.Value);
            parameters.Add("@importkwhtod2", (object?)request.ImportkwhTOD2 ?? DBNull.Value);
            parameters.Add("@importkwhtod3", (object?)request.ImportkwhTOD3 ?? DBNull.Value);
            parameters.Add("@importkwhtod4", (object?)request.ImportkwhTOD4 ?? DBNull.Value);
            parameters.Add("@totalexportkwh", (object?)request.TotalExportkwh ?? DBNull.Value);
            parameters.Add("@exportkwhtod1", (object?)request.ExportkwhTOD1 ?? DBNull.Value);
            parameters.Add("@exportkwhtod2", (object?)request.ExportkwhTOD2 ?? DBNull.Value);
            parameters.Add("@exportkwhtod3", (object?)request.ExportkwhTOD3 ?? DBNull.Value);
            parameters.Add("@exportkwhtod4", (object?)request.ExportkwhTOD4 ?? DBNull.Value);
            parameters.Add("@importkvahtod1", (object?)request.ImportkvahTOD1 ?? DBNull.Value);
            parameters.Add("@importkvahtod2", (object?)request.ImportkvahTOD2 ?? DBNull.Value);
            parameters.Add("@importkvahtod3", (object?)request.ImportkvahTOD3 ?? DBNull.Value);
            parameters.Add("@importkvahtod4", (object?)request.ImportkvahTOD4 ?? DBNull.Value);
            parameters.Add("@totalexportkvah", (object?)request.TotalExportkvah ?? DBNull.Value);
            parameters.Add("@exportkvahtod1", (object?)request.ExportkvahTOD1 ?? DBNull.Value);
            parameters.Add("@exportkvahtod2", (object?)request.ExportkvahTOD2 ?? DBNull.Value);
            parameters.Add("@exportkvahtod3", (object?)request.ExportkvahTOD3 ?? DBNull.Value);
            parameters.Add("@exportkvahtod4", (object?)request.ExportkvahTOD4 ?? DBNull.Value);

            // Old meter nullable doubles
            parameters.Add("@oldtotalimportkwh", (object?)request.OldTotalImportkwh ?? DBNull.Value);
            parameters.Add("@oldimportkwhtod1", (object?)request.OldImportkwhTOD1 ?? DBNull.Value);
            parameters.Add("@oldimportkwhtod2", (object?)request.OldImportkwhTOD2 ?? DBNull.Value);
            parameters.Add("@oldimportkwhtod3", (object?)request.OldImportkwhTOD3 ?? DBNull.Value);
            parameters.Add("@oldimportkwhtod4", (object?)request.OldImportkwhTOD4 ?? DBNull.Value);
            parameters.Add("@oldtotalexportkwh", (object?)request.OldTotalExportkwh ?? DBNull.Value);
            parameters.Add("@oldexportkwhtod1", (object?)request.OldExportkwhTOD1 ?? DBNull.Value);
            parameters.Add("@oldexportkwhtod2", (object?)request.OldExportkwhTOD2 ?? DBNull.Value);
            parameters.Add("@oldexportkwhtod3", (object?)request.OldExportkwhTOD3 ?? DBNull.Value);
            parameters.Add("@oldexportkwhtod4", (object?)request.OldExportkwhTOD4 ?? DBNull.Value);
            parameters.Add("@oldtotalimportkvah", (object?)request.OldTotalImportkvah ?? DBNull.Value);
            parameters.Add("@oldimportkvahtod1", (object?)request.OldImportkvahTOD1 ?? DBNull.Value);
            parameters.Add("@oldimportkvahtod2", (object?)request.OldImportkvahTOD2 ?? DBNull.Value);
            parameters.Add("@oldimportkvahtod3", (object?)request.OldImportkvahTOD3 ?? DBNull.Value);
            parameters.Add("@oldimportkvahtod4", (object?)request.OldImportkvahTOD4 ?? DBNull.Value);
            parameters.Add("@oldtotalexportkvah", (object?)request.OldTotalExportkvah ?? DBNull.Value);
            parameters.Add("@oldexportkvahtod1", (object?)request.OldExportkvahTOD1 ?? DBNull.Value);
            parameters.Add("@oldexportkvahtod2", (object?)request.OldExportkvahTOD2 ?? DBNull.Value);
            parameters.Add("@oldexportkvahtod3", (object?)request.OldExportkvahTOD3 ?? DBNull.Value);
            parameters.Add("@oldexportkvahtod4", (object?)request.OldExportkvahTOD4 ?? DBNull.Value);
            parameters.Add("@oldtotalimportkva", (object?)request.OldTotalImportkva ?? DBNull.Value);
            parameters.Add("@oldtotalimportkw", (object?)request.OldTotalImportkw ?? DBNull.Value);
#nullable restore
            return parameters;
        }
        private object ParseDateOrThrow(string dateStr, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                throw new ArgumentException($"{fieldName} is mandatory");

            if (DateTime.TryParseExact(dateStr,
                                       "yyyy-MM-ddTHH:mm:ss",
                                       CultureInfo.InvariantCulture,
                                       DateTimeStyles.None,
                                       out var dt))
            {
                return dt;
            }

            throw new ArgumentException($"{fieldName} must follow format yyyy-MM-ddTHH:mm:ss");
        }
#nullable enable
        private object ParseNullableDate(string? dateStr)
        {
            if (string.IsNullOrWhiteSpace(dateStr))
                return DBNull.Value;

            if (DateTime.TryParseExact(dateStr,
                                       "yyyy-MM-ddTHH:mm:ss",
                                       CultureInfo.InvariantCulture,
                                       DateTimeStyles.None,
                                       out var dt))
            {
                return dt;
            }

            throw new ArgumentException($"MeterReadingDate must follow format yyyy-MM-ddTHH:mm:ss");
        }
#nullable restore
        public List<string> GetAllConsumers()
        {
            var consumers = new List<string>();

            string query = @"SELECT distinct(accountno) FROM public.onboardingdata where status ='Received' ";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                DataTable dt = dataLibrary.SQLGetDataTable(query, null);

                foreach (DataRow row in dt.Rows)
                {
                    if (row["accountno"] != DBNull.Value)
                        consumers.Add(row["accountno"].ToString());
                }
            }

            return consumers;
        }

        public void UpdateOnboardingStatus(string accountNo)
        {
            try
            {
                string sqlQuery = @"
                     UPDATE onboardingdata
                     SET status = 'Success', updatedate = @updatedate
                     WHERE accountno = @accountno";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@accountno", accountNo);
                parameters.Add("@updatedate", DateTime.Now);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
                }
            }
            catch (Exception)
            {
                // log error
            }
        }

        public async Task SaveToDbAsync(string transactionId, string requestPayload, string responsePayload, string changeType)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO communicationlog
                     (changetype, appid, requestpayload, responsepayload, createdon, syncrequired, syncattempts, status)
                 VALUES
                     (@changetype, @appid, @requestpayload, @responsepayload, CURRENT_TIMESTAMP, true, 0, 'Stored')";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@changetype", string.IsNullOrEmpty(changeType) ? "NA" : changeType);
                parameters.Add("@appid", string.IsNullOrEmpty(transactionId) ? "NA" : transactionId);
                parameters.Add("@requestpayload", requestPayload ?? "");
                parameters.Add("@responsepayload", responsePayload ?? "");

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                }
            }
            catch (Exception ex)
            {
                // TODO: replace with proper logging (NLog/Serilog etc.)
                Console.WriteLine($"[SaveToDbAsync] Error saving communication log: {ex.Message}");
            }
        }
        public async Task SaveToDbWFMKNOAsync(string transactionId, string requestPayload, WfmRecord wfmRecord, string changeType, string status)
        {
            try
            {
                string sqlQuery = @"
                 INSERT INTO communicationlog
                     (changetype, appid, requestpayload, responsepayload, createdon, syncrequired, syncattempts, status)
                 VALUES
                     (@changetype, @appid, @requestpayload, @responsepayload, CURRENT_TIMESTAMP, true, 0, @status)";
                string responsePayloadJson = System.Text.Json.JsonSerializer.Serialize(wfmRecord);
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@changetype", string.IsNullOrEmpty(changeType) ? "NA" : changeType);
                parameters.Add("@appid", string.IsNullOrEmpty(transactionId) ? "NA" : transactionId);
                parameters.Add("@requestpayload", requestPayload ?? "");
                parameters.Add("@responsepayload", responsePayloadJson ?? "");
                parameters.Add("@status", status ?? "");
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                }
            }
            catch (Exception ex)
            {
                // TODO: replace with proper logging (NLog/Serilog etc.)
                Console.WriteLine($"[SaveToDbAsync] Error saving communication log: {ex.Message}");
            }
        }

        //New Added
        public async Task<List<CommunicationLog>> GetPendingRequestsRepositoryAsync(string changeType, string status)
        {
            var logs = new List<CommunicationLog>();

            try
            {
                string query = @"
                       SELECT id, changetype, appid, requestpayload, responsepayload, 
                              syncrequired AS SyncRequired, syncattempts AS SyncAttempts, 
                              lastsync_date AS LastSync_date, status, createdon AS CreatedOn
                       FROM communicationlog
                       WHERE changetype = @changeType 
                         AND status = @status 
                         AND syncrequired = true limit 10";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@changetype", changeType);
                parameters.Add("@status", status);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameters);

                    foreach (DataRow row in dt.Rows)
                    {
                        logs.Add(new CommunicationLog
                        {
                            Id = row.Field<int>("id"),
                            ChangeType = row.Field<string>("changetype"),
                            AppId = row.Field<string>("appid"),
                            RequestPayload = row.Field<string>("requestpayload"),
                            ResponsePayload = row.Field<string>("responsepayload"),
                            SyncRequired = row.Field<bool>("syncrequired"),
                            SyncAttempts = row.Field<int>("syncattempts"),
                            LastSync_date = row.IsNull("lastsync_date") ? (DateTime?)null : row.Field<DateTime>("lastsync_date"),
                            Status = row.Field<string>("status"),
                            CreatedOn = row.Field<DateTime>("createdon")
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                // TODO: replace with proper logging
                Console.WriteLine($"[GetPendingRequestsRepositoryAsync] Error: {ex.Message}");
            }

            return logs;
        }

        public async Task UpdateStatusRepositoryAsync(int id, string status, string responsePayload, bool isRequired = false)
        {
            string sqlQuery = @"UPDATE communicationlog 
                       SET status = @status,
                           responsepayload = @responsePayload,
                           lastsync_date = NOW(),
                           syncattempts = syncattempts + 1,
                           syncrequired=@syncrequired
                       WHERE id = @id";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@id", id);
            parameters.Add("@status", status);
            parameters.Add("@responsePayload", responsePayload);
            parameters.Add("@syncrequired", isRequired);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
            }
        }

        public async Task<List<OnboardingRequest>> GetOnbordingRequestsRepositoryAsync(string status)
        {
            var logs = new List<OnboardingRequest>();

            try
            {
                string query = @"
                SELECT id, requestid, utilitycode, accountno, servicetype, divisionid, subdivisionid, 
                          sectionid, feedercode, dtcode, areatype, effectivefromdate, consumername, address1, address2,
                          mobilenumber, emailaddress, category, categorycode, phasetype, loadunit, contractdemand, 
                          sanctionload, accountstatus, consumertype, privilegegroup, latitude, longitude, postaladdress,
                          netmetering, tod, meternumber, metermake, metertype, meterphase, multiplyingfactor, meterbodysealno, 
                          meterterminalsealno, meterrecycleunit, oldmeterinstalled, externalctratio, externalptratio, totalimportkvah,
                          totalimportkva, totalimportkw, ed, mrunumber, supplyvoltage, govtconsumerflag, meterinstallationdate, 
                          meterboxsealno, metercommunicationsealno, oldmeternumber, oldmetermake, oldmeterphase, oldmeterreadnote,
                          meterctratio, meterptratio, connectiontype, meterreadingdate, totalimportkwh, importkwhtod1, importkwhtod2,
                          importkwhtod3, importkwhtod4, totalexportkwh, exportkwhtod1, exportkwhtod2, exportkwhtod3, exportkwhtod4,
                          importkvahtod1, importkvahtod2, importkvahtod3, importkvahtod4, totalexportkvah, exportkvahtod1, exportkvahtod2,
                          exportkvahtod3, exportkvahtod4, oldtotalimportkwh, oldimportkwhtod1, oldimportkwhtod2, oldimportkwhtod3, 
                          oldimportkwhtod4, oldtotalexportkwh, oldexportkwhtod1, oldexportkwhtod2, oldexportkwhtod3, oldexportkwhtod4,
                          oldtotalimportkvah, oldimportkvahtod1, oldimportkvahtod2, oldimportkvahtod3, oldimportkvahtod4, oldtotalexportkvah,
                          oldexportkvahtod1, oldexportkvahtod2, oldexportkvahtod3, oldexportkvahtod4, oldtotalimportkva, oldtotalimportkw, 
                          meterreplacementtype, replacementreason, replacementinitiatedby, createddate, updatedate, status
                       FROM public.onboardingdata   where  status=@status";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@status", status);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(query, parameters);

                    foreach (DataRow row in dt.Rows)
                    {
                        var loadUnitCode = row.Field<string>("loadunit");

                        var loadUnit = loadUnitCode switch
                        {
                            "0" => "KW",
                            "1" => "KVA",
                            "2" => "HP",
                            "3" => "W",
                            _ => string.Empty
                        };

                        var consumerTypeCode = row.Field<string>("consumertype");

                        var consumerType = consumerTypeCode switch
                        {
                            "1" => "Postpaid",
                            "0" => "Prepaid",
                            _ => string.Empty
                        };

                        logs.Add(new OnboardingRequest
                        {
                            RequestID = row.Field<long>("requestid"),
                            UtilityCode = row.Field<string>("utilitycode"),
                            AccountNo = row.Field<string>("accountno"),
                            ServiceType = row.Field<string>("servicetype"),
#nullable enable
                            MeterReplacmentType = row.Field<string?>("meterreplacementtype"),
                            ReplacementReason = row.Field<string?>("replacementreason"),
                            ReplacementInitiatedBy = row.Field<string?>("replacementinitiatedby"),

                            DivisionID = row.Field<long>("divisionid"),
                            SubDivisionID = row.Field<int>("subdivisionid"),
                            SectionID = row.Field<long>("sectionid"),

                            FeederCode = row.Field<string>("feedercode"),
                            DTCode = row.Field<string>("dtcode"),
                            AreaType = row.Field<string>("areatype"),
                            MRUNumber = row.Field<string?>("mrunumber"),
                            EffectiveFromDate = row.Field<DateTime?>("effectivefromdate")?.ToString("yyyy-MM-dd") ?? string.Empty,
                            ConsumerName = row.Field<string>("consumername"),
                            Address1 = row.Field<string>("address1"),
                            Address2 = row.Field<string>("address2"),
                            MobileNumber = row.Field<string>("mobilenumber"),
                            EmailAddress = row.Field<string>("emailaddress"),
                            Category = row.Field<string>("category"),
                            CategoryCode = row.Field<string>("categorycode"),
                            SupplyVoltage = row.Field<string?>("supplyvoltage"),
                            PhaseType = row.Field<string>("phasetype") == "3"
                                ? "3 Phase"
                                : row.Field<string>("phasetype") == "1"
                                    ? "1 Phase"
                                    : string.Empty,
                            LoadUnit = loadUnit,
                            ContractDemand = (float)row.Field<double>("contractdemand"),
                            SanctionLoad = (float)row.Field<double>("sanctionload"),
                            AccountStatus = row.Field<string>("accountstatus"),
                            ConsumerType = consumerType,

                            PrivilegeGroup = row.Field<string>("privilegegroup"),
                            GovtConsumerFlag = row.Field<string>("govtconsumerflag"),
                            Latitude = (float)row.Field<double>("latitude"),
                            Longitude = (float)row.Field<double>("longitude"),
                            PostalAddress = row.Field<string>("postaladdress"),
                            NetMetering = row.Field<string>("netmetering"),
                            TOD = row.Field<string>("tod"),
                            MeterNumber = row.Field<string>("meternumber"),
                            MeterMake = row.Field<string>("metermake"),
                            MeterType = row.Field<string>("metertype"),
                            MeterPhase = row.Field<string>("meterphase"),
                            MeterInstallationDate = row.Field<DateTime?>("meterinstallationdate")?.ToString("yyyy-MM-dd") ?? string.Empty,
                            MultiplyingFactor = (float)row.Field<double>("multiplyingfactor"),  // Cast from double to float
                            MeterBodySealNo = row.Field<string>("meterbodysealno"),
#nullable enable
                            MeterBoxSealNo = row.Field<string?>("meterboxsealno"),
                            MeterTerminalSealNo = row.Field<string>("meterterminalsealno"),
                            MeterCommunicationSealNo = row.Field<string?>("metercommunicationsealno"),
#nullable restore
                            MeterRecycleUnit = row.Field<int>("meterrecycleunit"),
                            OldMeterInstalled = row.Field<string>("oldmeterinstalled"),
#nullable enable
                            OldMeterNumber = row.Field<string?>("oldmeternumber"),
                            OldMeterMake = row.Field<string?>("oldmetermake"),
                            OldMeterPhase = row.Field<string?>("oldmeterphase"),
                            OldMeterReadNote = row.Field<string?>("oldmeterreadnote"),
                            ExternalCTRatio = row.Field<string>("externalctratio"),
                            ExternalPTRatio = row.Field<string>("externalptratio"),
                            MeterCTRatio = row.Field<string?>("meterctratio"),
                            MeterPTRatio = row.Field<string?>("meterptratio"),
                            ConnectionType = row.Field<string?>("connectiontype"),
#nullable restore
                            MeterReadingDate = row.Field<DateTime?>("meterreadingdate")?.ToString("yyyy-MM-dd") ?? string.Empty,
                            TotalImportkwh = row.Field<double>("totalimportkwh"),
                            ImportkwhTOD1 = row.Field<double?>("importkwhtod1"),
                            ImportkwhTOD2 = row.Field<double?>("importkwhtod2"),
                            ImportkwhTOD3 = row.Field<double?>("importkwhtod3"),
                            ImportkwhTOD4 = row.Field<double?>("importkwhtod4"),
                            TotalExportkwh = row.Field<double?>("totalexportkwh"),
                            ExportkwhTOD1 = row.Field<double?>("exportkwhtod1"),
                            ExportkwhTOD2 = row.Field<double?>("exportkwhtod2"),
                            ExportkwhTOD3 = row.Field<double?>("exportkwhtod3"),
                            ExportkwhTOD4 = row.Field<double?>("exportkwhtod4"),
                            TotalImportkvah = row.Field<double>("totalimportkvah"),
                            ImportkvahTOD1 = row.Field<double?>("importkvahtod1"),
                            ImportkvahTOD2 = row.Field<double?>("importkvahtod2"),
                            ImportkvahTOD3 = row.Field<double?>("importkvahtod3"),
                            ImportkvahTOD4 = row.Field<double?>("importkvahtod4"),
                            TotalExportkvah = row.Field<double?>("totalexportkvah"),
                            ExportkvahTOD1 = row.Field<double?>("exportkvahtod1"),
                            ExportkvahTOD2 = row.Field<double?>("exportkvahtod2"),
                            ExportkvahTOD3 = row.Field<double?>("exportkvahtod3"),
                            ExportkvahTOD4 = row.Field<double?>("exportkvahtod4"),

                            TotalImportkva = row.Field<double>("totalimportkva"),
                            TotalImportkw = row.Field<double>("totalimportkw"),

                            OldTotalImportkwh = row.Field<double?>("oldtotalimportkwh")
                        });
                    }
                }

            }
            catch (Exception ex)
            {
                // TODO: replace with proper logging
                Console.WriteLine($"[GetPendingRequestsRepositoryAsync] Error: {ex.Message}");
            }

            return logs;
        }

        public async Task UpdateMeterAsync(Meter meter)
        {
            string sqlQuery = @"
           UPDATE public.meter
           SET                      
               Phase = @Phase,
               wire =@wire,
               ctwc =@ctwc,                     
               pymntmode=@pymntmode,
               mtrngmode = @mtrngmode
           WHERE mtrno = @meterNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@Phase", meter.Phase);

            parameters.Add("@meterNumber", meter.MeterNumber);

            if (meter.MeteringMode == "0")
                parameters.Add("@mtrngmode", "Forwarded");
            else if (meter.MeteringMode == "1")
                parameters.Add("@mtrngmode", "Net");
            else
                parameters.Add("@mtrngmode", meter.MeteringMode);

            if (meter.Phase == "1 Phase")
                parameters.Add("@wire", "2 Wire");
            else if (meter.Phase == "3 Phase")
                parameters.Add("@wire", "4 Wire");
            else
                parameters.Add("@wire", meter.Phase);



            if (meter.CTWC == "0")
                parameters.Add("@ctwc", "WC Meter");
            else if (meter.CTWC == "1")
                parameters.Add("@ctwc", "WC Meter");
            else if (meter.CTWC == "2")
                parameters.Add("@ctwc", "HTCT Meter");
            else if (meter.CTWC == "3")
                parameters.Add("@ctwc", "LTCT Meter");
            else
                parameters.Add("@ctwc", meter.CTWC);

            if (meter.PaymentMode == "0")
                parameters.Add("@pymntmode", "prepaid");
            else if (meter.PaymentMode == "1")
                parameters.Add("@pymntmode", "Postpaid");
            else
                parameters.Add("@pymntmode", meter.PaymentMode);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
            }
        }

        public async Task UpdateMeterInstallationAsync(MeterInstallation meterInstallation)
        {
            bool isTrue = IsMeterNumberExists(meterInstallation.MeterNumber, meterInstallation.ConsumerNumber);
            if (!isTrue)
                throw new Exception($"MeterInstallation not found for MeterNumber: {meterInstallation.MeterNumber}");

            string sqlQuery = @"
                    UPDATE public.meterinstallation
                    SET                              
                        snctndload = @sanctionedLoad,
                        consumername = @consumerName,                            
                        mf = @Mf  , 
                        instltype=@instltype,
                        instladds=@instladds,
                        meteringmode=@meteringmode
                        WHERE mtrno = @meterNumber";

            ParameterCollection parameters = new ParameterCollection();
            //parameters.Add("@consumerNumber", meterInstallation.ConsumerNumber);
            parameters.Add("@sanctionedLoad", meterInstallation.SanctionedLoad ?? (object)DBNull.Value);
            parameters.Add("@consumerName", meterInstallation.ConsumerName);
            parameters.Add("@meterNumber", meterInstallation.MeterNumber);

            if (meterInstallation.InstallationType == "0")
            {
                parameters.Add("@instltype", "WC Meter");
                parameters.Add("@Mf", "0");
            }
            else if (meterInstallation.InstallationType == "1")
            {
                parameters.Add("@instltype", "WC Meter");
                parameters.Add("@Mf", "0");
            }
            else if (meterInstallation.InstallationType == "2")
            {
                parameters.Add("@instltype", "HTCT Meter");
                parameters.Add("@Mf", meterInstallation.MF);
            }
            else if (meterInstallation.InstallationType == "3")
            {
                parameters.Add("@instltype", "LTCT Meter");
                parameters.Add("@Mf", meterInstallation.MF);
            }
            else
            {
                parameters.Add("@instltype", meterInstallation.InstallationType);
                parameters.Add("@Mf", meterInstallation.MF);
            }


            //Check if if (meterInstallation.InstallationType == "0") or if (meterInstallation.InstallationType == "1") =mf =1 else condition mf cannot be zero

            //address null update same as value
            parameters.Add("@instladds", meterInstallation.InstallationAddress);

            if (meterInstallation.MeteringMode == "0")
                parameters.Add("@meteringmode", "Forwarded");
            else if (meterInstallation.MeteringMode == "1")
                parameters.Add("@meteringmode", "Net");
            else
                parameters.Add("@meteringmode", meterInstallation.MeteringMode);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
                // Update OnboardingData status after successful update
                await UpdateOnboardingDataStatusAsync(meterInstallation.ConsumerNumber, meterInstallation.MeterNumber, "Updated");
            }
        }

        public async Task UpdateOnboardingDataStatusAsync(string accountNo, string meterNumber, string status)
        {
            string sqlQuery = @"
                   UPDATE public.onboardingdata
                   SET status = @status, updatedate = NOW()
                   WHERE accountno = @accountNo AND meternumber = @meterNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@accountNo", accountNo);
            parameters.Add("@meterNumber", meterNumber);
            parameters.Add("@status", status);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                await dataLibrary.SQLExecuteNonQueryAsync(sqlQuery, parameters, true);
            }
        }

        public async Task UpdateConsumerOnboadingRepositoryAsync(string AccountId)
        {

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@p_accountid", AccountId.ToString());
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                await dataLibrary.SQLExecuteStoreProcedureAsync("public.proc_updateconsumeronboardingparameter", parameters, true);
            }

        }
        public bool ISOnbordingRequestIdExists(long requestId)
        {
            DataLibraryHelper dataLibrary = base.GetDataLibraryInstance();
            string query = "SELECT COUNT(1) FROM public.onboardingdata WHERE requestid = @requestid";
            var parameters = new ParameterCollection();
            parameters.Add("@requestid", requestId);
            return Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters)) > 0;
        }

        public bool ISOnboradingCheckMeterExists(string meterNumber, string accountId)
        {
            string query = "SELECT COUNT(1) FROM onboardingdata WHERE meternumber = @MeterNo AND accountno = @ConsumerNo";
            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNo", meterNumber);
            parameters.Add("@ConsumerNo", accountId);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                int count = Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters));
                return count > 0;
            }
        }

        #endregion JBVVNL

        #region NFMS
        public async Task<IEnumerable<NFMSRecord>> GetActiveNFMSRecordsAsync()
        {
            List<NFMSRecord> records = new List<NFMSRecord>();

            string query = @"SELECT * FROM public.nfmsrecords WHERE isactive = true";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                DataTable dataTable = dataLibrary.SQLGetDataTable(query, new ParameterCollection());

                foreach (DataRow row in dataTable.Rows)
                {
                    try
                    {
                        var record = new NFMSRecord
                        {
                            RequestType = row["requesttype"]?.ToString()?.Trim()?.ToLower(),
                            TransactionId = row["transactionid"]?.ToString(),
                            EffDate = row["effdate"] as DateTime?,
                            State = row["state"]?.ToString(),
                            DiscomCode = row["discomcode"]?.ToString(),
                            Zone = row["zone"]?.ToString(),
                            ZoneId = row["zoneid"]?.ToString(),
                            DistrictName = row["districtname"]?.ToString(),
                            CircleName = row["circlename"]?.ToString(),
                            BlockName = row["blockname"]?.ToString(),
                            DivName = row["divname"]?.ToString(),
                            DivId = row["divid"]?.ToString(),
                            SubDivName = row["subdivname"]?.ToString(),
                            SubDivId = row["subdivid"]?.ToString(),
                            Lat = row.Field<decimal?>("latitude"),
                            Long = row.Field<decimal?>("longitude"),
                            SubstationName = row["substationname"]?.ToString(),
                            SubstationId = row["substationid"]?.ToString(),
                            VoltageRatio = row["voltageratio"]?.ToString(),
                            Capacity = row["capacity"]?.ToString(),
                            Config = row["config"]?.ToString(),
                            FdrCode = row["fdrcode"]?.ToString(),
                            FdrName = row["fdrname"]?.ToString(),
                            FdrCat = row["fdrcat"]?.ToString(),
                            FdrLength = row["fdrlength"]?.ToString(),
                            FdrVolt = row["fdrvolt"]?.ToString(),
                            FdrType = row["fdrtype"]?.ToString(),
                            OriginalCommDate = row.Field<DateTime?>("originalcommdate"),
                            RmWorkDate = row.Field<DateTime?>("rmworkdate"),
                            IncomingFeederName = row["incomingfeedername"]?.ToString(),
                            MonitoredByAmr = row["monitoredbyamr"]?.ToString(),
                            NameofAmr = row["nameofamr"]?.ToString(),
                            MonitoredByRtdas = row["monitoredbyrtdas"]?.ToString(),
                            NameofRtdas = row["nameofrtdas"]?.ToString(),
                            //SchemeName = row["schemename"]?.ToString(),
                            ConnectedDT = row.Field<int?>("connecteddt"),
                            TransCapacity = row.Field<int?>("transcapacity"),
                            ConnectedConsumer = row.Field<int?>("connectedconsumer"),
                            IndConsumer = row.Field<int?>("indconsumer"),
                            AgriConsumer = row.Field<int?>("agriconsumer"),
                            UrbanConsumer = row.Field<int?>("urbanconsumer"),
                            RuralConsumer = row.Field<int?>("ruralconsumer"),
                            PriorityConsumer = row.Field<int?>("priorityconsumer"),
                            ContactJE = row.Field<long?>("contactje"),
                            ContactEE = row.Field<long?>("contactee"),
                            SystemType = row["systemtype"]?.ToString(),
                            FmsName = row["fmsname"]?.ToString(),
                            InstallationDateTime = row.Field<DateTime?>("installationdatetime"),
                            NewSerialNmbr = row["newserialnmbr"]?.ToString(),
                            IntervalLP = row.Field<int?>("intervallp"),
                            EnergyCat = row["energycat"]?.ToString(),
                            NewInitialRead = row.Field<int?>("newinitialread"),
                            NewCT = row.Field<int?>("newct"),
                            NewPT = row.Field<int?>("newpt"),
                            MeterMF = row.Field<int?>("metermf"),
                            CbStatusCapture = row["cbstatuscapture"]?.ToString(),
                            LinePT = row["linept"]?.ToString(),
                            MeterProtocol = row["meterprotocol"]?.ToString(),
                            LeftRightDigit = row["leftrightdigit"]?.ToString(),
                            InitialReadDT = row.Field<DateTime?>("initialreaddt"),
                            RemoveDT = row.Field<DateTime?>("removedt"),
                            OldSerialNmbr = row["oldserialnmbr"]?.ToString(),
                            OldFinalRead = row.Field<int?>("oldfinalread"),
                            FinalReadDT = row.Field<DateTime?>("finalreaddt"),
                            SuppliedBlockList = row["suppliedblocklist"]?.ToString(),
                            Status = row["status"]?.ToString(),
                            SyncAttempts = row.Field<int?>("syncattempts"),
                            CreatedOn = row.Field<DateTime?>("createdon"),
                            UpdatedOn = row.Field<DateTime?>("updatedon")

                        };

                        records.Add(record);
                    }
                    catch (Exception ex)
                    {
                        // Log or throw detailed error with row context
                        throw new Exception($"Error processing NFMS record. Row TransactionId: {row["transactionid"]}. Details: {ex.Message}", ex);
                    }
                }
            }

            return await Task.FromResult(records);
        }

        public async Task LogCommunicationAsync(CommunicationLog log)
        {
            string insertQuery = @"
                                INSERT INTO public.communicationlog (
                                    changetype, appid, requestpayload, responsepayload, 
                                    syncrequired, syncattempts, lastsync_date, status, createdon
                                )
                                VALUES (
                                    @changetype, @appid, @requestpayload, @responsepayload, 
                                    @syncrequired, @syncattempts, @lastsync_date, @status, CURRENT_TIMESTAMP
                                )";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@changetype", log.ChangeType);
            parameters.Add("@appid", log.AppId);
            parameters.Add("@requestpayload", log.RequestPayload);
            parameters.Add("@responsepayload", log.ResponsePayload ?? string.Empty);
            parameters.Add("@syncrequired", log.SyncRequired);
            parameters.Add("@syncattempts", log.SyncAttempts);
            parameters.Add("@lastsync_date", log.LastSync_date ?? DateTime.Now);
            parameters.Add("@status", log.Status ?? "FAILED");

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(insertQuery, parameters);

            }

            try
            {
                // Only if status is SUCCESS

                //if (string.Equals(log.Status, "SUCCESS", StringComparison.OrdinalIgnoreCase))
                //{
                string transactionId = null;

                try
                {
                    // Extract transactionId from JSON payload only
                    if (!string.IsNullOrWhiteSpace(log.RequestPayload))
                    {
                        var json = JObject.Parse(log.RequestPayload);
                        // Support both generalAttributes and GeneralAttributes
                        var generalAttributes = json["generalAttributes"] ?? json["GeneralAttributes"];

                        if (generalAttributes != null)
                        {
                            transactionId = generalAttributes
                                .Children<JProperty>()
                                .FirstOrDefault(p => string.Equals(p.Name, "transactionId", StringComparison.OrdinalIgnoreCase))
                                ?.Value?.ToString();
                        }
                    }

                    // Update DB only if transactionId found
                    if (!string.IsNullOrWhiteSpace(transactionId))
                    {
                        string updateQuery = @"
                                     UPDATE public.nfmsrecords 
                                     SET isactive = false,status=@status,syncattempts=1, updatedon = NOW()
                                     WHERE transactionid = @transactionid";

                        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                        {
                            ParameterCollection updateParams = new ParameterCollection();
                            updateParams.Add("@transactionid", transactionId);
                            updateParams.Add("@status", log.Status);

                            dataLibrary.SQLExecuteNonQuery(updateQuery, updateParams);
                        }
                    }
                    else
                    {
                        Console.WriteLine("TransactionId not found in payload.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error updating NFMS record. Details: {ex.Message}");
                }
                //}
            }
            catch
            {
                // swallow outer exception to avoid breaking execution flow
            }
            await Task.CompletedTask;
        }
        #endregion NFMS


        public async Task<bool> UpsertAsync(MeterinstallationParameter MIParameter)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    bool isTrue = IsMeterNumberExists(MIParameter.MeterNo, MIParameter.ConsumerNo);
                    if (!isTrue)
                        throw new Exception($"MeterInstallation not found for MeterNumber: {MIParameter.MeterNo}");

                    string updateQuery = @" UPDATE public.meterinstallation

                               SET
                                   consumno = COALESCE(NULLIF(@consumno, consumno), consumno),
                                   instltype = COALESCE(NULLIF(@instltype, instltype), instltype),
                                   instladds = COALESCE(NULLIF(@instladds, instladds), instladds),
                                   snctndload = COALESCE(NULLIF(@snctndload, snctndload), snctndload),
                                   trffctgry = COALESCE(NULLIF(@trffctgry, trffctgry), trffctgry),
                                   latitude = COALESCE(NULLIF(@latitude, latitude), latitude),
                                   longitude = COALESCE(NULLIF(@longitude, longitude), longitude),
                                   consumername = COALESCE(NULLIF(@consumername, consumername), consumername),
                                   externalctratio = COALESCE(NULLIF(@externalctratio, externalctratio), externalctratio),
                                   externalptratio = COALESCE(NULLIF(@externalptratio, externalptratio), externalptratio),
                                   ctratio = COALESCE(NULLIF(@ctratio, ctratio), ctratio),
                                   ptratio = COALESCE(NULLIF(@ptratio, ptratio), ptratio),
                                   mf = COALESCE(NULLIF(@mf, mf), mf)
                               WHERE lower(mtrno) = lower(@mtrno); ";
                    ParameterCollection parameters = new ParameterCollection();

                    parameters.Add("@consumno", MIParameter.ConsumerNo);
                    parameters.Add("@mtrno", MIParameter.MeterNo);
                    parameters.Add("@instltype", MIParameter.InstallType);
                    //parameters.Add("@instldate", MIParameter.InstallDate);
                    parameters.Add("@instladds", MIParameter.InstallAddress);
                    parameters.Add("@instlrmk", MIParameter.InstallRemark);
                    parameters.Add("@snctndload", MIParameter.SanctionedLoad);
                    parameters.Add("@trffctgry", MIParameter.TariffCategory);
                    parameters.Add("@latitude", MIParameter.Latitude);
                    parameters.Add("@longitude", MIParameter.Longitude);
                    parameters.Add("@consumername", MIParameter.ConsumerName);
                    parameters.Add("@externalctratio", MIParameter.ExternalCtRatio);
                    parameters.Add("@externalptratio", MIParameter.ExternalPtRatio);
                    parameters.Add("@ctratio", MIParameter.CtRatio);
                    parameters.Add("@ptratio", MIParameter.PtRatio);
                    parameters.Add("@mf", MIParameter.Mf);
                    int rows = (int)dataLibrary.SQLExecuteNonQuery(updateQuery, parameters, false);
                    return rows > 0;
                }
            }
            catch
            {
                return false;
            }
        }
        public async Task<List<CommonParameterRequest>> ProcessGetAllAsync(string status)
        {
            var list = new List<CommonParameterRequest>();
            using (DataLibraryHelper db = GetDataLibraryInstanceReadOnly())
            {
                string query = @"
        SELECT 
            accountno,
            consumername,
            mobilenumber,
            emailaddress,
            CASE 
                WHEN address2 IS NOT NULL AND address2 <> '' 
                THEN address1 || '$' || address2
                ELSE address1
            END AS address,
            latitude,
            longitude,
            meternumber,
            metertype,
            meterinstallationdate,
            multiplyingfactor,
            sanctionload,
            category,
            externalctratio,
            externalptratio,
            meterctratio,
            meterptratio,
            metermake
        FROM public.onboardingdata
        WHERE status = @status;";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@status", status);

                DataTable dt = db.SQLGetDataTable(query, null);

                foreach (DataRow row in dt.Rows)
                {
                    list.Add(new CommonParameterRequest
                    {
                        ConsumerNo = row["accountno"]?.ToString(),
                        ConsumerName = row["consumername"]?.ToString(),

                        Mobile = row["mobilenumber"]?.ToString(),
                        Email = row["emailaddress"]?.ToString(),
                        Address = row["address"]?.ToString(),
                        Latitude = row["latitude"] == DBNull.Value ? null : Convert.ToDecimal(row["latitude"]),
                        Longitude = row["longitude"] == DBNull.Value ? null : Convert.ToDecimal(row["longitude"]),

                        MeterNo = row["meternumber"]?.ToString(),
                        InstallType = row["metertype"]?.ToString(),
                        InstallDate = row["meterinstallationdate"] == DBNull.Value
                                        ? null
                                        : Convert.ToDateTime(row["meterinstallationdate"]),

                        Mf = row["multiplyingfactor"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(row["multiplyingfactor"]),

                        SanctionedLoad = row["sanctionload"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(row["sanctionload"]),

                        TariffCategory = row["category"]?.ToString(),

                        ExternalCtRatio = row["externalctratio"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(row["externalctratio"]),

                        ExternalPtRatio = row["externalptratio"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(row["externalptratio"]),

                        CtRatio = row["meterctratio"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(row["meterctratio"]),

                        PtRatio = row["meterptratio"] == DBNull.Value
                                ? null
                                : Convert.ToDecimal(row["meterptratio"]),

                        ManufacturerName = row["metermake"]?.ToString(),

                        Source = "DB"
                    });
                }
            }
            return list;
        }
        public DataTable GetFailedSyncData(string fromDate, string toDate, int batchSize)
        {
            DataTable resultTable = null;
            try
            {
                string query = @"SELECT * 
                     FROM get_meter_installation_failednsc(
                        @p_from_date::timestamp,
                        @p_to_date::timestamp,                      
                        @p_batch_size::int                        
                     )";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@p_from_date", fromDate ?? "");
                parameters.Add("@p_to_date", toDate ?? "");
                //parameters.Add("@p_attempt_count", attemptCount);
                parameters.Add("@p_batch_size", batchSize);
                //parameters.Add("@p_buffer_mins", bufferMins);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    resultTable = dataLibrary.SQLGetDataTable(query, parameters);
                }

                return resultTable;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<List<JVVNL_NSCDetails>> GetNSCFailedByConsumerNoAsync(string consumerNo)
        {
            try
            {
                string query = @"SELECT * FROM public.get_meter_installation_by_consumer(@consumerNo);";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@consumerNo", string.IsNullOrEmpty(consumerNo) ? (object)DBNull.Value : consumerNo);

                DataTable resultTable;

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    resultTable = await Task.Run(() => dataLibrary.SQLGetDataTable(query, parameters));
                }

                var result = new List<JVVNL_NSCDetails>();

                foreach (DataRow row in resultTable.Rows)
                {
                    result.Add(new JVVNL_NSCDetails
                    {
                        Id = row["id"] != DBNull.Value ? Convert.ToInt32(row["id"]) : 0,
                        ConsumerNo = row["consumno"]?.ToString(),
                        OldMeterNumber = row["oldmeternumber"]?.ToString(),
                        NewMeterNumber = row["newmtrno"]?.ToString(),
                        InstallDate = row["installdate"] != DBNull.Value ? Convert.ToDateTime(row["installdate"]) : (DateTime?)null,
                        ReplaceDate = row["replacedate"] != DBNull.Value ? Convert.ToDateTime(row["replacedate"]) : (DateTime?)null,
                        MeteringMode = row["meteringmode"]?.ToString(),
                        Manufacturer = row["manufacturer"]?.ToString(),
                        Phase = row["phase"]?.ToString(),
                        OfficeId = row["officeid"]?.ToString()
                    });
                }

                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public int SaveNSCLog(string requestJson, string responseJson, bool isSuccess, long applicationId)
        {
            int rowsAffected = -1;

            string sqlQuery = @"
                             INSERT INTO public.NscLog
                             (
                                 applicationid,
                                 requestpayload,
                                 responsepayload,
                                 createddate,
                                 updatedate,
                                 syncrequired
                             )
                             VALUES
                             (
                                 @applicationid,
                                 @requestpayload,
                                 @responsepayload,
                                 NOW(),
                                 NOW(),
                                 @syncrequired
                             )
                             ON CONFLICT (applicationid)
                             DO UPDATE SET
                                 requestpayload = EXCLUDED.requestpayload,
                                 responsepayload = EXCLUDED.responsepayload,
                                 updatedate = NOW(),
                                 syncrequired = EXCLUDED.syncrequired;";

            var parameters = new ParameterCollection();

            parameters.Add("@applicationid", applicationId);
            parameters.Add("@requestpayload", requestJson);
            parameters.Add("@responsepayload", responseJson ?? (object)DBNull.Value);

            parameters.Add("@syncrequired", !isSuccess);

            using (var dataLibrary = base.GetDataLibraryInstance())
            {
                rowsAffected = Convert.ToInt32(
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true)
                );
            }

            return rowsAffected;
        }

        public DataTable GetFailedSyncData(string fromDate, string toDate, int attemptCount, int batchSize, int bufferMins)
        {
            DataTable resultTable = null;
            try
            {
                string query = @"SELECT * 
               FROM get_meter_installation_failednsc(
                  @p_from_date::timestamp,
                  @p_to_date::timestamp,                      
                  @p_batch_size::int                        
               )";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@p_from_date", fromDate ?? "");
                parameters.Add("@p_to_date", toDate ?? "");
                //parameters.Add("@p_attempt_count", attemptCount);
                parameters.Add("@p_batch_size", batchSize);
                //parameters.Add("@p_buffer_mins", bufferMins);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    resultTable = dataLibrary.SQLGetDataTable(query, parameters);
                }

                return resultTable;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        #region WFM-MDM-Integration
        public async Task<List<IncrementalCommonParameters>> GetData(string AMISPCode) //TODO: Missing functionality
        {
            var list = new List<IncrementalCommonParameters>();

            using (DataLibraryHelper db = GetDataLibraryInstance())
            {

                if (AMISPCode == "CSPDCL")
                {
                    string query = @"SELECT * FROM public.get_initialmastersync_data_cspdcl();";

                    DataTable dt = db.SQLGetDataTable(query, null);

                    foreach (DataRow row in dt.Rows)
                    {

                        list.Add(new IncrementalCommonParameters
                        {
                            // Request Details
                            RequestId = row["requestid"]?.ToString(),
                            AccountId = row["accountid"]?.ToString(),
                            ConsumerName = row["consumername"]?.ToString(),

                            // Address Details
                            Address1 = row["address1"]?.ToString(),
                            Address2 = row["address2"]?.ToString(),
                            Address3 = row["address3"]?.ToString(),
                            Pincode = row["pincode"]?.ToString(),

                            // Contact Details
                            MobileNumber = row["mobilenumber"]?.ToString(),
                            Email = row["email"]?.ToString(),

                            // Meter Details
                            MeterNumber = row["meternumber"]?.ToString(),
                            MeterMake = row["metermake"]?.ToString(),
                            MeterType = row["metertype"]?.ToString(),

                            MeterInstallDate =
                                string.IsNullOrWhiteSpace(row["meterinstalldate"]?.ToString())
                                    ? null
                                    : Convert.ToDateTime(row["meterinstalldate"])
                                        .ToString("yyyy-MM-dd"),

                            ConnectionDate =
                                string.IsNullOrWhiteSpace(row["connectiondate"]?.ToString())
                                    ? null
                                    : Convert.ToDateTime(row["connectiondate"])
                                        .ToString("yyyy-MM-dd"),

                            // Electrical Details
                            Load = row["load"]?.ToString(),
                            LoadUnit = row["loadunit"]?.ToString(),
                            Phase = row["phase"]?.ToString(),
                            SupplyVoltage = row["supplyvoltage"]?.ToString(),
                            MultiplyingFactor = row["multiplyingfactor"]?.ToString(),
                            Tariff = row["tariff"]?.ToString(),

                            // Hierarchy Details
                            DivisionCode = row["divisioncode"]?.ToString(),
                            SubdivisionCode = row["subdivisioncode"]?.ToString(),
                            FeederCode = row["feedercode"]?.ToString(),
                            DtrCode = row["dtrcode"]?.ToString(),
                            SubstationCode = row["substationcode"]?.ToString(),

                            // GIS Details
                            Latitude = row["latitude"]?.ToString(),
                            Longitude = row["longitude"]?.ToString(),

                            // Consumer Details
                            ConsumerType = row["consumertype"]?.ToString(),
                            ConnectionType = row["connectiontype"]?.ToString(),

                            // Status
                            Status = row["status"]?.ToString(),

                            // Project Source
                            Source = row["source"]?.ToString()
                        });
                    }
                }

                else if (AMISPCode == "DV02" ||  AMISPCode == "KE01" || AMISPCode == "PU03")

                {
                    string query = @"select *  from public.get_initialmastersync_data()";

                    DataTable dt = db.SQLGetDataTable(query, null);


                    foreach (DataRow row in dt.Rows)
                    {
                        string meterType = row["metertype"]?.ToString();

                        string phase = null;

                        if (meterType == "1PH-STSM" ||
                            meterType == "NSM1-PH" ||
                            meterType == "NBSM-1PH")
                        {
                            phase = "1-Phase";
                        }
                        else if (meterType == "NSM3-PH" ||
                                 meterType == "3PH-STSM" ||
                                 meterType == "NBSM-3PH" ||
                                 meterType == "3PLTCTSM" ||
                                 meterType == "3LTTOUSM" ||
                                 meterType == "3PNMLTSM" ||
                                 meterType == "HTNBTOUS" ||
                                 meterType == "HTCTPTSM" ||
                                 meterType == "HT-TOUSM")
                        {
                            phase = "3-Phase";
                        }
                        list.Add(new IncrementalCommonParameters
                        {
                            RequestId = row["requestid"]?.ToString(),
                            AccountId = row["accountid"]?.ToString(),
                            ConsumerName = row["consumername"]?.ToString(),
                            Address1 = row["address1"]?.ToString(),
                            Address2 = row["address2"]?.ToString(),
                            Address3 = row["address3"]?.ToString(),
                            Pincode = row["pincode"]?.ToString(),
                            MobileNumber = row["mobilenumber"]?.ToString(),
                            Email = row["email"]?.ToString(),
                            MeterNumber = row["meternumber"]?.ToString(),
                            MeterMake = row["metermake"]?.ToString(),
                            MeterType = row["metertype"]?.ToString(),
                            MeterInstallDate = row["meterinstalldate"] == DBNull.Value
                                ? null
                                : Convert.ToDateTime(row["meterinstalldate"]).ToString("yyyy-MM-dd"),

                            ConnectionDate = row["connectiondate"] == DBNull.Value
                                ? null
                                : Convert.ToDateTime(row["connectiondate"]).ToString("yyyy-MM-dd"),

                            Load = row["load"]?.ToString(),
                            LoadUnit = row["loadunit"]?.ToString(),
                            Phase = phase,
                            SupplyVoltage = row["supplytypecode"]?.ToString(),
                            MultiplyingFactor = row["multiplyingfactor"]?.ToString(),
                            Tariff = row["tariff"]?.ToString(),
                            DivisionCode = row["divisioncode"]?.ToString(),
                            SubdivisionCode = row["subdivisioncode"]?.ToString(),
                            FeederCode = row["feedercode"]?.ToString(),
                            DtrCode = row["dtrcode"]?.ToString(),
                            SubstationCode = row["substationcode"]?.ToString(),
                            Latitude = row["latitude"]?.ToString(),
                            Longitude = row["longitude"]?.ToString(),
                            ConsumerType = row["consumertype"]?.ToString(),
                            ConnectionType = row["connectiontype"]?.ToString(),
                            Status = row["status"]?.ToString(),
                            Source = row["source"]?.ToString()
                        });
                    }
                }
            }
            return list;
        }
        public async Task<List<UPPCLRequestknoUpdateParameters>> GetDataknoUpdate() //TODO: Missing functionality
        {
            var list = new List<UPPCLRequestknoUpdateParameters>();

            using (DataLibraryHelper db = GetDataLibraryInstance())
            {
                string query = @"SELECT * FROM fn_get_nsc_meter_details()";

                DataTable dt = db.SQLGetDataTable(query, null);


                foreach (DataRow row in dt.Rows)
                {
                    
                    list.Add(new UPPCLRequestknoUpdateParameters
                    {
                        consumerNo = row["accountid"]?.ToString(),
                        newMeterNumber = row["mtrno"]?.ToString(),
                        applicationID = row["applicationid"]?.ToString(),
                        accNo = row["accountid"]?.ToString(),
                        
                    });
                }
            }
            return list;
        }
        #endregion 

        public async Task<bool> InsertIntegrationSyncLogAsync(List<UPPCLRequestParameters> requests)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var request in requests)
                    {
                        string query = @"
                INSERT INTO integration_synclog
                (
                    changetype,
                    appid,
                    requestpayload,
                    status,
                    lastsyncdate,
                    createdon,
                   syncattempts
                )
                VALUES
                (
                    @changetype,
                    @appid,
                    @requestpayload,
                    @status,
                    @lastsyncdate,
                    @createdon,
                    @syncattempts
                );";

                        ParameterCollection parameters = new ParameterCollection();

                        parameters.Add("@changetype", "WFM_InitialSync");
                        parameters.Add("@appid", request.AccountId);
                        parameters.Add("@requestpayload",JsonConvert.SerializeObject(request));
                        parameters.Add("@status", "Received");
                        parameters.Add("@lastsyncdate", DateTime.Now);
                        parameters.Add("@createdon", DateTime.Now);
                        parameters.Add("@syncattempts", 0);


                        await dataLibrary.SQLExecuteNonQueryAsync(
                            query,
                            parameters,
                            false);
                    }

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
        public async Task<bool> InsertknoUpdateLogAsync(List<UPPCLRequestknoUpdateParameters> requests)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var request in requests)
                    {
                        string query = @"
                INSERT INTO integration_synclog
                (
                    changetype,
                    appid,
                    requestpayload,
                    status,
                    lastsyncdate,
                    createdon
                 
                )
                VALUES
                (
                    @changetype,
                    @appid,
                    @requestpayload,
                    @status,
                    @lastsyncdate,
                    @createdon
                    
                );";

                        ParameterCollection parameters = new ParameterCollection();

                        parameters.Add("@changetype", "WFM_knoUpdate");
                        parameters.Add("@appid", request.applicationID);
                        parameters.Add("@requestpayload",JsonConvert.SerializeObject(request));
                        parameters.Add("@status", "Received");
                        parameters.Add("@lastsyncdate", DateTime.Now);
                        parameters.Add("@createdon", DateTime.Now);                      

                        await dataLibrary.SQLExecuteNonQueryAsync(
                            query,
                            parameters,
                            false);
                    }

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
        //public async Task<int> SaveToDbWFMInitialAsync(string transactionId, string requestPayload, string responsepayload, string changeType, string status)
        //{
        //    try
        //    {
        //        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        //        {
        //            // 1. Update integration_synclog
        //            string syncLogQuery = @"
        //        UPDATE integration_synclog
        //        SET
        //            syncattempts = syncattempts + 1
        //            responsepayload = @responsepayload,
        //            status = @status,
        //            syncrequired = false,
        //            lastsyncdate = CURRENT_TIMESTAMP,
        //            updatedon = CURRENT_TIMESTAMP
        //        WHERE appid = @appid;";

        //            ParameterCollection parameters = new ParameterCollection();

        //            parameters.Add("@appid", transactionId ?? "NA");
        //            parameters.Add("@responsepayload", responsepayload ?? "");
        //            parameters.Add("@status", status ?? "");

        //            var rowsAffected = await dataLibrary.SQLExecuteNonQueryAsync(
        //                syncLogQuery,
        //                parameters,
        //                false);

        //            // 2. Update initialmastersync
        //            string initialMasterQuery;

        //            if (string.Equals(status, "SUCCESS",
        //                StringComparison.OrdinalIgnoreCase))
        //            {
        //                initialMasterQuery = @"
        //            UPDATE public.initialmastersync
        //            SET
        //                sync5 = @status,
        //                sync5remarks = @sync4remarks
        //            WHERE accountid = @appid;";
        //            }
        //            else
        //            {
        //                initialMasterQuery = @"
        //            UPDATE public.initialmastersync
        //            SET
        //                sync5remarks = @sync4remarks
        //            WHERE accountid = @appid;";
        //            }

        //            ParameterCollection sync5Params = new ParameterCollection();

        //            sync5Params.Add("@appid", transactionId ?? "NA");
        //            sync5Params.Add("@sync4remarks", responsepayload ?? "");
        //            sync5Params.Add("@status", status ?? "");

        //            await dataLibrary.SQLExecuteNonQueryAsync(
        //                initialMasterQuery,
        //                sync5Params,
        //                false);

        //            return Convert.ToInt32(rowsAffected);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine(
        //            $"[SaveToDbWFMInitialAsync] Error: {ex.Message}");

        //        return 0;
        //    }
        //}

        #region #BasedonAMISPCodeWFMMDMIntergation
        public async Task<int> SaveToDbWFMInitialAsync(string amispCode, string transactionId, string requestPayload, string responsePayload, string changeType, string status)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // Common update for Integration Sync Log
                    int rowsAffected = await UpdateIntegrationSyncLogAsync(
                        dataLibrary,
                        transactionId,
                        responsePayload,
                        status);

                    // Utility specific update
                    await UpdateUtilitySyncStatusAsync(
                        dataLibrary,
                        amispCode,
                        transactionId,
                        responsePayload,
                        status);

                    return rowsAffected;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SaveToDbWFMInitialAsync] {ex.Message}");
                return 0;
            }
        }
        private async Task<int> UpdateIntegrationSyncLogAsync( DataLibraryHelper dataLibrary, string transactionId, string responsePayload, string status)
        {
            const string query = @"
                                   UPDATE integration_synclog
                                   SET
                                       syncattempts = syncattempts + 1,
                                       responsepayload = @responsepayload,
                                       status = @status,
                                       syncrequired = false,
                                       lastsyncdate = CURRENT_TIMESTAMP,
                                       updatedon = CURRENT_TIMESTAMP
                                   WHERE appid = @appid;";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@appid", transactionId ?? "NA");
            parameters.Add("@responsepayload", responsePayload ?? string.Empty);
            parameters.Add("@status", status ?? string.Empty);
            object result = await dataLibrary.SQLExecuteNonQueryAsync(query, parameters, false);
            return Convert.ToInt32(result);
        }
        private async Task UpdateUtilitySyncStatusAsync(DataLibraryHelper dataLibrary, string amispCode, string transactionId, string responsePayload, string status)
        {
            switch (amispCode?.ToUpper())
            {
                case "DV02":
                case "KE01":
                case "PU03":
                case "UPPCL":
                    await UpdateUPPCLInitialSyncAsync(
                        dataLibrary,
                        transactionId,
                        responsePayload,
                        status);
                    break;

                case "CSPDCL":
                    await UpdateCSPDCLInitialSyncAsync(
                        dataLibrary,
                        transactionId,
                        responsePayload,
                        status);
                    break;

                

                default:
                    throw new NotSupportedException(
                        $"AMISPCode '{amispCode}' is not supported.");
            }
        }
        private async Task UpdateUPPCLInitialSyncAsync(DataLibraryHelper dataLibrary, string transactionId, string responsePayload, string status)
        {
            string query = status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase)
                ? @" UPDATE initialmastersync
                         SET
                             sync5=@status,
                             sync5remarks=@remarks
                         WHERE accountid=@appid;"
                             : @"
                         UPDATE initialmastersync
                         SET
                             sync5remarks=@remarks
                         WHERE accountid=@appid;";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@appid", transactionId ?? "NA");
            parameters.Add("@remarks", responsePayload ?? string.Empty);
            parameters.Add("@status", status ?? string.Empty);

            await dataLibrary.SQLExecuteNonQueryAsync(query, parameters, false);
        }

        private async Task UpdateCSPDCLInitialSyncAsync(DataLibraryHelper dataLibrary, string transactionId, string responsePayload, string status)
        {
            string query = status.Equals("SUCCESS", StringComparison.OrdinalIgnoreCase)
                ? @" UPDATE communicationlog
                     SET
                         sync1=@status,
                         sync1remarks=@remarks
                     WHERE appid=@appid;"
                         : @"
                     UPDATE communicationlog
                     SET
                         sync1remarks=@remarks
                     WHERE appid=@appid;";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@appid", transactionId ?? "NA");
            parameters.Add("@remarks", responsePayload ?? string.Empty);
            parameters.Add("@status", status ?? string.Empty);
            await dataLibrary.SQLExecuteNonQueryAsync(query, parameters, false);
        }

        #endregion

        public async Task<int> SaveToDbWFMknoUpdateAsync( string transactionId, string accountid, string requestPayload,string responsepayload, string changeType, string status)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    // Update integration_synclog using transactionId
                    string syncLogQuery = @"
                UPDATE integration_synclog
                SET
                    syncattempts = syncattempts + 1,
                    responsepayload = @responsepayload,
                    status = @status,
                    syncrequired = false,
                    lastsyncdate = CURRENT_TIMESTAMP,
                    updatedon = CURRENT_TIMESTAMP
                WHERE appid = @appid;";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@appid", transactionId ?? string.Empty);
                    parameters.Add("@responsepayload", responsepayload ?? string.Empty);
                    parameters.Add("@status", status ?? string.Empty);

                    var rowsAffected = await dataLibrary.SQLExecuteNonQueryAsync(
                        syncLogQuery,
                        parameters,
                        false);

                    // Normalize status
                    bool isSuccess =
                        string.Equals(status?.Trim(), "SUCCESS", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status?.Trim(), "SKIPPED", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status?.Trim(), "UPDATED", StringComparison.OrdinalIgnoreCase);

                    string initialMasterQuery;

                    if (isSuccess)
                    {
                        initialMasterQuery = @"
                    UPDATE public.initialmastersync
                    SET
                        sync6 = 'SUCCESS',
                        sync6remarks = @sync6remarks
                    WHERE accountid = @accountid;";
                    }
                    else
                    {
                        initialMasterQuery = @"
                    UPDATE public.initialmastersync
                    SET
                        sync6remarks = @sync6remarks
                    WHERE accountid = @accountid;";
                    }

                    ParameterCollection sync6Params = new ParameterCollection();
                    sync6Params.Add("@accountid", accountid ?? string.Empty);
                    sync6Params.Add("@sync6remarks", responsepayload ?? string.Empty);

                    await dataLibrary.SQLExecuteNonQueryAsync(
                        initialMasterQuery,
                        sync6Params,
                        false);

                    return Convert.ToInt32(rowsAffected);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"[SaveToDbWFMknoUpdateAsync] Error: {ex.Message}");

                return 0;
            }
        }


        public async Task<bool> SaveLoadExtensionTicket(
    string requestId,
    string meterNo,
    string requestPayload,
    string responsePayload,
    string status,
    string httpStatusCode)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    string query = @"
                insert into somloadexttickets
                (requestid, meterno, requestpayload, responsepayload, status, httpstatuscode)
                values
                (@requestid, @meterno, @requestpayload, @responsepayload, @status, @httpstatuscode);";

                    ParameterCollection parameters = new ParameterCollection();

                    parameters.Add("@requestid", requestId ?? "");
                    parameters.Add("@meterno", meterNo ?? "");

                    // requestPayload is already JSON/string ? do NOT serialize again
                    parameters.Add("@requestpayload", requestPayload ?? "");

                    parameters.Add("@responsepayload", responsePayload ?? "");
                    parameters.Add("@status", status ?? "");
                    parameters.Add("@httpstatuscode", httpStatusCode ?? "");

                    await dataLibrary.SQLExecuteNonQueryAsync(query, parameters, false);
                }

                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }
    }
}