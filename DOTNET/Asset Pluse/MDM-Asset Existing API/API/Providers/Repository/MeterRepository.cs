using Dapper;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Providers;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using static Dapper.SqlMapper;

namespace Providers.Repository
{
    public class MeterRepository : BaseApplicationRepository, IMeterRepository
    {
        public MeterRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            // string whereClause = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = $"SELECT MtrNo, Meter.PrjctName, RcvdDate, MtrStatus, MfrName, MtrngMode, PymntMode, Phase, CTWC, CtRatio, PtRatio, " +
                $"PrdctnYr, PrdctnMnth, Wire, Class, MtrConst, CurrRtgMin, CurrRtgMax, VltgRtg, DgtlDigit, MltplctnFctr, FwVer, CommsMode, " +
                $"NicSrlNo, NicHwVer, NicFwVer, SimId, MtrIPAdds, DlvryChlnDate, DsptchDate, Meter.CreatedDate";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM Meter INNER JOIN Project ON Meter.PrjctName = Project.PrjctName ";
            string whereClause = " Meter.IsActive = true AND Project.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" Meter.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" Meter.CreatedDate < @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("meterNumber"))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }

                string meterNumber = rangeRequest.Search["meterNumber"].ToString();
                whereClause += $" MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MeterNumber";
                parameters.Add("@MeterNumber", $"%{meterNumber}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "Meter.CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["PrjctName"].ColumnName = "ProjectName";
                dataTable.Columns["MfrName"].ColumnName = "ManufactureName";
                dataTable.Columns["CommsMode"].ColumnName = "CommunicationMode";
                dataTable.Columns["Phase"].ColumnName = "Phase";
                dataTable.Columns["Wire"].ColumnName = "Wire";
                dataTable.Columns["Class"].ColumnName = "Class";
                dataTable.Columns["MtrConst"].ColumnName = "MeterConstant";
                dataTable.Columns["CurrRtgMin"].ColumnName = "CurrentRatingMin";
                dataTable.Columns["CurrRtgMax"].ColumnName = "CurrentRatingMax";
                dataTable.Columns["VltgRtg"].ColumnName = "VoltageRating";
                dataTable.Columns["MtrngMode"].ColumnName = "MeteringMode";
                dataTable.Columns["CTWC"].ColumnName = "CTWC";
                dataTable.Columns["CtRatio"].ColumnName = "CtRatio";
                dataTable.Columns["PtRatio"].ColumnName = "PtRatio";
                dataTable.Columns["FwVer"].ColumnName = "FirmwareVersion";
                dataTable.Columns["NicFwVer"].ColumnName = "NicFwVersion";
                dataTable.Columns["NicHwVer"].ColumnName = "NicHwVersion";
                dataTable.Columns["SimId"].ColumnName = "SimId";
                dataTable.Columns["MtrIPAdds"].ColumnName = "MeterIPAddress";
                dataTable.Columns["DgtlDigit"].ColumnName = "DigitalDigit";
                dataTable.Columns["DsptchDate"].ColumnName = "DispatchDate";
                dataTable.Columns["DlvryChlnDate"].ColumnName = "DeliveryChallanDate";
                dataTable.Columns["RcvdDate"].ColumnName = "ReceivedDate";
                dataTable.Columns["NicSrlNo"].ColumnName = "NicSerialNumber";
                dataTable.Columns["MltplctnFctr"].ColumnName = "MultiplicationFactor";
                dataTable.Columns["PymntMode"].ColumnName = "PaymentMode";
                dataTable.Columns["PrdctnYr"].ColumnName = "ProductionYear";
                dataTable.Columns["PrdctnMnth"].ColumnName = "ProductionMonth";
                dataTable.Columns["MtrStatus"].ColumnName = "MeterStatus";
                // dataTable.Columns["IsActive"].ColumnName = "IsActive";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }
        public DataTable ProjectName(
     RangeRequest rangeRequest,
     int tenantID,
     int userID,
     bool isDebuggingEnabled = false)
        {
            string query;
            ParameterCollection parameters = new ParameterCollection();

            query = @"SELECT Meter.PrjctName
              FROM Meter
              INNER JOIN Project
                  ON Meter.PrjctName = Project.PrjctName
              WHERE Meter.IsActive = true
                AND Project.IsActive = true
              ORDER BY Meter.CreatedDate DESC limit 1";

            DataTable dataTable;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["PrjctName"].ColumnName = "ProjectName";
            }

            return dataTable;
        }
        public DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            DataTable dtMeter = null;

