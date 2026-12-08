using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class MeterSealsRepository : BaseRepository, IMeterSealsRepository
    {
        public MeterSealsRepository(ConsumerStoreContext consumerStoreContext) : base(consumerStoreContext)
        {

        }
        public DataTable GetMeterSeals(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID)
        {
            string query = string.Empty;

            string selectQueryForList = @"SELECT MtrNo,SealNo,SealType,CreatedDate,CreatedBy";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterSeals ";

            ParameterCollection parameters = new ParameterCollection();

            if (rangeRequest.AdditionalFilters?.Count > 0 && rangeRequest.AdditionalFilters.ContainsKey("SealNo"))
            {
                string consumerNumber = rangeRequest.AdditionalFilters["SealNo"];
                query += @" WHERE SealNo = @SealNo  ";
                parameters.Add("@SealNo", consumerNumber);
            }

            if (!isCountRequired)
            {
                query = base.PaginationQuery(query, "CreatedDate", "desc", rangeRequest.End - rangeRequest.Start, rangeRequest.Start, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["MtrNo"].ColumnName = "MtrNo";
                dataTable.Columns["SealNo"].ColumnName = "SealNo";
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataTable.Columns["CreatedBy"].ColumnName = "CreatedBy";
            }


            return dataTable;
        }
        public DataTable GetMeterSealsDetails(string MtrNo, int tenantID, int userID)
        {
            string query = @"SELECT MtrNo,SealNo,SealType,CreatedDate,CreatedBy
                                FROM MeterSeals WHERE Id=@Id";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", MtrNo);
            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MtrNo"].ColumnName = "MtrNo";
                dataTable.Columns["SealNo"].ColumnName = "SealNo";
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataTable.Columns["CreatedBy"].ColumnName = "CreatedBy";

            }

            return dataTable;
        }
        public int AddMeterSeals(MeterSeals MeterSealsDetails, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO MeterSeals(MtrNo,SealNo,SealType,CreatedDate,CreatedBy) 
                VALUES (@MtrNo,@SealNo,@SealType,@CreatedDate,@CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", MeterSealsDetails.MtrNo);
            parameters.Add("@SealNo", MeterSealsDetails.SealNo);
            parameters.Add("@SealType", MeterSealsDetails.SealType);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            return identity;
        }



        public void UpdateMeterSeals(string MeterSealsNumber, MeterSeals MeterSealsDetails, int tenantID, int userID)
        {
            string sqlQuery = @"UPDATE MeterSeals SET SealNo=@SealNo,MtrNo=@MtrNo,SealType=@SealType
                 WHERE Id = @Id";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@id", MeterSealsNumber);
            parameters.Add("@MtrNo", MeterSealsDetails.MtrNo);
            parameters.Add("@SealNo", MeterSealsDetails.SealNo);
            parameters.Add("@SealType", MeterSealsDetails.SealType);


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }

        public DataTable SearchMeterSeals(string MtrNo, int tenantID, int userID)
        {
            //SELECT MtrNo,SealNo,SealType,CreatedDate,CreatedBy

            string query = $"SELECT MtrNo,SealN,SealType FROM MeterSeals WHERE Id = @id " +
                      $" WHERE MtrNo {DataLibraryHelper.CaseInsensitiveLike()} '%{MtrNo}%' " +
                      $" ORDER BY CreatedDate DESC OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY;";

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MtrNo"].ColumnName = "MtrNo";
                dataTable.Columns["SealNo"].ColumnName = "SealNo";
                dataTable.Columns["SealType"].ColumnName = "SealType";
            }

            return dataTable;
        }


    }
}
