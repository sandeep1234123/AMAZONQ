using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Providers.Repository.Data;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class ProjectRepository : BaseApplicationRepository, IProjectRepository
    {
        public ProjectRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {
        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT PrjctName, NickName, Nature, PlndStartDate, ActlStartDate, PlndEndDate, ActlEndDate, TtlQty, Rfp, CreatedDate ";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM Project ";

            string whereClause = " IsActive = true";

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

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("ProjectName"))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }

                string projectName = rangeRequest.Search["ProjectName"].ToString();
                whereClause += $" PrjctName {DataLibraryHelper.CaseInsensitiveLike()} @PrjctName";
                parameters.Add("@PrjctName", $"%{projectName}%");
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
                dataTable.Columns["PrjctName"].ColumnName = "ProjectName";
                dataTable.Columns["NickName"].ColumnName = "NickName";
                dataTable.Columns["PlndStartDate"].ColumnName = "PlannedStartDate";
                dataTable.Columns["ActlStartDate"].ColumnName = "ActualStartDate";
                dataTable.Columns["PlndEndDate"].ColumnName = "PlannedEndDate";
                dataTable.Columns["ActlEndDate"].ColumnName = "ActualEndDate";
                dataTable.Columns["Nature"].ColumnName = "Nature";
                dataTable.Columns["Rfp"].ColumnName = "Rfp";
                dataTable.Columns["TtlQty"].ColumnName = "TotalQuantity";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                //dataTable.Columns["CreatedBy"].ColumnName = "CreatedBy";
                // dataTable.Columns["IsActive"].ColumnName = "IsActive";
            }

            return dataTable;
        }

        public DataSet Get(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dtProject = null;
            DataSet dataset = new DataSet();

            string query = @"SELECT PrjctName, NickName, PlndStartDate, ActlStartDate, PlndEndDate, ActlEndDate, Nature, Rfp, TtlQty, CreatedDate 
                                  FROM Project WHERE PrjctName = @PrjctName ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtProject = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtProject?.Rows.Count > 0)
            {
                dtProject.TableName = "Project";
                dtProject.Columns["PrjctName"].ColumnName = "ProjectName";
                dtProject.Columns["NickName"].ColumnName = "NickName";
                dtProject.Columns["PlndStartDate"].ColumnName = "PlannedStartDate";
                dtProject.Columns["ActlStartDate"].ColumnName = "ActualStartDate";
                dtProject.Columns["PlndEndDate"].ColumnName = "PlannedEndDate";
                dtProject.Columns["ActlEndDate"].ColumnName = "ActualEndDate";
                dtProject.Columns["Nature"].ColumnName = "Nature";
                dtProject.Columns["Rfp"].ColumnName = "Rfp";
                dtProject.Columns["TtlQty"].ColumnName = "TotalQuantity";
                dtProject.Columns["CreatedDate"].ColumnName = "CreatedDate";

                dataset.Tables.Add(dtProject);
                dataset.Tables.Add(GetProjectVendors(projectName));
                dataset.Tables.Add(GetProjectMeterTypesDetail(projectName, tenantID, userID));
            }

            return dataset;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string projectName = rangeRequest.Search["ProjectName"];

            string query = $@"SELECT PrjctName FROM Project";
            query += $" WHERE IsActive = true AND PrjctName {DataLibraryHelper.CaseInsensitiveLike()} @PrjctName";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", $"%{projectName}%");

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

            query = PaginationQuery(query, "PrjctName", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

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

        public DataTable Select()
        {
            string query = @"SELECT PrjctName FROM Project WHERE IsActive = true ORDER BY PrjctName ASC ";

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["PrjctName"].ColumnName = "ProjectName";
            }

            return dataTable;
        }

        public string Add(Project project, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO Project(PrjctName, NickName, PlndStartDate, ActlStartDate, PlndEndDate, ActlEndDate, Nature, Rfp, TtlQty, CreatedDate,IsActive) 
                VALUES (@PrjctName, @NickName, @PlndStartDate, @ActlStartDate, @PlndEndDate, @ActlEndDate, @Nature, @Rfp, @TtlQty, @CreatedDate,@IsActive)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", project.ProjectName);
            parameters.Add("@NickName", project.NickName);
            parameters.Add<DateTime>("@PlndStartDate", project.PlannedStartDate);
            parameters.Add<DateTime>("@PlndEndDate", project.PlannedEndDate);
            parameters.Add<DateTime>("@ActlStartDate", project.ActualStartDate);
            parameters.Add<DateTime>("@ActlEndDate", project.ActualEndDate);
            parameters.Add("@Nature", project.Nature);
            parameters.Add("@Rfp", project.Rfp?.FileName);
            parameters.Add<int>("@TtlQty", project.TotalQuantity);
            parameters.Add("@IsActive", true);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            if (identity > 0)
            {
                Task.WhenAll(
                 Task.Run(() => { AddProjectVendors(project.ProjectName, project.ProjectVendors); }),
                 Task.Run(() => { AddProjectMeterTypes(project.ProjectName, project.ProjectMeterTypes); }),
                 Task.Run(() => { AddProjectModemTypes(project.ProjectName, project.ProjectModemTypes); }));
            }

            return identity.ToString();
        }

        public bool Update(Project project, int tenantID, int userID)
        {
            bool result = true;

            string sqlQuery = @"UPDATE Project SET PrjctName = @PrjctName , PlndStartDate = @PlndStartDate, ActlStartDate = @ActlStartDate, 
                                PlndEndDate = @PlndEndDate , ActlEndDate = @ActlEndDate, Rfp = @Rfp, TtlQty = @TtlQty 
                                WHERE  NickName = @NickName AND Nature = @Nature;
                                DELETE FROM ProjectVendors WHERE PrjctName = @PrjctName; DELETE FROM ProjectMeterTypes WHERE PrjctName = @PrjctName;";


            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", project.ProjectName);
            parameters.Add("@NickName", project.NickName);
            parameters.Add<DateTime>("@PlndStartDate", project.PlannedStartDate);
            parameters.Add<DateTime>("@ActlStartDate", project.ActualStartDate);
            parameters.Add<DateTime>("@PlndEndDate", project.PlannedEndDate);
            parameters.Add<DateTime>("@ActlEndDate", project.ActualEndDate);
            parameters.Add("@Nature", project.Nature);
            parameters.Add("@Rfp", project.Rfp?.FileName);
            parameters.Add<int>("@TtlQty", project.TotalQuantity);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }
            if (result)
            {
                Task.WhenAll(
                Task.Run(() => { AddProjectVendors(project.ProjectName, project.ProjectVendors); }),
                Task.Run(() => { AddProjectMeterTypes(project.ProjectName, project.ProjectMeterTypes); }),
                Task.Run(() => { AddProjectModemTypes(project.ProjectName, project.ProjectModemTypes); }));
            }
            return result;
        }

        public (bool, string) DeleteAssociation(string projectName)
        {
            bool result = false;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ProjctName", projectName);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    DeleteResponse data = JsonSerializer.Deserialize<DeleteResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure("DeleteProjectAssociation", parameters, true)));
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

        public (bool, string) DeleteProject(string projectName)
        {
            bool result = true;
            string errorMessage = null;

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ProjctName", projectName);

            string sqlQuery = @"DELETE FROM Project WHERE PrjctName = @ProjctName";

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


        #region ProjectDashboard
        public DataSet GetProjectDashboard(string projectName)
        {
            DataSet dataSet = null;

            string mtrCntByStsQuery = @"SELECT MtrStatus, COUNT(MtrNo) AS MtrCount FROM Meter WHERE prjctname = @PrjctName AND IsActive = true GROUP BY MtrStatus, PrjctName";

            string mtrCntByMTQuery = @"SELECT MtrStatus, Phase, CTWC, Phase || '-' || CTWC AS Type, COUNT(MtrNo) AS MtrCount FROM Meter WHERE PrjctName = @PrjctName AND IsActive = true
                                        GROUP BY MtrStatus, Phase, CTWC, PrjctName;";

            string mtrCntByMFQuery = @"SELECT MtrStatus, MfrName, COUNT(MtrNo) AS MtrCount FROM Meter WHERE prjctname = @PrjctName AND IsActive = true GROUP BY MtrStatus, MfrName, PrjctName";

            string mtrCntByVdrQuery = @"SELECT * from (SELECT pv.CmpnyName, pv.WrkType, COUNT(m.MtrNo) AS MtrCount FROM ProjectVendors AS pv
                                        LEFT JOIN AllocatedMeters AS am ON am.CmpnyName = pv.CmpnyName AND am.WrkType = pv.WrkType
                                        LEFT JOIN meter m ON m.mtrno = am.mtrno AND m.PrjctName = pv.PrjctName AND m.IsActive = true 
                                        WHERE pv.PrjctName = @PrjctName GROUP BY pv.CmpnyName, pv.WrkType
                                        
                                        UNION
                                        
                                        SELECT v.CmpnyName, v.WrkType, COUNT(m.MtrNo) AS MtrCount FROM Vendor v
                                        LEFT JOIN AllocatedMeters am ON v.CmpnyName = am.CmpnyName And v.WrkType = am.WrkType 
                                        LEFT JOIN meter m ON m.mtrno = am.mtrno AND  m.PrjctName = @PrjctName AND m.IsActive = true 	
                                        WHERE v.CmpnyName = 'Utility' GROUP BY v.CmpnyName, v.WrkType) T ORDER BY CmpnyName DESC";

            string vdrTypeQuery = @"SELECT pv.WrkType, COUNT(pv.CmpnyName) AS VendorCount FROM ProjectVendors AS pv WHERE pv.PrjctName = @PrjctName	
                                    GROUP BY pv.WrkType";


            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataSet = new DataSet();
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(mtrCntByStsQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(mtrCntByMTQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(mtrCntByMFQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(mtrCntByVdrQuery, parameters));
                dataSet.Tables.Add(dataLibrary.SQLGetDataTable(vdrTypeQuery, parameters));
            }

            return dataSet;
        }

        public DataTable MeterStatusWiseLongevityDetails(string projectName, string meterStatus, Dictionary<string, string> longevity)
        {
            DataTable dataTable = null;
            string longevitystring = null;

            foreach (var lon in longevity)
            {
                if (string.IsNullOrWhiteSpace(longevitystring))
                {
                    longevitystring += " CASE";
                }

                longevitystring += $" WHEN ({DataLibraryHelper.DayDifference("CreatedDate")}) <= {lon.Key} THEN '{lon.Key}'";
            }

            if (longevitystring != null)
            {
                longevitystring += " ELSE 'Above 100 Days' END";
            }

            string query = string.Empty;

            if (meterStatus != "Pending")
            {
                query = $@"SELECT Duration, COUNT(*) AS Count FROM ( SELECT MtrStatus, PrjctName, {longevitystring} AS duration 
                             FROM Meter WHERE prjctname = @PrjctName AND MtrStatus = @MtrStatus AND IsActive = true) AS subquery
                             GROUP BY duration, MtrStatus, PrjctName";
            }
            else
            {
                DataTable dt = GetProjectMeterAvailabilityWiseMeterTypes(projectName, 0, 0);
                int pendingMetersCount = 0;

                foreach (DataRow row in dt.Rows)
                {
                    pendingMetersCount += row.ReadInteger("PendingMetersCount");
                }

                query = $@"SELECT {pendingMetersCount} AS Count, {longevitystring} AS Duration FROM Project WHERE prjctname = @PrjctName AND IsActive = true";

            }

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);
            parameters.Add("@MtrStatus", meterStatus);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        public DataTable MeterTypeWiseLongevityDetails(string projectName, string meterStatus, string phase, string ctwc)
        {
            DataTable dataTable = null;
            string query = string.Empty;

            if (meterStatus != "Pending")
            {
                query = $@"SELECT mfrname, COUNT(*) AS Count FROM Meter WHERE prjctname = @PrjctName AND MtrStatus = @MtrStatus 
                              AND IsActive = true AND Phase = @Phase AND CTWC = @CTWC Group by mfrname";
            }
            else
            {
                query = $@"SELECT mfrname,(SUM(Qty) - SUM(AvailableMetersCount)) as Count FROM (	
                           SELECT mfrname, pm.Qty, (	
                           SELECT Count(m.MtrNo) from Meter AS m Where m.prjctname = pm.PrjctName AND m.IsActive = true
                           AND COALESCE(m.MfrName, '') = COALESCE(pm.MfrName, '') 
                           AND COALESCE(m.Phase, '') = COALESCE(pm.Phase, '') 
                           AND COALESCE(m.Wire, '') = COALESCE(pm.Wire, '') 
                           AND COALESCE(m.CurrRtgMax, '') = COALESCE(pm.CurrRtgMax, '') 
                           AND COALESCE(m.CurrRtgMin, '') = COALESCE(pm.CurrRtgMin, '') 
                           AND COALESCE(m.CTWC, '') = COALESCE(pm.CTWC, '') 
                           AND COALESCE(m.ctratio, '') = COALESCE(pm.ctratio, '') 
                           AND COALESCE(m.ptratio, '') = COALESCE(pm.ptratio, '') 
                           AND COALESCE(m.VltgRtg, '') = COALESCE(pm.VltgRtg , '')) AS AvailableMetersCount 
                           FROM ProjectMeterTypes as pm WHERE pm.PrjctName = @PrjctName AND Phase = @Phase AND CTWC = @CTWC ) t  Group by mfrname";
            }

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);
            parameters.Add("@MtrStatus", meterStatus);
            parameters.Add("@Phase", phase);
            parameters.Add("@CTWC", ctwc);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["mfrname"].ColumnName = "Manufacture";
            }

            return dataTable;
        }

        public DataTable ManufactureWiseLongevityDetails(string projectName, string meterStatus, string manufacture)
        {
            DataTable dataTable = null;
            string query = string.Empty;

            if (meterStatus != "Pending")
            {
                query = $@"SELECT Phase, CTWC, CONCAT(Phase, CTWC) AS Type, COUNT(MtrNo) AS MtrCount FROM Meter WHERE prjctname = @PrjctName 
                        AND MtrStatus = @MtrStatus AND IsActive = true AND MfrName = @MfrName GROUP BY Phase, CTWC";
            }
            else
            {
                query = $@"SELECT Phase, CTWC, CONCAT(Phase, CTWC) AS Type, (SUM(Qty) - SUM(AvailableMetersCount)) as MtrCount FROM (SELECT Phase, CTWC, pm.Qty, (	
                        SELECT Count(m.MtrNo) from Meter AS m Where m.prjctname = pm.PrjctName AND m.IsActive = true
                        AND COALESCE(m.MfrName, '') = COALESCE(pm.MfrName, '') 
                        AND COALESCE(m.Phase, '') = COALESCE(pm.Phase, '') 
                        AND COALESCE(m.Wire, '') = COALESCE(pm.Wire, '') 
                        AND COALESCE(m.CurrRtgMax, '') = COALESCE(pm.CurrRtgMax, '') 
                        AND COALESCE(m.CurrRtgMin, '') = COALESCE(pm.CurrRtgMin, '') 
                        AND COALESCE(m.CTWC, '') = COALESCE(pm.CTWC, '') 
                        AND COALESCE(m.ctratio, '') = COALESCE(pm.ctratio, '') 
                        AND COALESCE(m.ptratio, '') = COALESCE(pm.ptratio, '') 
                        AND COALESCE(m.VltgRtg, '') = COALESCE(pm.VltgRtg , '')) AS AvailableMetersCount 
                        FROM ProjectMeterTypes as pm WHERE pm.PrjctName = @PrjctName AND mfrname = @MfrName ) t Group by Phase, CTWC";
            }

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);
            parameters.Add("@MtrStatus", meterStatus);
            parameters.Add("@MfrName", manufacture);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        public DataTable VendorLongevityDetails(string projectName, string vendor, string workType, Dictionary<string, string> longevity)
        {
            DataTable dataTable = null;
            string longevitystring = null;

            foreach (var lon in longevity)
            {
                if (string.IsNullOrWhiteSpace(longevitystring))
                {
                    longevitystring += " CASE";
                }

                longevitystring += $" WHEN ({DataLibraryHelper.DayDifference("CreatedDate")}) <= {lon.Key} THEN '{lon.Key}'";
            }

            if (longevitystring != null)
            {
                longevitystring += " ELSE 'Above 100 Days' END";
            }

            string query = $@"SELECT Duration, COUNT(*) AS Count FROM ( SELECT am.CmpnyName, am.WrkType, {longevitystring} AS duration FROM AllocatedMeters AS am
                              INNER JOIN meter m ON m.mtrno = am.mtrno WHERE m.PrjctName = @PrjctName AND am.CmpnyName = @Vendor AND am.WrkType = @WrkType AND m.IsActive = true) AS subquery
                              GROUP BY duration, CmpnyName, WrkType";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);
            parameters.Add("@Vendor", vendor);
            parameters.Add("@WrkType", workType);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dataTable;
        }

        //public DataTable MeterTypeWiseLongevityDetails(string projectName, string meterStatus, string phase, string ctwc, Dictionary<string, string> longevity)
        //{
        //    DataTable dataTable = null;
        //    string longevitystring = null;

        //    foreach (var lon in longevity)
        //    {
        //        if (string.IsNullOrWhiteSpace(longevitystring))
        //        {
        //            longevitystring += " CASE";
        //        }

        //        longevitystring += $" WHEN ({DataLibraryHelper.DayDifference("CreatedDate")}) <= {lon.Key} THEN '{lon.Key}'";
        //    }

        //    if (longevitystring != null)
        //    {
        //        longevitystring += " ELSE 'Above 100 Days' END";
        //    }

        //    string query = $@"SELECT Duration, COUNT(*) AS Count FROM ( SELECT MtrStatus, PrjctName, {longevitystring} AS duration FROM Meter 
        //                      WHERE prjctname = @PrjctName AND MtrStatus = @MtrStatus AND IsActive = true AND Phase = @Phase AND CTWC = @CTWC) AS subquery
        //                      GROUP BY duration, MtrStatus, PrjctName;";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@PrjctName", projectName);
        //    parameters.Add("@MtrStatus", meterStatus);
        //    parameters.Add("@Phase", phase);
        //    parameters.Add("@CTWC", ctwc);

        //    using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        //    {
        //        dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        //    }

        //    return dataTable;
        //}

        #endregion

        #region Meter Allocation

        public DataTable GetAvailableMeters(string projectName, List<string> meterAllowedStatuses, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            //TODO - USE SUBQuery
            string query = $@"SELECT p.MfrName, p.Phase, p.Wire, p.CurrRtgMin, p.CurrRtgMax, p.VltgRtg, p.CTWC, p.CtRatio, p.PtRatio,
                            Count(m.MtrNo) AS AvailableMetersCount, p.Qty as TotalMeters
                            FROM projectmetertypes as p LEFT Join
                            meter m on p.prjctname = m.prjctname
                            AND m.IsActive = true
                            AND COALESCE(m.MfrName, '') = COALESCE(p.MfrName, '') 
                            AND COALESCE(m.Phase, '') = COALESCE(p.Phase, '') 
                            AND COALESCE(m.Wire, '') = COALESCE(p.Wire, '') 
                            AND COALESCE(m.CurrRtgMax, '') = COALESCE(p.CurrRtgMax, '') 
                            AND COALESCE(m.CurrRtgMin, '') = COALESCE(p.CurrRtgMin, '') 
                            AND COALESCE(m.CTWC, '') = COALESCE(p.CTWC, '') 
                            AND COALESCE(m.ctratio, '') = COALESCE(p.ctratio, '') 
                            AND COALESCE(m.ptratio, '') = COALESCE(p.ptratio, '') 
                            AND COALESCE(m.VltgRtg, '') = COALESCE(p.VltgRtg , '')
                            AND m.MtrStatus in ({string.Join(',', meterAllowedStatuses.Select(i => $"'{i}'"))})
                            WHERE Lower(p.prjctname) = @PrjctName 
                            Group by p.MfrName, p.Phase, p.Wire, p.CurrRtgMin, p.CurrRtgMax, p.CTWC, p.CtRatio, p.PtRatio, p.VltgRtg, p.Qty";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName.ToLower());
            //parameters.Add("@VMAStatus", string.Join(',', meterAllowedStatuses));

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MfrName"].ColumnName = "ManufactureName";
                dataTable.Columns["Phase"].ColumnName = "Phase";
                dataTable.Columns["Wire"].ColumnName = "Wire";
                dataTable.Columns["CurrRtgMin"].ColumnName = "CurrentRatingMin";
                dataTable.Columns["CurrRtgMax"].ColumnName = "CurrentRatingMax";
                dataTable.Columns["VltgRtg"].ColumnName = "VoltageRating";
                dataTable.Columns["CTWC"].ColumnName = "CTWC";
                dataTable.Columns["CtRatio"].ColumnName = "CtRatio";
                dataTable.Columns["PtRatio"].ColumnName = "PtRatio";
                dataTable.Columns["AvailableMetersCount"].ColumnName = "AvailableMetersCount";
                dataTable.Columns["TotalMeters"].ColumnName = "TotalMeters";
            }

            return dataTable;
        }

        public DataTable GetAllocatedMeters(string projectName, string companyName, List<string> finalMeterStatuses, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @$"SELECT  COALESCE(m.MfrName, '') as MfrName, COALESCE(m.Phase, '') as Phase, COALESCE(m.Wire, '') as Wire, 
                            COALESCE(m.CurrRtgMin, '') as CurrRtgMin, COALESCE(m.CurrRtgMax, '') as CurrRtgMax, COALESCE(m.VltgRtg, '') as VltgRtg, 
                            COALESCE(m.CTWC, '') as CTWC, COALESCE(m.CtRatio, '') as CtRatio, COALESCE(m.PtRatio, '') as PtRatio, Count(AM.MtrNo) as Quantity
                            FROM AllocatedMeters AS AM 
                            INNER JOIN Meter m on AM.mtrno = m.mtrno AND m.MtrStatus in ({string.Join(',', finalMeterStatuses.Select(i => $"'{i}'"))})
                            WHERE m.IsActive = true AND AM.CmpnyName = @CompanyName and Lower(m.prjctname) = @PrjctName
                            Group by  COALESCE(m.MfrName, ''), COALESCE(m.Phase, ''), COALESCE(m.Wire, ''), COALESCE(m.CurrRtgMin, ''), 
                            COALESCE(m.CurrRtgMax, ''), COALESCE(m.CTWC, ''), COALESCE(m.CtRatio, ''), COALESCE(m.PtRatio, ''), COALESCE(m.VltgRtg, '')";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName.ToLower());
            parameters.Add("@CompanyName", companyName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MfrName"].ColumnName = "ManufactureName";
                dataTable.Columns["Phase"].ColumnName = "Phase";
                dataTable.Columns["Wire"].ColumnName = "Wire";
                dataTable.Columns["CurrRtgMin"].ColumnName = "CurrentRatingMin";
                dataTable.Columns["CurrRtgMax"].ColumnName = "CurrentRatingMax";
                dataTable.Columns["CTWC"].ColumnName = "CTWC";
                dataTable.Columns["CtRatio"].ColumnName = "CtRatio";
                dataTable.Columns["PtRatio"].ColumnName = "PtRatio";
                dataTable.Columns["VltgRtg"].ColumnName = "VoltageRating";
                dataTable.Columns["Quantity"].ColumnName = "Quantity";
            }
            return dataTable;
        }

        public DataTable GetEligibleMetersForAllocated(MetersToAllocate metersToAllocate, List<string> eligibleMeterStatuses)
        {
            DataTable allocateEligibleMeters = null;

            string sqlQuery = @$"SELECT MeterNumber, m.MtrStatus FROM (VALUES {string.Join(',', metersToAllocate.MeterNumbers.Select(i => $"('{i}')"))}) AS RM ( MeterNumber )
                                 LEFT JOIN METER m ON MtrNo = MeterNumber AND MtrStatus IN ({string.Join(',', eligibleMeterStatuses.Select(i => $"'{i}'"))})
                                 AND Lower(m.PrjctName) = @ProjectName AND m.IsActive = true 
                                 AND COALESCE(m.MfrName, '') = COALESCE(@ManufactureName, '') 
                                 AND COALESCE(m.Phase, '') = COALESCE(@Phase, '') 
                                 AND COALESCE(m.Wire, '') = COALESCE(@Wire, '') 
                                 AND COALESCE(m.CurrRtgMax, '') = COALESCE(@CurrentRatingMax, '') 
                                 AND COALESCE(m.CurrRtgMin, '') = COALESCE(@CurrentRatingMin, '') 
                                 AND COALESCE(m.CTWC, '') = COALESCE(@CTWC, '') 
                                 AND COALESCE(m.CtRatio, '') = COALESCE(@CTRatio, '') 
                                 AND COALESCE(m.PtRatio, '') = COALESCE(@PTRatio, '') 
                                 AND COALESCE(m.VltgRtg, '') = COALESCE(@VoltageRating, '')";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ProjectName", metersToAllocate.ProjectName.ToLower());
            parameters.Add("@ManufactureName", metersToAllocate.SelectedMeterType.ManufactureName);
            parameters.Add("@Phase", metersToAllocate.SelectedMeterType.Phase);
            parameters.Add("@Wire", metersToAllocate.SelectedMeterType.Wire);
            parameters.Add("@CurrentRatingMax", metersToAllocate.SelectedMeterType.CurrentRatingMax);
            parameters.Add("@CurrentRatingMin", metersToAllocate.SelectedMeterType.CurrentRatingMin);
            parameters.Add("@CTWC", metersToAllocate.SelectedMeterType.CTWC);
            parameters.Add("@CTRatio", metersToAllocate.SelectedMeterType.CTRatio);
            parameters.Add("@PTRatio", metersToAllocate.SelectedMeterType.PTRatio);
            parameters.Add("@VoltageRating", metersToAllocate.SelectedMeterType.VoltageRating);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                allocateEligibleMeters = dataLibrary.SQLGetDataTable(sqlQuery, parameters);
            }

            if (allocateEligibleMeters is not null)
            {
                allocateEligibleMeters.Columns["MtrStatus"].ColumnName = "MeterStatus";
            }

            return allocateEligibleMeters;
        }

        public void AllocateMeters(string companyName, string workType, string mtrNo, string finalStatus, int tenantID, int userID)
        {
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                ParameterCollection spParameters = new ParameterCollection();
                spParameters.Add("@compnyname", companyName);
                spParameters.Add("@worktype", workType);
                spParameters.Add("@meternumber", mtrNo);
                spParameters.Add("@meterstatus", finalStatus);
                spParameters.Add("@remark", finalStatus);
                spParameters.Add("@userid", userID);

                var data = Convert.ToBoolean(dataLibrary.SQLExecuteStoreProcedure("AllocationMeter", spParameters));
            }
        }

        #endregion

        #region Modem Allocation
        public DataTable GetAvailableModems(string projectName, List<string> modemAllowedStatuses, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            //TODO - USE SUBQuery
            string query = $@"SELECT p.MfrName, Count(m.ModemNumber) AS AvailableMetersCount, p.Type,p.Qty as TotalMeters
                            FROM projectmodemtypes as p LEFT Join
                            modem m on p.prjctname = m.prjctname
                            AND m.IsActive = true
                            AND COALESCE(m.MfrName, '') = COALESCE(p.MfrName, '') 
                            AND m.ModemStatus in ({string.Join(',', modemAllowedStatuses.Select(i => $"'{i}'"))})
                            WHERE Lower(p.prjctname) = @PrjctName 
                            Group by p.MfrName, p.Type ,p.Qty";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName.ToLower());
            //parameters.Add("@VMAStatus", string.Join(',', meterAllowedStatuses));

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MfrName"].ColumnName = "ManufactureName";
                dataTable.Columns["Type"].ColumnName = "Type";
                dataTable.Columns["AvailableMetersCount"].ColumnName = "AvailableMetersCount";
                dataTable.Columns["TotalMeters"].ColumnName = "TotalMeters";
            }

            return dataTable;
        }

        public void AllocateModems(string companyName, string workType, string ModemNumber, string finalStatus, int tenantID, int userID)
        {
            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                ParameterCollection spParameters = new ParameterCollection();
                spParameters.Add("@compnyname", companyName);
                spParameters.Add("@worktype", workType);
                spParameters.Add("@modemnumber", ModemNumber);
                spParameters.Add("@modemstatus", finalStatus);
                spParameters.Add("@remark", finalStatus);
                spParameters.Add("@userid", userID);

                var data = Convert.ToBoolean(dataLibrary.SQLExecuteStoreProcedure("AllocationModem", spParameters));
            }
        }

        public DataTable GetEligibleModemsForAllocated(ModemsToAllocate modemsToAllocate, List<string> eligibleModemStatuses)
        {
            DataTable allocateEligibleModems = null;

            string sqlQuery = @$"SELECT ModemNumber, m.ModemStatus,m.Type FROM 
                              (VALUES {string.Join(',', modemsToAllocate.ModemNumbers.Select(i => $"('{i}')"))}) AS RM ( ModemNumber )
                              LEFT JOIN Modem m ON ModemNumber = ModemNumber 
                              AND ModemStatus IN ({string.Join(',', eligibleModemStatuses.Select(i => $"'{i}'"))})
                              AND Lower(m.PrjctName) = @ProjectName AND m.IsActive = true 
                              AND COALESCE(m.MfrName, '') = COALESCE(@ManufactureName, '')";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ProjectName", modemsToAllocate.ProjectName.ToLower());
            parameters.Add("@ManufactureName", modemsToAllocate.SelectedModemType.ManufactureName);


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                allocateEligibleModems = dataLibrary.SQLGetDataTable(sqlQuery, parameters);
            }

            if (allocateEligibleModems is not null)
            {
                allocateEligibleModems.Columns["ModemStatus"].ColumnName = "ModemStatus";
            }

            return allocateEligibleModems;
        }


        public DataTable GetAllocatedModems(string projectName, string companyName, List<string> finalMeterStatuses, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @$"SELECT  COALESCE(m.MfrName, '') as MfrName, Count(AM.ModemNumber) as Quantity
                            FROM AllocatedModems AS AM 
                            INNER JOIN Modem m on AM.modemnumber = m.modemnumber 
                            AND m.ModemStatus in ({string.Join(',', finalMeterStatuses.Select(i => $"'{i}'"))})
                            WHERE m.IsActive = true AND AM.CmpnyName = @CompanyName and Lower(m.prjctname) = @PrjctName
                            Group by  COALESCE(m.MfrName, ''), COALESCE(m.ModemNumber, '')";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName.ToLower());
            parameters.Add("@CompanyName", companyName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["MfrName"].ColumnName = "ManufactureName";
                dataTable.Columns["Quantity"].ColumnName = "Quantity";
            }
            return dataTable;
        }

        #endregion

        public DataTable GetProjectMeterAvailabilityWiseMeterTypes(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT Phase, CTWC, SUM(Qty) as Qty , SUM(AvailableMetersCount) as AvailableMetersCount,  (SUM(Qty) - SUM(AvailableMetersCount)) as PendingMetersCount
                            FROM (SELECT pm.Phase, pm.CTWC, pm.Qty, 
                            (SELECT Count(m.MtrNo) from Meter AS m Where m.prjctname = pm.PrjctName AND m.IsActive = true
                            AND COALESCE(m.MfrName, '') = COALESCE(pm.MfrName, '') 
                            AND COALESCE(m.Phase, '') = COALESCE(pm.Phase, '') 
                            AND COALESCE(m.Wire, '') = COALESCE(pm.Wire, '') 
                            AND COALESCE(m.CurrRtgMax, '') = COALESCE(pm.CurrRtgMax, '') 
                            AND COALESCE(m.CurrRtgMin, '') = COALESCE(pm.CurrRtgMin, '') 
                            AND COALESCE(m.CTWC, '') = COALESCE(pm.CTWC, '') 
                            AND COALESCE(m.ctratio, '') = COALESCE(pm.ctratio, '') 
                            AND COALESCE(m.ptratio, '') = COALESCE(pm.ptratio, '') 
                            AND COALESCE(m.VltgRtg, '') = COALESCE(pm.VltgRtg , '')
                            ) AS AvailableMetersCount	
                            FROM ProjectMeterTypes as pm WHERE pm.PrjctName = @PrjctName) t  Group by Phase, CTWC";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "ProjectMeterTypes";
                dataTable.Columns["Phase"].ColumnName = "Phase";
                dataTable.Columns["CTWC"].ColumnName = "CTWC";
                dataTable.Columns["Qty"].ColumnName = "Quantity";
                dataTable.Columns["AvailableMetersCount"].ColumnName = "AvailableMetersCount";
                dataTable.Columns["PendingMetersCount"].ColumnName = "PendingMetersCount";
            }

            return dataTable;
        }

        public DataTable GetProjectMeterAvailabilityWiseManufacture(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT MfrName, SUM(Qty) as Qty , SUM(AvailableMetersCount) as AvailableMetersCount,  (SUM(Qty) - SUM(AvailableMetersCount)) as PendingMetersCount
                            FROM (SELECT pm.MfrName, pm.Qty, 
                            (SELECT Count(m.MtrNo) from Meter AS m Where m.prjctname = pm.PrjctName AND m.IsActive = true
                            AND COALESCE(m.MfrName, '') = COALESCE(pm.MfrName, '') 
                            AND COALESCE(m.Phase, '') = COALESCE(pm.Phase, '') 
                            AND COALESCE(m.Wire, '') = COALESCE(pm.Wire, '') 
                            AND COALESCE(m.CurrRtgMax, '') = COALESCE(pm.CurrRtgMax, '') 
                            AND COALESCE(m.CurrRtgMin, '') = COALESCE(pm.CurrRtgMin, '') 
                            AND COALESCE(m.CTWC, '') = COALESCE(pm.CTWC, '') 
                            AND COALESCE(m.ctratio, '') = COALESCE(pm.ctratio, '') 
                            AND COALESCE(m.ptratio, '') = COALESCE(pm.ptratio, '') 
                            AND COALESCE(m.VltgRtg, '') = COALESCE(pm.VltgRtg , '')
                            ) AS AvailableMetersCount	
                            FROM ProjectMeterTypes as pm WHERE pm.PrjctName = @PrjctName ) t  Group by MfrName";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "ProjectMeterTypes";
                dataTable.Columns["MfrName"].ColumnName = "Manufacture";
                dataTable.Columns["Qty"].ColumnName = "Quantity";
                dataTable.Columns["AvailableMetersCount"].ColumnName = "AvailableMetersCount";
                dataTable.Columns["PendingMetersCount"].ColumnName = "PendingMetersCount";
            }

            return dataTable;
        }

        private DataTable GetProjectMeterTypesDetail(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataTable dataTable = null;

            string query = @"SELECT pm.MfrName, pm.Phase, pm.Wire, pm.CurrRtgMin, pm.CurrRtgMax, pm.CTWC, pm.CtRatio, pm.PtRatio, pm.VltgRtg, pm.Qty, Count(m.MtrNo) AS AvailableMetersCount 
                            FROM ProjectMeterTypes as pm LEFT Join
                            Meter m on pm.prjctname = m.prjctname
                            AND m.IsActive = true
                            AND COALESCE(m.MfrName, '') = COALESCE(pm.MfrName, '') 
                            AND COALESCE(m.Phase, '') = COALESCE(pm.Phase, '') 
                            AND COALESCE(m.Wire, '') = COALESCE(pm.Wire, '') 
                            AND COALESCE(m.CurrRtgMax, '') = COALESCE(pm.CurrRtgMax, '') 
                            AND COALESCE(m.CurrRtgMin, '') = COALESCE(pm.CurrRtgMin, '') 
                            AND COALESCE(m.CTWC, '') = COALESCE(pm.CTWC, '') 
                            AND COALESCE(m.ctratio, '') = COALESCE(pm.ctratio, '') 
                            AND COALESCE(m.ptratio, '') = COALESCE(pm.ptratio, '') 
                            AND COALESCE(m.VltgRtg, '') = COALESCE(pm.VltgRtg , '')
                            WHERE pm.PrjctName = @PrjctName Group by pm.MfrName, pm.Phase, pm.Wire, pm.CurrRtgMin, pm.CurrRtgMax, pm.CTWC, pm.CtRatio, pm.PtRatio, pm.VltgRtg, pm.Qty";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "ProjectMeterTypes";
                dataTable.Columns["MfrName"].ColumnName = "ManufactureName";
                dataTable.Columns["Phase"].ColumnName = "Phase";
                dataTable.Columns["Wire"].ColumnName = "Wire";
                dataTable.Columns["CurrRtgMin"].ColumnName = "CurrentRatingMin";
                dataTable.Columns["CurrRtgMax"].ColumnName = "CurrentRatingMax";
                dataTable.Columns["VltgRtg"].ColumnName = "VoltageRating";
                dataTable.Columns["CTWC"].ColumnName = "CTWC";
                dataTable.Columns["CtRatio"].ColumnName = "CtRatio";
                dataTable.Columns["PtRatio"].ColumnName = "PtRatio";
                dataTable.Columns["Qty"].ColumnName = "Quantity";
                dataTable.Columns["AvailableMetersCount"].ColumnName = "AvailableMetersCount";
            }

            return dataTable;
        }

        private DataTable GetProjectVendors(string projectName)
        {
            DataTable dataTable = null;

            string query = @"SELECT pv.CmpnyName, pv.WrkType, CntctPrsn, CntctDtl, EmailId, Adds, Cast(pv.CreatedDate as varchar), 
                             Count(Meter.mtrno) as AllocatedMeters FROM ProjectVendors AS pv
                             LEFT JOIN AllocatedMeters AS am ON pv.cmpnyname = am.cmpnyname AND pv.wrktype = am.wrktype
                             LEFT JOIN Meter ON Meter.mtrno = am.mtrno AND Meter.PrjctName = pv.PrjctName AND Meter.IsActive = true
                             WHERE pv.PrjctName = @PrjctName
                             GROUP BY pv.CmpnyName, pv.WrkType, CntctPrsn, CntctDtl, EmailId, Adds, pv.CreatedDate ORDER BY pv.CmpnyName DESC";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@PrjctName", projectName);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = "ProjectVendors";
                dataTable.Columns["CmpnyName"].ColumnName = "CompanyName";
                dataTable.Columns["WrkType"].ColumnName = "WorkType";
                dataTable.Columns["CntctPrsn"].ColumnName = "ContactPerson";
                dataTable.Columns["CntctDtl"].ColumnName = "ContactDetail";
                dataTable.Columns["EmailId"].ColumnName = "EmailID";
                dataTable.Columns["Adds"].ColumnName = "Address";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dataTable.Columns["AllocatedMeters"].ColumnName = "AllocatedMeters";
                //dataTable.Columns["IsActive"].ColumnName = "IsActive";
            }

            return dataTable;
        }

        private void AddProjectVendors(string projectName, List<Vendor> projectVendor)
        {
            string sqlQuery = @"INSERT INTO ProjectVendors(PrjctName, CmpnyName, WrkType, CntctPrsn, CntctDtl, EmailId, Adds, CreatedDate)
                                VALUES (@ProjectName, @CmpnyName, @WrkType, @CntctPrsn, @CntctDtl, @EmailID, @Address, @CreatedDate)";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var prjctVndr in projectVendor)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@ProjectName", projectName);
                    parameters.Add("@CmpnyName", prjctVndr.CompanyName);
                    parameters.Add("@WrkType", prjctVndr.WorkType);
                    parameters.Add("@CntctPrsn", prjctVndr.ContactPerson);
                    parameters.Add("@CntctDtl", prjctVndr.ContactDetail);
                    parameters.Add("@EmailID", prjctVndr.EmailID);
                    parameters.Add("@Address", prjctVndr.Address);
                    parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        private void AddProjectMeterTypes(string projectName, List<ProjectMeterType> projectMeterTypes)
        {
            string sqlQuery = @"INSERT INTO ProjectMeterTypes(PrjctName, MfrName, Phase, Wire, CurrRtgMin, CurrRtgMax, Qty, CTWC, CtRatio, PtRatio, VltgRtg, CreatedDate) 
                                  VALUES (@ProjectName, @MfrName, @Phase, @Wire, @CurrRtgMin, @CurrRtgMax, @Qty, @CTWC, @CtRatio, @PtRatio, @VltgRtg, @CreatedDate)";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var PrjctMtrTyp in projectMeterTypes)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@ProjectName", projectName);
                    parameters.Add("@MfrName", PrjctMtrTyp.ManufactureName);
                    parameters.Add("@Phase", PrjctMtrTyp.Phase);
                    parameters.Add("@Wire", PrjctMtrTyp.Wire);
                    parameters.Add("@CurrRtgMin", PrjctMtrTyp.CurrentRatingMin);
                    parameters.Add("@CurrRtgMax", PrjctMtrTyp.CurrentRatingMax);
                    parameters.Add<int>("@Qty", PrjctMtrTyp.Quantity);
                    parameters.Add("@CTWC", PrjctMtrTyp.CTWC);
                    parameters.Add("@CtRatio", PrjctMtrTyp.CTRatio);
                    parameters.Add("@PtRatio", PrjctMtrTyp.PTRatio);
                    parameters.Add("@VltgRtg", PrjctMtrTyp.VoltageRating);
                    parameters.Add("@CreatedDate", DateTime.Now);
                    //parameters.Add<int>("@CreatedBy", userID);
                    //parameters.Add<bool>("@IsActive", true);

                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        private void AddProjectModemTypes(string projectName, List<ProjectModemType> projectModemTypes)
        {
            string sqlQuery = @"INSERT INTO ProjectModemTypes(PrjctName, MfrName, Type, Qty, CreatedDate) 
                                  VALUES (@PrjctName, @MfrName, @Qty, @Type, @CreatedDate)";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var PrjctModemTyp in projectModemTypes)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@ProjectName", projectName);
                    parameters.Add("@MfrName", PrjctModemTyp.ManufactureName);
                    parameters.Add("@Type", PrjctModemTyp.Type);
                    parameters.Add("@Qty", PrjctModemTyp.Quantity);
                    parameters.Add("@CreatedDate", DateTime.Now);
                    //parameters.Add<int>("@CreatedBy", userID);
                    //parameters.Add<bool>("@IsActive", true);

                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        private void UpdateProjectVendors(string projectName, List<Vendor> projectVendor)
        {
            string sqlQuery = @"UPDATE ProjectVendors SET CntctPrsn = @CntctPrsn, CntctDtl = @CntctDtl, EmailId = @EmailID, Adds = @Address
                                WHERE ProjectVendors.PrjctName = @ProjectName AND ProjectVendors.CmpnyName = @CmpnyName AND ProjectVendors.WrkType = @WrkType;

                                INSERT INTO ProjectVendors(PrjctName, CmpnyName, WrkType, CntctPrsn, CntctDtl, EmailId, Adds, CreatedDate)
                                Select Prjct, Cmpny, Wrkty, Cp, Cd, Eid, Add, Cdate from (SELECT Prjct, Cmpny, Wrkty, Cp, Cd, Eid, Add, Cdate, PrjctName from 
                                (SELECT @ProjectName AS prjct, @CmpnyName as Cmpny, @WrkType as Wrkty, @CntctPrsn as Cp, @CntctDtl as Cd, @EmailID as Eid, 
                                @Address as Add, @CreatedDate as Cdate) as t
                                Left Join ProjectVendors On Prjct = ProjectVendors.PrjctName AND Cmpny = ProjectVendors.cmpnyName AND wrkty = ProjectVendors.WrkType) 
                                tt Where tt.PrjctName is null";


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var prjctVndr in projectVendor)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@ProjectName", projectName);
                    parameters.Add("@CmpnyName", prjctVndr.CompanyName);
                    parameters.Add("@WrkType", prjctVndr.WorkType);
                    parameters.Add("@CntctPrsn", prjctVndr.ContactPerson);
                    parameters.Add("@CntctDtl", prjctVndr.ContactDetail);
                    parameters.Add("@EmailID", prjctVndr.EmailID);
                    parameters.Add("@Address", prjctVndr.Address);
                    parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        private void UpdateProjectMeterTypes(string projectName, List<ProjectMeterType> projectMeterTypes)
        {
            string sqlQuery = @"UPDATE ProjectMeterTypes SET Qty = (CASE WHEN Qty < @Qty THEN @Qty ELSE Qty END ) WHERE PrjctName = @ProjectName 
                                AND MfrName = @MfrName AND Phase = @Phase AND Wire = @Wire AND CurrRtgMax = @CurrRtgMax
                                AND CurrRtgMin = @CurrRtgMin AND CTWC = @CTWC AND CtRatio = @CtRatio AND PtRatio = @PtRatio AND VltgRtg = @VltgRtg;

                                INSERT INTO ProjectMeterTypes(PrjctName, MfrName, Phase, Wire, CurrRtgMin, CurrRtgMax, Qty, CTWC, CtRatio, PtRatio, VltgRtg, CreatedDate) 
                                Select pn, mname, ph, wr, crmin, crmax, qt, sctwc, cr, pr, vr, @CreatedDate from 
                                (SELECT pn, mname, ph, wr, crmin, crmax, qt, sctwc, cr, pr, vr, PrjctName, MfrName, Phase, Wire, CurrRtgMin, CurrRtgMax, Qty, CTWC, CtRatio, PtRatio, VltgRtg from                                 
                                (SELECT @ProjectName AS pn, @MfrName AS mname, @Phase AS ph, @Wire AS wr, @CurrRtgMin AS crmin, @CurrRtgMax AS crmax, @Qty AS qt, 
                                @CTWC AS sctwc, @CtRatio AS cr, @PtRatio AS pr, @VltgRtg AS vr) as t
                                Left Join ProjectMeterTypes On pn = PrjctName AND mname = MfrName AND ph = Phase AND wr = Wire AND crmax = CurrRtgMax AND crmin = CurrRtgMin 
                                AND sctwc = CTWC AND cr = CtRatio AND pr = PtRatio AND vr = VltgRtg) 
                                AS tt Where tt.PrjctName is null AND tt.MfrName is null AND tt.Phase is null AND tt.Wire is null AND tt.CurrRtgMin is null AND 
                                tt.CurrRtgMax is null AND tt.Qty is null AND tt.CTWC is null AND tt.CtRatio is null AND tt.PtRatio is null AND tt.VltgRtg is null;

                                UPDATE Project SET TtlQty = (SELECT SUM(Qty) FROM ProjectMeterTypes WHERE ProjectMeterTypes.PrjctName = @ProjectName) WHERE PrjctName = @ProjectName";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                foreach (var PrjctMtrTyp in projectMeterTypes)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@ProjectName", projectName);
                    parameters.Add("@MfrName", PrjctMtrTyp.ManufactureName);
                    parameters.Add("@Phase", PrjctMtrTyp.Phase);
                    parameters.Add("@Wire", PrjctMtrTyp.Wire);
                    parameters.Add("@CurrRtgMax", PrjctMtrTyp.CurrentRatingMax);
                    parameters.Add("@CurrRtgMin", PrjctMtrTyp.CurrentRatingMin);
                    parameters.Add<int>("@Qty", PrjctMtrTyp.Quantity);
                    parameters.Add("@CTWC", PrjctMtrTyp.CTWC);
                    parameters.Add("@CtRatio", PrjctMtrTyp.CTRatio);
                    parameters.Add("@PtRatio", PrjctMtrTyp.PTRatio);
                    parameters.Add("@VltgRtg", PrjctMtrTyp.VoltageRating);
                    parameters.Add("@CreatedDate", DateTime.Now);

                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        #region JioDashboard
        public async Task<JioDashboardResponse> GetJioDashboardAsync(string fromdate,string todate)
        {
            var result = new JioDashboardResponse();

            try
            {
                string query = @"select * from public.fn_jio_dashboard( @fromdate, @todate )";

                ParameterCollection parameters = new ParameterCollection();

                parameters.Add("@fromdate",string.IsNullOrWhiteSpace(fromdate) ? DBNull.Value : (object)DateTime.Parse(fromdate));

                parameters.Add("@todate", string.IsNullOrWhiteSpace(todate) ? DBNull.Value : (object)DateTime.Parse(todate));

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(
                        query,
                        parameters);

                    if (dt.Rows.Count > 0)
                    {
                        DataRow row = dt.Rows[0];

                        result.TotalRequestsReceived =
                            Convert.ToInt32(row["total_requests"]);

                        result.SuccessfullySynced =
                            Convert.ToInt32(row["synced_requests"]);

                        result.PendingForSync =
                            Convert.ToInt32(row["pending_requests"]);

                        result.ValidationFailures =
                            Convert.ToInt32(row["failed_requests"]);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[JioDashboard] Error: {ex.Message}");
            }

            return result;
        }

        //public async Task<List<JioRequestDto>> GetJioRequestsAsync(string fromdate,string todate,string status,string search,int page,int pageSize)
        //{
        //    var result = new List<JioRequestDto>();

        //    string query = @"
        //                    SELECT
        //                        request_id,
        //                        customer_name,
        //                        request_type,
        //                        created_date,
        //                        sync_status,
        //                        jio_transaction_id,
        //                        last_sync_attempt,
        //                        error_message
        //                    FROM jio_sync_request
        //                    WHERE
        //                        (@status IS NULL OR sync_status = @status)
        //                    AND (
        //                        @search IS NULL OR
        //                        request_id ILIKE '%' || @search || '%' OR
        //                        customer_name ILIKE '%' || @search || '%'
        //                    )
        //                    AND (
        //                        @fromdate IS NULL OR created_date >= @fromdate::timestamp
        //                    )
        //                    AND (
        //                        @todate IS NULL OR created_date <= @todate::timestamp
        //                    )
        //                    ORDER BY created_date DESC
        //                    LIMIT @pageSize OFFSET ((@page - 1) * @pageSize);
        //                    ";

        //    ParameterCollection parameters = new ParameterCollection();
        //    parameters.Add("@fromdate", fromdate);
        //    parameters.Add("@todate", todate);
        //    parameters.Add("@status", status);
        //    parameters.Add("@search", search);
        //    parameters.Add("@page", page);
        //    parameters.Add("@pageSize", pageSize);

        //    using (DataLibraryHelper db = GetDataLibraryInstance())
        //    {
        //        DataTable dt = await db.SQLGetDataTableAsync(query, parameters);

        //        foreach (DataRow row in dt.Rows)
        //        {
        //            result.Add(new JioRequestDto
        //            {
        //                RequestId = row["request_id"].ToString(),
        //                CustomerName = row["customer_name"].ToString(),
        //                RequestType = row["request_type"].ToString(),
        //                CreatedDate = Convert.ToDateTime(row["created_date"]),
        //                SyncStatus = row["sync_status"].ToString(),
        //                JioTransactionId = row["jio_transaction_id"].ToString(),
        //                LastSyncAttempt = row["last_sync_attempt"] == DBNull.Value
        //                    ? null
        //                    : Convert.ToDateTime(row["last_sync_attempt"]),
        //                ErrorMessage = row["error_message"].ToString()
        //            });
        //        }
        //    }

        //    return result;
        //}

        public async Task<JioRequestResponse> GetJioRequestsAsync(string fromdate, string todate, string status, string search, int page, int pageSize)
        {
            var result = new JioRequestResponse
            {
                Requests = new List<JioRequestDto>(),
                TotalRecords = 0
            };

            try
            {
                string query = @"
    SELECT *
    FROM public.fn_get_jio_requests(
        @fromdate::timestamp,
        @todate::timestamp,
        @status,
        @search,
        @page,
        @pageSize
    )";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@fromdate", fromdate);
                parameters.Add("@todate", todate);
                parameters.Add("@status", status);
                parameters.Add("@search", search);
                parameters.Add("@page", page);
                parameters.Add("@pageSize", pageSize);

                using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
                {
                    DataTable dt = await dataLibrary.SQLGetDataTableAsync(
                        query,
                        parameters);

                    if (dt.Rows.Count > 0)
                    {
                        result.TotalRecords = Convert.ToInt32(dt.Rows[0]["totalrecords"]);

                        foreach (DataRow row in dt.Rows)
                        {
                            result.Requests.Add(new JioRequestDto
                            {
                                RequestId = row["request_id"]?.ToString(),
                                AccountId = row["accountid"]?.ToString(),
                                ConsumerName = row["consumername"]?.ToString(),
                                metersrno = row["metersrno"]?.ToString(),
                                mobilenumber = row["mobilenumber"]?.ToString(),
                                prepaidpostpaidflag = row["prepaidpostpaidflag"]?.ToString(),

                                // FIX 1: Safely handle missing CreatedDate
                                CreatedDate = row["createddate"] == DBNull.Value
                                    ? DateTime.MinValue
                                    : Convert.ToDateTime(row["createddate"]),

                                SyncStatus = row["sync4"]?.ToString(),

                                // FIX 2: Removed the dangerous (DateTime) wrapper that was causing the crash
                                lastattemptonboardsyncdate = row["lastattemptonboardsyncdate"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(row["lastattemptonboardsyncdate"]),

                                validationerror = row["validationerror"]?.ToString(),
                                jioonboardconsumerremark = row["jioonboardconsumerremark"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[JioRequests] Error: {ex.Message}");
                throw;
            }

            return result;
        }
        #endregion
    }
}

