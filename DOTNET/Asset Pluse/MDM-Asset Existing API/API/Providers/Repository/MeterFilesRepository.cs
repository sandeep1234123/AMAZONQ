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
    public class MeterFilesRepository : BaseRepository, IMeterFilesRepository
    {
        public MeterFilesRepository(ConsumerStoreContext consumerStoreContext) : base(consumerStoreContext)
        {

        }
        public DataTable GetMeterFiles(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID)
        {
            string query = string.Empty;

            string selectQueryForList = @"SELECT DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, CreatedDate, CreatedBy";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterFiles ";

            ParameterCollection parameters = new ParameterCollection();

            if (rangeRequest.AdditionalFilters?.Count > 0 && rangeRequest.AdditionalFilters.ContainsKey("DlvryChlnNo"))
            {
                string consumerNumber = rangeRequest.AdditionalFilters["DlvryChlnNo"];
                query += @" WHERE DlvryChlnNo = @DlvryChlnNo  ";
                parameters.Add("@DlvryChlnNo", consumerNumber);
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
                dataTable.Columns["DlvryChlnNo"].ColumnName = "DlvryChlnNo";
                dataTable.Columns["DsptchInstrctnNo"].ColumnName = "DsptchInstrctnNo";
                dataTable.Columns["InspctnRpt"].ColumnName = "InspctnRpt";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataTable.Columns["CreatedBy"].ColumnName = "CreatedBy";
            }


            return dataTable;
        }

        public DataTable GetMeterFilesDetails(string DlvryChlnNo, int tenantID, int userID)
        {

            string query = @"SELECT DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, CreatedDate, CreatedBy WHERE Id = @id";

            //SELECT ConsumerNumber,ConsumerName,BillingAddress,MobileNumber,
            //                EmailId,ConsumerCategory,CreatedDate FROM Consumers WHERE ConsumerNumber=@ConsumerNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@id", DlvryChlnNo);
            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["DlvryChlnNo"].ColumnName = "DlvryChlnNo";
                dataTable.Columns["DsptchInstrctnNo"].ColumnName = "DsptchInstrctnNo";
                dataTable.Columns["InspctnRpt"].ColumnName = "InspctnRpt";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataTable.Columns["CreatedBy"].ColumnName = "CreatedBy";
            }

            return dataTable;
        }
        public int AddMeterFiles(MeterFiles MeterFilesDetails, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO MeterFiles(DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, CreatedDate, CreatedBy)
	                            VALUES(@DlvryChlnNo, @DsptchInstrctnNo, @InspctnRpt, @CreatedDate, @CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@DlvryChlnNo", MeterFilesDetails.DlvryChlnNo);
            parameters.Add("@DsptchInstrctnNo", MeterFilesDetails.DsptchInstrctnNo);
            parameters.Add("@InspctnRpt", MeterFilesDetails.InspctnRpt);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            return identity;
        }

        public void UpdateMeterFiles(string MeterFilesNo, MeterFiles MeterFilesDetails, int tenantID, int userID)
        {
            string sqlQuery = @"UPDATE MeterFiles SET DlvryChlnNo = @DlvryChlnNo, DsptchInstrctnNo = @DsptchInstrctnNo, 
                                InspctnRpt = @InspctnRpt,WHERE id = @id";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@id", MeterFilesNo);
            parameters.Add("@DlvryChlnNo", MeterFilesDetails.DlvryChlnNo);
            parameters.Add("@DsptchInstrctnNo", MeterFilesDetails.DsptchInstrctnNo);
            parameters.Add("@InspctnRpt", MeterFilesDetails.InspctnRpt);


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }

        public DataTable SearchMeterFiles(string DlvryChlnNo, int tenantID, int userID)
        {
            string query = $"SELECT DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, CreatedDate WHERE Id = @id " +
                      $" WHERE DlvryChlnNo {DataLibraryHelper.CaseInsensitiveLike()} '%{DlvryChlnNo}%' " +
                      $" ORDER BY CreatedDate DESC OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY;";

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["DlvryChlnNo"].ColumnName = "DlvryChlnNo";
                dataTable.Columns["DsptchInstrctnNo"].ColumnName = "DsptchInstrctnNo";
                dataTable.Columns["InspctnRpt"].ColumnName = "InspctnRpt";
            }

            return dataTable;
        }


    }
}