            string query = $"SELECT MtrNo, PrjctName, RcvdDate, Mtrstatus, MfrName, MtrngMode, PymntMode, Phase, CTWC, CtRatio, PtRatio, " +
                $"PrdctnYr, PrdctnMnth, Wire, Class, MtrConst, CurrRtgMin, CurrRtgMax, VltgRtg, DgtlDigit, MltplctnFctr, FwVer, CommsMode, " +
                $"NicSrlNo, NicHwVer, NicFwVer, SimId, MtrIPAdds, DlvryChlnDate, DsptchDate ,CreatedDate, MtrFileId FROM Meter WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtMeter = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtMeter?.Rows.Count > 0)
            {
                dtMeter.TableName = "Meter";
                dtMeter.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtMeter.Columns["PrjctName"].ColumnName = "ProjectName";
                dtMeter.Columns["MfrName"].ColumnName = "ManufactureName";
                dtMeter.Columns["CommsMode"].ColumnName = "CommunicationMode";
                dtMeter.Columns["Phase"].ColumnName = "Phase";
                dtMeter.Columns["Wire"].ColumnName = "Wire";
                dtMeter.Columns["Class"].ColumnName = "Class";
                dtMeter.Columns["MtrConst"].ColumnName = "MeterConstant";
                dtMeter.Columns["CurrRtgMin"].ColumnName = "CurrentRatingMin";
                dtMeter.Columns["CurrRtgMax"].ColumnName = "CurrentRatingMax";
                dtMeter.Columns["VltgRtg"].ColumnName = "VoltageRating";
                dtMeter.Columns["MtrngMode"].ColumnName = "MeteringMode";
                dtMeter.Columns["CTWC"].ColumnName = "CTWC";
                dtMeter.Columns["CtRatio"].ColumnName = "CtRatio";
                dtMeter.Columns["PtRatio"].ColumnName = "PtRatio";
                dtMeter.Columns["FwVer"].ColumnName = "FirmwareVersion";
                dtMeter.Columns["NicFwVer"].ColumnName = "NicFwVersion";
                dtMeter.Columns["NicHwVer"].ColumnName = "NicHwVersion";
                dtMeter.Columns["SimId"].ColumnName = "SimId";
                dtMeter.Columns["MtrIPAdds"].ColumnName = "MeterIPAddress";
                dtMeter.Columns["DgtlDigit"].ColumnName = "DigitalDigit";
                dtMeter.Columns["DsptchDate"].ColumnName = "DispatchDate";
                dtMeter.Columns["DlvryChlnDate"].ColumnName = "DeliveryChallanDate";
                dtMeter.Columns["RcvdDate"].ColumnName = "ReceivedDate";
                dtMeter.Columns["NicSrlNo"].ColumnName = "NicSerialNumber";
                dtMeter.Columns["MltplctnFctr"].ColumnName = "MultiplicationFactor";
                dtMeter.Columns["PymntMode"].ColumnName = "PaymentMode";
                dtMeter.Columns["PrdctnYr"].ColumnName = "ProductionYear";
                dtMeter.Columns["PrdctnMnth"].ColumnName = "ProductionMonth";
                dtMeter.Columns["MtrStatus"].ColumnName = "MeterStatus";
                //dtMeter.Columns["IsActive"].ColumnName = "IsActive";
                dtMeter.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataset.Tables.Add(dtMeter);
                dataset.Tables.Add(GetMeterSeals(meterNumber));

                if (!string.IsNullOrWhiteSpace(dtMeter.Rows[0]["MtrFileId"].ToString()))
                {
                    dataset.Tables.Add(GetMeterFiles(dtMeter.Rows[0].ReadInteger("MtrFileId")));
                }
            }

