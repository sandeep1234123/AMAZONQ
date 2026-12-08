using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using Providers;

namespace Providers.Repository
{
    public class ModemRepository : BaseApplicationRepository, IModemRepository
    {
        public ModemRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            // string whereClause = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = $"SELECT modemNumber, Modem.prjctname,modemStatus," +
                                        $"mfrname,prdctnyr, prdctnmnth, modemfwver,modulefwver," +
                                        $"commsmode,seal1,seal2,Modem.createddate,Modem.createdby";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM Modem INNER JOIN project ON Modem.prjctname = project.prjctname ";
            string whereClause = " Modem.IsActive = true AND Project.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" Modem.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" Modem.CreatedDate < @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("modemNumber"))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }

                string modemNumber = rangeRequest.Search["modemNumber"].ToString();
                whereClause += $" MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @ModemNumber";
                parameters.Add("@ModemNumber", $"%{modemNumber}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "Modem.CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dataTable.Columns["prjctname"].ColumnName = "ProjectName";
                dataTable.Columns["mfrname"].ColumnName = "ManufactureName";
                dataTable.Columns["commsmode"].ColumnName = "CommunicationMode";
                dataTable.Columns["modemfwver"].ColumnName = "ModemFirmwareVersion";
                dataTable.Columns["modulefwver"].ColumnName = "ModuleFirmwareVersion";
                // dataTable.Columns["simid"].ColumnName = "SimId";
                dataTable.Columns["seal1"].ColumnName = "Seal1";
                dataTable.Columns["seal2"].ColumnName = "Seal2";
                dataTable.Columns["prdctnyr"].ColumnName = "ProductionYear";
                dataTable.Columns["prdctnmnth"].ColumnName = "ProductionMonth";
                dataTable.Columns["modemStatus"].ColumnName = "ModemStatus";
                dataTable.Columns["createddate"].ColumnName = "CreatedDate";
                dataTable.Columns["createdby"].ColumnName = "CreatedBy";

            }

            return dataTable;
        }
        public DataSet Get(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            DataTable dtModem = null;

            //Need to implement conditional statement for modem and DCU

            string query = $"SELECT modemNumber, prjctname, modemStatus," +
                           $"mfrname,prdctnyr, prdctnmnth, modemfwver,modulefwver,commsmode,seal1,seal2,seal3," +
                           $"sim1,sim2,createddate,createdby FROM Modem WHERE ModemNumber = @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", modemNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtModem = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtModem?.Rows.Count > 0)
            {
                dtModem.TableName = "Modem";
                dtModem.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dtModem.Columns["prjctname"].ColumnName = "ProjectName";
                dtModem.Columns["mfrname"].ColumnName = "ManufactureName";
                dtModem.Columns["commsmode"].ColumnName = "CommunicationMode";
                dtModem.Columns["modemfwver"].ColumnName = "ModemFirmwareVersion";
                dtModem.Columns["modulefwver"].ColumnName = "ModuleFirmwareVersion";
                dtModem.Columns["sim1"].ColumnName = "Sim1";
                dtModem.Columns["sim2"].ColumnName = "Sim2";
                dtModem.Columns["seal1"].ColumnName = "Seal1";
                dtModem.Columns["seal2"].ColumnName = "Seal2";
                dtModem.Columns["seal3"].ColumnName = "Seal3";
                dtModem.Columns["prdctnyr"].ColumnName = "ProductionYear";
                dtModem.Columns["prdctnmnth"].ColumnName = "ProductionMonth";
                dtModem.Columns["modemStatus"].ColumnName = "ModemStatus";
                dtModem.Columns["createddate"].ColumnName = "CreatedDate";
                dtModem.Columns["createdby"].ColumnName = "CreatedBy";

                dataset.Tables.Add(dtModem);
                dataset.Tables.Add(GetModemSeals(modemNumber));
            }

