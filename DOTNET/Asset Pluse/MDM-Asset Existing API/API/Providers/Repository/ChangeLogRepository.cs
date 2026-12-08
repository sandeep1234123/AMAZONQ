using Genus.IoT.DataPersistence;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class ChangeLogRepository : BaseApplicationRepository,IChangeLogRepository
    {
       

        public ChangeLogRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public async Task<List<ChangeLog>> GetAllAsync(ChangeLogRequest request)
        {
            try
            {
                List<ChangeLog> records = new List<ChangeLog>();

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstanceReadOnly())
                {
                    // Call PostgreSQL function get_changelogs_paged with parameters from request
                    var sqlParameters = new ParameterCollection();
                    sqlParameters.Add("@p_page_number", request.PageNumber);
                    sqlParameters.Add("@p_page_size", request.PageSize);
                    sqlParameters.Add("@p_change_type",string.IsNullOrWhiteSpace(request.ChangeType)? "all":request.ChangeType);
                    sqlParameters.Add("@p_status",string.IsNullOrWhiteSpace(request.Status) ? "all" : request.Status);
                    sqlParameters.Add("@p_fromdate", request.FromDate?.Date);
                    sqlParameters.Add("@p_todate", request.ToDate?.Date);

                    string query = @"SELECT 
                        id,
                        payloadid,
                        entityid,
                        changetype,
                        operation,
                        oldcode,
                        oldname,
                        newcode,
                        newname,
                        fullpayload,
                        updatedat,
                        statusremarks,
                        isactive,
                        payloadnextid,
                        total_received,
                        success_count,
                        failed_count
                    FROM public.get_changelogs_paged(@p_page_number, @p_page_size, @p_change_type, @p_status, @p_fromdate::date, @p_todate::date);";

                    DataTable dataTable = await dataLibrary.SQLGetDataTableAsync(query, sqlParameters);

                    foreach (DataRow row in dataTable.Rows)
                    {
                        try
                        {
                            var record = new ChangeLog
                            {
                                Id = Convert.ToInt32(row["id"]),
                                PayloadId = row["payloadid"]?.ToString(),
                                EntityId = row["entityid"]?.ToString(),
                                ChangeType = row["changetype"]?.ToString(),
                                Operation = row["operation"]?.ToString(),
                                OldCode = row["oldcode"]?.ToString(),
                                OldName = row["oldname"]?.ToString(),
                                NewCode = row["newcode"]?.ToString(),
                                NewName = row["newname"]?.ToString(),
                                FullPayload = row["fullpayload"]?.ToString(),
                                UpdatedAt = row.Field<DateTime>("updatedat"),
                                StatusRemarks = row["statusremarks"]?.ToString(),
                                IsActive = row.Field<bool>("isactive"),
                                PayloadNextId = row["payloadnextid"]?.ToString(),
                                TotalCount = row.IsNull("total_received") ? (long?)null : Convert.ToInt64(row["total_received"]),
                                SuccessCount = row.IsNull("success_count") ? (long?)null : Convert.ToInt64(row["success_count"]),
                                FailedCount = row.IsNull("failed_count") ? (long?)null : Convert.ToInt64(row["failed_count"])
                            };

                            records.Add(record);
                        }
                        catch (Exception ex)
                        {
                            // Log or throw detailed error with row context
                            throw new Exception($"Error processing ChangeLog record. Row Id: {row["id"]}. Details: {ex.Message}", ex);
                        }
                    }
                }

                return records;
            }
            catch (Exception ex)
            {
                // Log the error and return empty list
                Console.WriteLine($"Error fetching ChangeLogs: {ex.Message}");
                return new List<ChangeLog>();
            }
        }
    }
}
