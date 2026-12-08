using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Services;
using Npgsql;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using Providers;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;

namespace Providers.Repository
{
    public class VendorRepository : BaseApplicationRepository, IVendorRepository
    {
        public VendorRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT CmpnyName, WrkType, CntctPrsn, CntctDtl, Emailid, Adds, CreatedDate ";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM Vendor";

            string whereClause = " IsActive = true AND CmpnyName <> 'Utility'";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("companyName"))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }
                string companyName = rangeRequest.Search["companyName"].ToString();
                whereClause += $" CmpnyName {DataLibraryHelper.CaseInsensitiveLike()} @CmpnyName";
                parameters.Add("@CmpnyName", $"%{companyName}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.TableName = "Vendor";
                dataTable.Columns["CmpnyName"].ColumnName = "CompanyName";
                dataTable.Columns["WrkType"].ColumnName = "WorkType";
                dataTable.Columns["CntctPrsn"].ColumnName = "ContactPerson";
                dataTable.Columns["CntctDtl"].ColumnName = "ContactDetail";
                dataTable.Columns["EmailId"].ColumnName = "EmailID";
                dataTable.Columns["Adds"].ColumnName = "Address";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                //dataTable.Columns["IsActive"].ColumnName = "IsActive";
            }

            return dataTable;
        }

        public DataTable Get(string companyName, string workType, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT  CmpnyName, WrkType, CntctPrsn, CntctDtl, Emailid, Adds, CreatedDate FROM Vendor 
            WHERE CmpnyName = @CmpnyName AND WrkType = @WrkType AND IsActive = true";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@CmpnyName", companyName);
            parameters.Add("@WrkType", workType);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["CmpnyName"].ColumnName = "CompanyName";
                dataTable.Columns["WrkType"].ColumnName = "WorkType";
                dataTable.Columns["CntctPrsn"].ColumnName = "ContactPerson";
                dataTable.Columns["CntctDtl"].ColumnName = "ContactDetail";
                dataTable.Columns["EmailId"].ColumnName = "EmailID";
                dataTable.Columns["Adds"].ColumnName = "Address";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                //dataTable.Columns["IsActive"].ColumnName = "IsActive";
            }

            return dataTable;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string companyName = rangeRequest.Search["companyName"];

            string query = $@"SELECT CmpnyName FROM Vendor WHERE CmpnyName {DataLibraryHelper.CaseInsensitiveLike()} @CmpnyName AND IsActive = true";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@CmpnyName", $"%{companyName}%");

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    query += @$" AND CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    query += @$" AND CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            query = PaginationQuery(query, "CmpnyName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["CmpnyName"].ColumnName = "companyName";
            }

            return dataTable;
        }

        public string Add(Vendor vendorDetails, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO Vendor(CmpnyName, WrkType, CntctPrsn, CntctDtl, Emailid, Adds, CreatedDate, CreatedBy, IsActive)
	                            VALUES(@CmpnyName, @WrkType, @CntctPrsn, @CntctDtl, @EmailId, @Adds, @CreatedDate, @CreatedBy, @IsActive)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@CmpnyName", vendorDetails.CompanyName);
            parameters.Add("@WrkType", vendorDetails.WorkType);
            parameters.Add("@CntctPrsn", vendorDetails.ContactPerson);
            parameters.Add("@CntctDtl", vendorDetails.ContactDetail);
            parameters.Add("@EmailId", vendorDetails.EmailID);
            parameters.Add("@Adds", vendorDetails.Address);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add("@IsActive", true);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity.ToString();
        }

        public bool Update(UpdateVendor updateVendor, int tenantID, int userID)
        {
            bool result = true;
            string pvquery = string.Empty;

            if (updateVendor.IsUpdateRunningProjects == true)
            {
                pvquery = @"UPDATE projectvendors SET CntctPrsn = @CntctPrsn, CntctDtl = @CntctDtl, EmailId = @EmailId, Adds = @Adds
                            FROM Vendor as v WHERE projectvendors.CmpnyName = v.CmpnyName AND projectvendors.WrkType = v.WrkType
                            AND projectvendors.CntctPrsn = v.CntctPrsn AND projectvendors.CntctDtl = v.CntctDtl
                            AND projectvendors.EmailId = v.EmailId AND projectvendors.Adds = v.Adds
                            AND v.CmpnyName = @CmpnyName AND v.WrkType = @WrkType";
            }

            string sqlQuery = @"UPDATE Vendor SET WrkType = @WrkType, CmpnyName = @CmpnyName ,CntctPrsn = @CntctPrsn, CntctDtl = @CntctDtl, Emailid = @EmailId, Adds = @Adds WHERE CmpnyName = @CmpnyName ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@CmpnyName", updateVendor.CompanyName);
            parameters.Add("@WrkType", updateVendor.WorkType);
            parameters.Add("@CntctPrsn", updateVendor.ContactPerson);
            parameters.Add("@EmailId", updateVendor.EmailID);
            parameters.Add("@CntctDtl", updateVendor.ContactDetail);
            parameters.Add("@Adds", updateVendor.Address);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                if (!string.IsNullOrWhiteSpace(pvquery))
                {
                    result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(pvquery, parameters, false));
                }

                result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            return result;
        }

        public (bool, string) DeleteAssociation(string companyname, string worktype)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@CompanyName", companyname);
            parameters.Add("@WorkType", worktype);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    DeleteResponse data = JsonSerializer.Deserialize<DeleteResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("DeleteVendorAssociation", parameters, true)));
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

        public (bool, string) DeleteVendor(string companyname, string worktype)
        {
            bool result = true;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@CompanyName", companyname);
            parameters.Add("@WorkType", worktype);

            string sqlQuery = @"DELETE FROM Vendor WHERE Cmpnyname = @companyname and WrkType = @worktype";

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
    }
}