            return dataset;
        }

        public DataTable GetStatusHistory(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT CreatedDate, MtrStatus, Rmks FROM MeterStatus WHERE MtrNo = @MtrNo Order By CreatedDate DESC";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "MeterStatus";
                dataTable.Columns["CreatedDate"].ColumnName = "Date";
                dataTable.Columns["MtrStatus"].ColumnName = "Status";
                dataTable.Columns["Rmks"].ColumnName = "Remarks";
            }

            return dataTable;
        }

        public string GetMeterStatus(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string meterStatus = string.Empty;

            string query = $"SELECT MtrStatus FROM Meter WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                meterStatus = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));
            }

            return meterStatus;
        }


        public MeterStatusResult? GetMeterStatusCondition(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                var parameters = new DynamicParameters();
                parameters.Add("@p_mtrno", meterNumber);
                return dataLibrary.CallFunctionForFirstOrDefault<MeterStatusResult>("public.get_check_meter_status_condition_createdby", parameters);
            }
        }

        public string checkMeterCreatedby(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string checkCreatedby = "1";

            string query = $"SELECT createdby FROM meterinstallation WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                object result = dataLibrary.ExecuteScalar(query, parameters);

                if (result != null && result != DBNull.Value)
                {
                    checkCreatedby = Convert.ToString(result);
                }
            }

            return checkCreatedby;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string meterNumber = rangeRequest.Search["meterNumber"];

            string query = $@"SELECT MtrNo, Phase, CTWC, Meter.CreatedDate FROM Meter INNER JOIN Project ON Meter.PrjctName = Project.PrjctName  
                              WHERE Meter.IsActive = true AND Project.IsActive = true AND MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", $"%{meterNumber}%");

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.TryGetValue("installation", out var value))
                {
                    if (value != null)
                    {
                        List<string> installation = value as List<string>;
                        query += $" AND MtrStatus in ({string.Join(',', installation.Select(i => $"'{i}'"))})";
                    }
                }

                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    query += @$" AND Meter.CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    query += @$" AND Meter.CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            query = PaginationQuery(query, "MtrNo", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MtrNo"].ColumnName = "meterNumber";
                dataTable.Columns["Phase"].ColumnName = "phase";
                dataTable.Columns["CTWC"].ColumnName = "ctwc";
            }

            return dataTable;
        }

        public string Add(Meter meter, int tenantID, int userID)
        {
            int identity = -1;

            string meterFileId = AddMeterFiles(meter);

            string sqlQuery = @"INSERT INTO Meter (MtrNo,PrjctName, MfrName, CommsMode, Phase, Wire, Class, MtrConst, CurrRtgMin, CurrRtgMax, VltgRtg, MtrngMode, CTWC, CtRatio, PtRatio, FwVer, NicFwVer, 
                                NicHwVer, SimId, MtrIPAdds, DgtlDigit, DsptchDate, DlvryChlnDate, RcvdDate, NicSrlNo, MltplctnFctr, PymntMode, PrdctnYr, PrdctnMnth, MtrFileId, MtrStatus, Rmks, IsActive, CreatedDate) 
                                VALUES (@MtrNo, @PrjctName, @MfrName, @CommsMode, @Phase, @Wire, @Class, @MtrConst, @CurrRtgMin, @CurrRtgMax, @VltgRtg, @MtrngMode, @CTWC, @CtRatio, @PtRatio, @FwVer, @NicFwVer,
                                @NicHwVer, @SimId, @MtrIPAdds, @DgtlDigit, @DsptchDate, @DlvryChlnDate, @RcvdDate, @NicSrlNo, @MltplctnFctr, @PymntMode, @PrdctnYr, @PrdctnMnth,
                                @MtrFileId, @MtrStatus, @Rmks, @IsActive, @CreatedDate)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meter.MeterNumber);
            parameters.Add("@PrjctName", meter.ProjectName);
            parameters.Add("@MfrName", meter.ManufactureName);
            parameters.Add("@CommsMode", meter.CommunicationMode);
            parameters.Add("@Phase", meter.Phase);
            parameters.Add("@Wire", meter.Wire);
            parameters.Add("@Class", meter.Class);
            parameters.Add("@MtrConst", meter.MeterConstant);
            parameters.Add("@CurrRtgMin", meter.CurrentRatingMin);
            parameters.Add("@CurrRtgMax", meter.CurrentRatingMax);
            parameters.Add("@VltgRtg", meter.VoltageRating);
            parameters.Add("@MtrngMode", meter.MeteringMode);
            parameters.Add("@CTWC", meter.CTWC);
            parameters.Add("@CtRatio", meter.CtRatio);
            parameters.Add("@PtRatio", meter.PtRatio);
            parameters.Add("@FwVer", meter.FirmwareVersion);
            parameters.Add("@NicFwVer", meter.NicFwVersion);
            parameters.Add("@NicHwVer", meter.NicHwVersion);
            parameters.Add("@SimId", meter.SimId);
            parameters.Add("@MtrIPAdds", meter.MeterIPAddress);
            parameters.Add<Int64>("@DgtlDigit", meter.DigitalDigit);
            parameters.Add<DateTime>("@DsptchDate", meter.DispatchDate);
            parameters.Add<DateTime>("@DlvryChlnDate", meter.DeliveryChallanDate);
            parameters.Add<DateTime>("@RcvdDate", meter.ReceivedDate);
            parameters.Add("@NicSrlNo", meter.NicSerialNumber);
            parameters.Add("@MltplctnFctr", meter.MultiplicationFactor);
            parameters.Add("@PymntMode", meter.PaymentMode);
            parameters.Add<int>("@PrdctnYr", meter.ProductionYear);
            parameters.Add<int>("@PrdctnMnth", meter.ProductionMonth);

            parameters.Add("@MtrFileId", meterFileId);
            parameters.Add("@MtrStatus", meter.MeterStatus);
            parameters.Add("@Rmks", meter.Remarks);
            parameters.Add("@IsActive", true);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));

                if (identity > 0)
                {
                    ParameterCollection spParameters = new ParameterCollection();
                    spParameters.Add("@meternumber", meter.MeterNumber);
                    dataLibrary.SQLExecuteStoreProcedure("postmetercreation", spParameters);
                }
            }

            if (identity > 0)
            {
                AddMeterSeals(meter.MeterNumber, meter.MeterSeal, userID);
            }

            return identity.ToString();
        }

        public string AddMeterFiles(Meter meter)
        {
            int? identity = null;
            string files = string.Empty;
            string deliveryChallanNumber = string.Empty;
            string dispatchInstructionNumber = string.Empty;
            string inspectionReport = string.Empty;

            if (!string.IsNullOrWhiteSpace(meter.DeliveryChallanNumber))
            {
                deliveryChallanNumber = meter.DeliveryChallanNumber.ToLower();
            }

            if (!string.IsNullOrWhiteSpace(meter.DispatchInstructionNumber))
            {
                dispatchInstructionNumber = $"-{meter.DispatchInstructionNumber.ToLower()}";
            }

            if (!string.IsNullOrWhiteSpace(meter.InspectionReport))
            {
                inspectionReport = $"-{meter.InspectionReport.ToLower()}";
            }

            files = $"{deliveryChallanNumber}{dispatchInstructionNumber}{inspectionReport}";

            if (!string.IsNullOrWhiteSpace(files))
            {
                string hashValue = CreateHashCode(files);
                identity = GetHashExist(hashValue);

                if (identity.HasValue)
                {
                    string sqlQuery = $@"UPDATE MeterFiles SET DlvryChlnFile = COALESCE(@DlvryChlnFile, DlvryChlnFile), DsptchInstrctnFile = COALESCE(@DsptchInstrctnFile, DsptchInstrctnFile), 
                                   InspctnRptFile = COALESCE(@InspctnRptFile, InspctnRptFile) WHERE id = @Id";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@DlvryChlnFile", meter.DeliveryChallanFile?.FileName);
                    parameters.Add("@DsptchInstrctnFile", meter.DispatchInstructionFile?.FileName);
                    parameters.Add("@InspctnRptFile", meter.InspectionReportFile?.FileName);
                    parameters.Add("@Id", identity);

                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }

                    return identity.ToString();
                }
                else
                {

                    string sqlQuery = $@"INSERT INTO MeterFiles(DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, DlvryChlnFile, DsptchInstrctnFile, InspctnRptFile, RowIdentity, CreatedDate)
                                   VALUES(@DlvryChlnNo, @DsptchInstrctnNo, @InspctnRpt, 
                                   COALESCE(NULLIF(@DlvryChlnFile, ''), (SELECT DlvryChlnFile FROM MeterFiles WHERE DlvryChlnNo = '{meter.DeliveryChallanNumber}' LIMIT 1)),
                                   COALESCE(NULLIF(@DsptchInstrctnFile, ''), (SELECT DsptchInstrctnFile FROM MeterFiles WHERE DsptchInstrctnNo = '{meter.DispatchInstructionNumber}' LIMIT 1)),
                                   COALESCE(NULLIF(@InspctnRptFile, ''), (SELECT InspctnRptFile FROM MeterFiles WHERE InspctnRpt = '{meter.InspectionReport}' LIMIT 1)),
                                   @RowIdentity, @CreatedDate)";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@DlvryChlnNo", meter.DeliveryChallanNumber);
                    parameters.Add("@DsptchInstrctnNo", meter.DispatchInstructionNumber);
                    parameters.Add("@InspctnRpt", meter.InspectionReport);
                    parameters.Add("@DlvryChlnFile", meter.DeliveryChallanFile?.FileName);
                    parameters.Add("@DsptchInstrctnFile", meter.DispatchInstructionFile?.FileName);
                    parameters.Add("@InspctnRptFile", meter.InspectionReportFile?.FileName);
                    parameters.Add("@RowIdentity", hashValue);
                    parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                    using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                    {
                        identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
                    }
                }
            }

            return Convert.ToString(identity);
        }

        public bool Update(Meter meterDetails, int tenantID, int userID)
        {
            bool identity = false;

            string meterFileId = AddMeterFiles(meterDetails);
            DataTable dataTable = GetMeterStatus(meterDetails.MeterNumber);

            if (dataTable.Rows.Count > 0)
            {
                string sqlQuery = @"UPDATE Meter SET PrjctName = @PrjctName, MfrName = @MfrName, CommsMode = @CommsMode, Phase = @Phase, Wire = @Wire, Class = @Class, MtrConst = @MtrConst, CurrRtgMin = @CurrRtgMin,
                                CurrRtgMax = @CurrRtgMax, VltgRtg = @VltgRtg, MtrngMode = @MtrngMode, CTWC = @CTWC, CtRatio = @CtRatio, PtRatio = @PtRatio, FwVer = @FwVer, NicFwVer = @NicFwVer, NicHwVer = @NicHwVer,
                                SimId = @SimId, MtrIPAdds = @MtrIPAdds, DgtlDigit = @DgtlDigit, DsptchDate = @DsptchDate, DlvryChlnDate = @DlvryChlnDate, RcvdDate = @RcvdDate, NicSrlNo = @NicSrlNo,
                                MltplctnFctr = @MltplctnFctr, PymntMode = @PymntMode, PrdctnYr = @PrdctnYr, PrdctnMnth = @PrdctnMnth, MtrStatus = @MtrStatus, Rmks = @Rmks,MtrFileId=@MtrFileId
                                WHERE MtrNo = @MtrNo;
                                DELETE FROM MeterSeals WHERE MtrNo = @MtrNo;";

                if (!string.IsNullOrEmpty(meterDetails.MeterStatus) && dataTable.Rows[0].ReadString("MeterStatus") != meterDetails.MeterStatus)
                {
                    sqlQuery += "INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) VALUES(@MtrNo, @MtrStatus, @Rmks, @CreatedDate, @CreatedBy)";
                }

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterDetails.MeterNumber);
                parameters.Add("@PrjctName", meterDetails.ProjectName);
                parameters.Add("@MfrName", meterDetails.ManufactureName);
                parameters.Add("@CommsMode", meterDetails.CommunicationMode);
                parameters.Add("@Phase", meterDetails.Phase);
                parameters.Add("@Wire", meterDetails.Wire);
                parameters.Add("@Class", meterDetails.Class);
                parameters.Add("@MtrConst", meterDetails.MeterConstant);
                parameters.Add("@CurrRtgMin", meterDetails.CurrentRatingMin);
                parameters.Add("@CurrRtgMax", meterDetails.CurrentRatingMax);
                parameters.Add("@VltgRtg", meterDetails.VoltageRating);
                parameters.Add("@MtrngMode", meterDetails.MeteringMode);
                parameters.Add("@CTWC", meterDetails.CTWC);
                parameters.Add("@CtRatio", meterDetails.CtRatio);
                parameters.Add("@PtRatio", meterDetails.PtRatio);
                parameters.Add("@FwVer", meterDetails.FirmwareVersion);
                parameters.Add("@NicFwVer", meterDetails.NicFwVersion);
                parameters.Add("@NicHwVer", meterDetails.NicHwVersion);
                parameters.Add("@SimId", meterDetails.SimId);
                parameters.Add("@MtrIPAdds", meterDetails.MeterIPAddress);
                parameters.Add<Int64>("@DgtlDigit", meterDetails.DigitalDigit);
                parameters.Add<DateTime>("@DsptchDate", meterDetails.DispatchDate);
                parameters.Add<DateTime>("@DlvryChlnDate", meterDetails.DeliveryChallanDate);
                parameters.Add<DateTime>("@RcvdDate", meterDetails.ReceivedDate);
                parameters.Add("@NicSrlNo", meterDetails.NicSerialNumber);
                parameters.Add("@MltplctnFctr", meterDetails.MultiplicationFactor);
                parameters.Add("@PymntMode", meterDetails.PaymentMode);
                parameters.Add<int>("@PrdctnYr", meterDetails.ProductionYear);
                parameters.Add<int>("@PrdctnMnth", meterDetails.ProductionMonth);
                parameters.Add("@MtrStatus", (string.IsNullOrEmpty(meterDetails.MeterStatus) ? dataTable.Rows[0].ReadString("MeterStatus") : meterDetails.MeterStatus));
                parameters.Add("@Rmks", meterDetails.MeterStatus);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                parameters.Add("@MtrFileId", meterFileId);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
                }

                if (identity == true)
                {
                    AddMeterSeals(meterDetails.MeterNumber, meterDetails.MeterSeal, userID);
                }
            }

            return identity;
        }

        public bool UpdateMeterFile(string meterNumber, string mtrFileId)
        {
            bool identity = false;

            string updateMtrFileQuery = @"UPDATE Meter SET MtrFileId = @MtrFileId WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters = new ParameterCollection();
            parameters.Add("@MtrFileId", mtrFileId);
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(updateMtrFileQuery, parameters, false));
            }

            return identity;
        }

        public (bool, string) DeleteAssociation(string meterNumber)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    DeleteResponse data = JsonSerializer.Deserialize<DeleteResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("DeleteMeterAssociation", parameters, true)));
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

        public (bool, string) DeleteMeter(string meterNumber)
        {
            bool result = true;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            string sqlQuery = @"DELETE FROM Meter Where MtrNo = @MeterNumber";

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

        public void AddMeterSeals(string meterNumber, List<MeterSeal> meterSeals, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterSeals(MtrNo,SealNo,SealType,CreatedDate,CreatedBy) 
                VALUES (@MtrNo,@SealNo,@SealType,@CreatedDate,@CreatedBy)";

            foreach (var meterseals in meterSeals)
            {
                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterNumber);
                parameters.Add("@SealNo", meterseals.SealNumber);
                parameters.Add("@SealType", meterseals.SealType);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        private DataTable GetMeterStatus(string meterNumber)
        {
            DataTable dtMeter = null;

            string query = $"SELECT MtrNo, PrjctName, RcvdDate, mtrstatus FROM Meter WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dtMeter = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtMeter?.Rows.Count > 0)
            {
                dtMeter.TableName = "Meter";
                dtMeter.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtMeter.Columns["PrjctName"].ColumnName = "ProjectName";
                dtMeter.Columns["RcvdDate"].ColumnName = "ReceivedDate";
                dtMeter.Columns["MtrStatus"].ColumnName = "MeterStatus";
            }

            return dtMeter;
        }

        private DataTable GetMeterSeals(string meterNumber)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealNo, SealType, CreatedDate FROM MeterSeals WHERE MtrNo = @MeterNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "MeterSeals";
                dataTable.Columns["SealNo"].ColumnName = "SealNumber";
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        private DataTable GetMeterFiles(int mtrFileId)
        {
            DataTable dataTable = null;

            string query = @"SELECT DlvryChlnNo, DsptchInstrctnNo, InspctnRpt, DlvryChlnFile, DsptchInstrctnFile, InspctnRptFile, CreatedDate FROM MeterFiles WHERE Id = @MtrFileId ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrFileId", mtrFileId);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "MeterFiles";
                dataTable.Columns["DlvryChlnNo"].ColumnName = "DeliveryChallanNumber";
                dataTable.Columns["DsptchInstrctnNo"].ColumnName = "DispatchInstructionNumber";
                dataTable.Columns["InspctnRpt"].ColumnName = "InspectionReport";
                dataTable.Columns["DlvryChlnFile"].ColumnName = "DeliveryChallanFile";
                dataTable.Columns["DsptchInstrctnFile"].ColumnName = "DispatchInstructionFile";
                dataTable.Columns["InspctnRptFile"].ColumnName = "InspectionReportFile";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        private int? GetHashExist(string hashValue)
        {
            int? fileIdentity = null;

            string query = @"SELECT Id FROM MeterFiles WHERE RowIdentity = @RowIdentity ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@RowIdentity", hashValue);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                int rowIdentity = Convert.ToInt32(dataLibrary.ExecuteScalar(query, parameters));
                if (rowIdentity > 0)
                {
                    fileIdentity = rowIdentity;
                }
            }

            return fileIdentity;
        }

        private string CreateHashCode(string input)
        {
            // Use input string to calculate MD5 hash
            using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                return Convert.ToHexString(hashBytes); // .NET 5 +
            }
        }

        public async Task<bool> UpsertAsync(MeterParameter meter)
        {
            try
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    string updateQuery = @"UPDATE public.meter
                                  SET
                                      mfrname = COALESCE(@mfrname, mfrname),
                                      mltplctnfctr = COALESCE(@mltplctnfctr, mltplctnfctr),
                                      phase = COALESCE(@phasetype, phase),
                                      pymntmode= COALESCE(@pymntmode, pymntmode),
                                      ctwc= COALESCE(@ctwc, ctwc),
                                  WHERE lower(mtrno) = lower(@mtrno);";

                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@mtrno", meter.MeterNo);
                    parameters.Add("@mfrname", meter.ManufacturerName);
                    parameters.Add("@mltplctnfctr", meter.MultiplicationFactor);
                    parameters.Add("@phasetype", meter.phasetype);
                    parameters.Add("@pymntmode", meter.pymtmode);
                    parameters.Add("@ctwc", meter.ctwc);

                    int rows = (int)dataLibrary.SQLExecuteNonQuery(updateQuery, parameters, false);
                    return rows > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public async Task<object> MeterStatusBatchAsync(List<MeterStatusDto> request)
        {
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                    WriteIndented = true,
                };
                options.Converters.Add(new InstallationTypeConverter());
                var jsonRequest = JsonSerializer.Serialize(request, options);
                var param = new ParameterCollection();
                param.Add("@p_request", jsonRequest);
                return await dataLibrary.ExecuteScalarWithoutTransactionAsync("select fn_change_meter_status(@p_request::jsonb)", param);
            }
        }
    }
}