            return dataset;
        }
        private DataTable GetModemSeals(string modemNumber)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealNo, SealType, CreatedDate FROM ModemSeals WHERE modemNumber = @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", modemNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "ModemSeals";
                dataTable.Columns["SealNo"].ColumnName = "SealNumber";
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        public DataTable GetModemStatusHistory(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT CreatedDate, modemStatus, Rmks FROM ModemStatus WHERE modemNumber = @ModemNumber Order By CreatedDate DESC";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", modemNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "ModemStatus";
                dataTable.Columns["CreatedDate"].ColumnName = "Date";
                dataTable.Columns["ModemStatus"].ColumnName = "Status";
                dataTable.Columns["Rmks"].ColumnName = "Remarks";
            }

            return dataTable;
        }

        private DataTable GetModemStatus(string meterNumber)
        {
            DataTable dtModem = null;

            string query = $"SELECT ModemNumber, PrjctName, CreatedDate, modemstatus FROM Modem WHERE ModemNumber = @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtModem = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtModem?.Rows.Count > 0)
            {
                dtModem.TableName = "Modem";
                dtModem.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dtModem.Columns["PrjctName"].ColumnName = "ProjectName";
                dtModem.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dtModem.Columns["modemstatus"].ColumnName = "ModemStatus";
            }

            return dtModem;
        }

        public string GetModemStatus(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string modemStatus = string.Empty;

            string query = $"SELECT modemstatus FROM modem WHERE modemNumber = @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", modemNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                modemStatus = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));
            }

            return modemStatus;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string modemNumber = rangeRequest.Search["modemNumber"];

            string query = $@"SELECT ModemNumber,modem.CreatedDate FROM modem INNER JOIN Project ON modem.PrjctName = Project.PrjctName  
                      WHERE modem.IsActive = true AND Project.IsActive = true AND modemnumber {DataLibraryHelper.CaseInsensitiveLike()} @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", $"%{modemNumber}%");

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.TryGetValue("installation", out var value))
                {
                    if (value != null)
                    {
                        List<string> installation = value as List<string>;
                        query += $" AND ModemStatus in ({string.Join(',', installation.Select(i => $"'{i}'"))})";
                    }
                }

                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    query += @$" AND modem.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    query += @$" AND modem.CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }
            query = PaginationQuery(query, "modemnumber", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["modemNumber"].ColumnName = "modemNumber";

            }

            return dataTable;
        }

        public string Add(Modem modem, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO modem (modemnumber, prjctname, mfrname, commsmode, modemfwver, modulefwver, sim1, seal1, seal2, prdctnyr, prdctnmnth, modemstatus, rmks, IsActive, CreatedDate, CreatedBy) 
                                VALUES (@modemnumber, @prjctname, @mfrname, @commsmode, @modemfwver, @modulefwver, @sim1, @seal1, @seal2, @prdctnyr, @prdctnmnth, @modemstatus, @rmks, @IsActive, @CreatedDate, @CreatedBy);
                                INSERT INTO ModemStatus(ModemNumber, ModemStatus, Rmks, CreatedDate, CreatedBy) VALUES(@ModemNumber, @modemStatus, @Rmks, @CreatedDate, @CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@modemnumber", modem.ModemNumber);
            parameters.Add("@prjctname", modem.ProjectName);
            parameters.Add("@mfrname", modem.ManufactureName);
            parameters.Add("@commsmode", modem.CommunicationMode);
            parameters.Add("@modemfwver", modem.ModemFirmwareVersion);
            parameters.Add("@modulefwver", modem.ModuleFirmwareVersion);
            parameters.Add("@sim1", modem.Sim1);
            parameters.Add("@seal1", modem.Seal1);
            parameters.Add("@seal2", modem.Seal2);
            parameters.Add("@prdctnyr", modem.ProductionYear);
            parameters.Add("@prdctnmnth", modem.ProductionMonth);
            parameters.Add("@rmks", modem.Remarks);
            parameters.Add("@modemstatus", modem.ModemStatus);
            parameters.Add("@IsActive", true);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                if (identity > 0)
                {
                    ParameterCollection spParameters = new ParameterCollection();
                    spParameters.Add("@modemnumber", modem.ModemNumber);
                    dataLibrary.SQLExecuteStoreProcedure("postmodemcreation", spParameters);
                }
            }

            if (identity > 0)
            {
                AddModemSeals(modem.ModemNumber, modem.ModemSeals, userID);
            }

            return identity.ToString();
        }

        public bool Update(Modem modem, int tenantID, int userID)
        {
            bool identity = false;

            DataTable dataTable = GetModemStatus(modem.ModemNumber);

            if (dataTable.Rows.Count > 0)
            {
                string sqlQuery = @"UPDATE Modem SET PrjctName = @PrjctName, MfrName = @MfrName, CommsMode = @CommsMode, modemFwVer = @modemFwVer,
                                Sim1 = @Sim1, seal1 = @seal1, seal2 = @seal2, PrdctnYr = @PrdctnYr, PrdctnMnth = @PrdctnMnth, ModemStatus = @ModemStatus, Rmks = @Rmks
                                WHERE modemNumber = @modemNumber;
                                DELETE FROM ModemSeals WHERE modemNumber = @modemNumber;";


                if (!string.IsNullOrEmpty(modem.ModemStatus) && dataTable.Rows[0].ReadString("ModemStatus") != modem.ModemStatus)
                {
                    sqlQuery += "INSERT INTO ModemStatus(ModemNumber, ModemStatus, Rmks, CreatedDate, CreatedBy) VALUES(@ModemNumber, @modemStatus, @Rmks, @CreatedDate, @CreatedBy)";
                }

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@modemnumber", modem.ModemNumber);
                parameters.Add("@prjctname", modem.ProjectName);
                parameters.Add("@mfrname", modem.ManufactureName);
                parameters.Add("@commsmode", modem.CommunicationMode);
                parameters.Add("@modemfwver", modem.ModemFirmwareVersion);
                parameters.Add("@modulefwver", modem.ModuleFirmwareVersion);
                parameters.Add("@sim1", modem.Sim1);
                parameters.Add("@seal1", modem.Seal1);
                parameters.Add("@seal2", modem.Seal2);
                parameters.Add("@prdctnyr", modem.ProductionYear);
                parameters.Add("@prdctnmnth", modem.ProductionMonth);
                parameters.Add("@rmks", modem.Remarks);
                parameters.Add("@modemstatus", modem.ModemStatus);
                parameters.Add("@IsActive", true);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }

                if (identity == true)
                {
                    AddModemSeals(modem.ModemNumber, modem.ModemSeals, userID);
                }
            }

            return identity;
        }

        public (bool, string) DeleteAssociation(string modemnumber)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@modemno", modemnumber);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    DeleteResponse data = JsonSerializer.Deserialize<DeleteResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("DeleteModemAssociation", parameters, true)));
                    result = data.CanDelete;
                    errorMessage = data.Message;
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }
            }

            return (result, errorMessage);
        }

        public (bool, string) DeleteModem(string modemNumber)
        {
            bool result = true;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", modemNumber);

            string sqlQuery = @"DELETE FROM Modem Where ModemNumber = @ModemNumber;
                                DELETE FROM ModemSeals WHERE modemNumber = @modemNumber;;
                                DELETE FROM ModemStatus WHERE modemNumber = @modemNumber";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                if (!Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false)))
                {
                    result = false;
                    errorMessage = "Bad Request";
                }
            }

            return (result, errorMessage);
        }

        public void AddModemSeals(string modemNumber, List<ModemSeal> modemSeal, int userID)
        {
            string sqlQuery = @"INSERT INTO ModemSeals(modemNumber,SealNo,SealType,CreatedDate,CreatedBy) VALUES (@modemNumber,@SealNo,@SealType,@CreatedDate,@CreatedBy)";

            foreach (var modemseal in modemSeal)
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@modemNumber", modemNumber);
                parameters.Add("@SealNo", modemseal.SealNumber);
                parameters.Add("@SealType", modemseal.SealType);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

    }
}
