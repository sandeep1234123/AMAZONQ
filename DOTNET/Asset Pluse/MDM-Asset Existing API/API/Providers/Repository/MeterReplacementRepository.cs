using System;
using System.Collections.Generic;
using System.Data;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;

namespace Providers.Repository
{
    public class MeterReplacementRepository : BaseApplicationRepository, IMeterReplacementRepository
    {
        public MeterReplacementRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT OMD.ConsumNo, OMD.MtrNo, OMD.InstlDate, OMD.ReplcDate, OMD.LastRdngDate, 
                                 (SELECT ReadingValue FROM MeterReading WHERE MtrNo = OMD.MtrNo AND Event = 'Replacement' AND Cast(EventDate as DATE) = Cast(OMD.ReplcDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1) AS LastRdngKWH,
                                 (SELECT ReadingValue FROM MeterReading WHERE MtrNo = OMD.MtrNo AND Event = 'Replacement' AND Cast(EventDate as DATE) = Cast(OMD.ReplcDate as DATE) AND ReadingType = 'readingkVAh' LIMIT 1) AS LastRdngKVAH,
                                 OMD.NewMtrNo, OMD.Remark";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM OldMeterDetails AS OMD Inner Join Meter on OMD.MtrNo = Meter.MtrNo";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("replacementDateFrom"))
                {
                    DateTime replcDateFrom = Convert.ToDateTime(rangeRequest.Filters["replacementDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" OMD.ReplcDate >= @StartDate";
                    parameters.Add("@StartDate", replcDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("replacementDateTo"))
                {
                    DateTime replcDateTo = Convert.ToDateTime(rangeRequest.Filters["replacementDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" OMD.ReplcDate <= @EndDate";
                    parameters.Add("@EndDate", replcDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("consumerNumber", out string consumerNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("meterNumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" OMD.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "OMD.CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dataTable.Columns["MtrNo"].ColumnName = "OldMeterNumber";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["ReplcDate"].ColumnName = "ReplacementDate";
                dataTable.Columns["LastRdngDate"].ColumnName = "LastReadingDate";
                dataTable.Columns["LastRdngKWH"]!.ColumnName = "LastRdngKWH";
                dataTable.Columns["LastRdngKVAH"]!.ColumnName = "LastRdngKVAH";
                dataTable.Columns["NewMtrNo"].ColumnName = "NewMeterNumber";
                dataTable.Columns["Remark"].ColumnName = "ReplacementRemark";
            }

            return dataTable;
        }

        public DataSet Get(string meterNumber, string consumerNumber, DateTime? replacementDate, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();

            string query = @"with cte AS ( 
	                         SELECT a.ConsumNo, a.MtrNo, a.InstlType, a.InstlDate, a.InstledBy, a.InstlAdds, a.InstlRmk, a.SnctndLoad, a.snctndloadunit, a.TrffCtgry, a.IsPrePaid, a.RechgAmt, a.Latitude, a.Longitude, a.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy,                                                      
                             'Installation' as Event,om.nop as NatureOfPremises FROM Meterinstallation a 
                             INNER JOIN OldMeterDetails om ON om.NewMtrNo = a.MtrNo AND om.NewMtrInstlDate = a.InstlDate AND om.ConsumNo = a.ConsumNo
                             LEFT JOIN Hierarchy ON Hierarchy.Id = a.OfclHrchy
                             WHERE om.MtrNo = @meterNumber 
	                         UNION  
	                         SELECT b.ConsumNo, b.MtrNo, b.InstlType, b.InstlDate, b.InstledBy, b.InstlAdds, b.InstlRmk, b.SnctndLoad, b.TrffCtgry, b.IsPrePaid, b.RechgAmt, b.Latitude, b.Longitude, b.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy, 'MoveOut' as Event,b.nop as NatureOfPremises    
	                         FROM metermoveout b INNER JOIN OldMeterDetails om ON om.NewMtrNo = b.MtrNo AND om.NewMtrInstlDate = b.InstlDate AND om.ConsumNo = b.ConsumNo 
	                         LEFT JOIN Hierarchy ON Hierarchy.Id = b.OfclHrchy
                             WHERE om.MtrNo = @meterNumber
	                         UNION 
	                         SELECT c.ConsumNo, c.MtrNo, c.InstlType, c.InstlDate, c.InstledBy, c.InstlAdds, c.InstlRmk, c.SnctndLoad, c.TrffCtgry, c.IsPrePaid, c.RechgAmt, c.Latitude, c.Longitude, c.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy, 'Replacement' as Event,c.nop as NatureOfPremises 
	                         FROM OldMeterDetails c INNER JOIN OldMeterDetails om ON om.NewMtrNo = c.MtrNo AND om.NewMtrInstlDate = c.InstlDate AND om.ConsumNo = c.ConsumNo
                             LEFT JOIN Hierarchy ON Hierarchy.Id = c.OfclHrchy
	                         WHERE om.MtrNo = @meterNumber)

                             SELECT cte.ConsumNo, cte.MtrNo, Meter.Phase, Meter.CTWC, cte.InstlType, cte.InstlDate, cte.InstledBy, cte.InstlAdds, cte.InstlRmk, cte.SnctndLoad, cte.TrffCtgry, 
                             cte.IsPrePaid, cte.RechgAmt, omd.MtrNo as OldMtrNo, omd.ReplcDate, omd.LastRdngDate, omd.RFC, omd.Remark, cte.Latitude, cte.Longitude, cte.NwDvcCode, cte.OfficeHierarchy, cte.Event ,cte.NatureOfPremises
                             FROM OldMeterDetails AS omd INNER JOIN Meter ON Meter.MtrNo = omd.MtrNo 
                             LEFT JOIN cte ON cte.MtrNo = omd.newmtrno AND cte.InstlDate = omd.NewMtrInstlDate AND cte.ConsumNo = omd.ConsumNo
                             Where omd.MtrNo = @meterNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@meterNumber", meterNumber);

            if (!string.IsNullOrEmpty(consumerNumber))
            {
                query += " AND omd.ConsumNo = @ConsumNo ";
                parameters.Add("@ConsumNo", consumerNumber);
            }

            if (replacementDate != null)
            {
                query += "AND Cast(omd.ReplcDate as Date) = Cast(@ReplacementDate as Date) ";
                parameters.Add<DateTime>("@ReplacementDate", replacementDate);
            }

            DataTable dtReplacement = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtReplacement = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtReplacement?.Rows.Count > 0)
            {
                dtReplacement.TableName = "MeterReplacement";
                dtReplacement.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtReplacement.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtReplacement.Columns["Phase"].ColumnName = "Phase";
                dtReplacement.Columns["CTWC"].ColumnName = "CTWC";
                dtReplacement.Columns["InstlType"].ColumnName = "InstallationType";
                dtReplacement.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtReplacement.Columns["InstledBy"].ColumnName = "InstalledBy";
                dtReplacement.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtReplacement.Columns["InstlRmk"].ColumnName = "InstallationRemark";
                dtReplacement.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
                dtReplacement.Columns["snctndloadunit"].ColumnName = "SanctionedLoadUnit";
                dtReplacement.Columns["TrffCtgry"].ColumnName = "TariffCategory";
                dtReplacement.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtReplacement.Columns["RechgAmt"].ColumnName = "RechargeAmount";
                dtReplacement.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dtReplacement.Columns["ReplcDate"].ColumnName = "ReplacementDate";
                dtReplacement.Columns["LastRdngDate"].ColumnName = "LastReadingDate";
                //TODO: RFC logic
                dtReplacement.Columns["RFC"].ColumnName = "ReasonForchange";
                dtReplacement.Columns["Remark"].ColumnName = "OldMeterRemark";
                dtReplacement.Columns["Event"].ColumnName = "Event";
                dtReplacement.Columns["Latitude"].ColumnName = "Latitude";
                dtReplacement.Columns["Longitude"].ColumnName = "Longitude";
                dtReplacement.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtReplacement.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";
                dtReplacement.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";

                dataset.Tables.Add(dtReplacement);
                dataset.Tables.Add(GetMeterSealsDetail(dtReplacement.Rows[0].ReadString("MeterNumber"), dtReplacement.Rows[0].ReadDateTime("InstallationDate"), dtReplacement.Rows[0].ReadString("Event"), "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(dtReplacement.Rows[0].ReadString("MeterNumber"), dtReplacement.Rows[0].ReadDateTime("InstallationDate"), dtReplacement.Rows[0].ReadString("Event"), "InitialMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(dtReplacement.Rows[0].ReadString("MeterNumber"), dtReplacement.Rows[0].ReadDateTime("InstallationDate"), dtReplacement.Rows[0].ReadString("Event"), "InitialMeterImagesAndVideo"));

                dataset.Tables.Add(GetMeterSealsDetail(meterNumber, dtReplacement.Rows[0].ReadDateTime("ReplacementDate"), "Replacement", "OldMeterSealsDetail"));
                dataset.Tables.Add(GetMeterReading(meterNumber, dtReplacement.Rows[0].ReadDateTime("ReplacementDate"), "Replacement", "OldMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, dtReplacement.Rows[0].ReadDateTime("ReplacementDate"), "Replacement", "OldMeterImagesAndVideo"));
            }

            return dataset;
        }

        public string GetReplaceMeterDetails(string meterNumber, DateTime? replacementDate, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string InstallationType = string.Empty;

            string query = $"SELECT InstlType FROM OldMeterDetails WHERE Mtrno = @Mtrno";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber);

            if (replacementDate != null)
            {
                query += " AND Cast(ReplcDate as Date) = Cast(@ReplcDate as Date) ";
                parameters.Add("@ReplcDate", replacementDate);
            }

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                InstallationType = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));
            }

            return InstallationType;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = $@"SELECT DISTINCT ConsumNo, OldMeterDetails.MtrNo FROM OldMeterDetails Inner Join Meter on OldMeterDetails.MtrNo = Meter.MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("replacementDateFrom"))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    DateTime replcDateFrom = Convert.ToDateTime(rangeRequest.Filters["replacementDateFrom"]);
                    whereClause += @$" ReplcDate >= @StartDate";
                    parameters.Add("@StartDate", replcDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("replacementDateTo"))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    DateTime replcDateTo = Convert.ToDateTime(rangeRequest.Filters["replacementDateTo"]);
                    whereClause += @$" ReplcDate <= @EndDate";
                    parameters.Add("@EndDate", replcDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("consumerNumber", out string consumerNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("meterNumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" OldMeterDetails.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            query = PaginationQuery(query, "ConsumNo", "asc", rangeRequest, parameters);

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["ConsumNo"].ColumnName = "consumerNumber";
                dataTable.Columns["MtrNo"].ColumnName = "meterNumber";
            }

            return dataTable;
        }

        public string Add(MeterInstallation installationDetails, string installationStatus, string replacementStatus, int? officeHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO MeterInstallation(ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, TrffCtgry,
                                IsPrePaid, RechgAmt, Latitude, Longitude, NwDvcCode, Pole, OfclHrchy, CreatedDate, CreatedBy,nop,mf) VALUES(@ConsumNo, @MtrNo, @InstlType, @InstlDate, @InstledBy, @InstlAdds,
                                @InstlRmk, @SnctndLoad, @TrffCtgry, @IsPrePaid, @RechgAmt, @Latitude, @Longitude, @NwDvcCode, @Pole, @OfclHrchy, @CreatedDate, @CreatedBy,@nop,@mf)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", installationDetails.ConsumerNumber);
            parameters.Add("@MtrNo", installationDetails.MeterNumber);
            parameters.Add("@InstlType", installationDetails.InstallationType);
            parameters.Add<DateTime>("@InstlDate", installationDetails.InstallationDate);
            parameters.Add("@InstledBy", installationDetails.InstalledBy);
            parameters.Add("@InstlAdds", installationDetails.InstallationAddress);
            parameters.Add("@InstlRmk", installationDetails.InstallationRemark);
            parameters.Add<decimal>("@SnctndLoad", installationDetails.SanctionedLoad);
            parameters.Add("@TrffCtgry", installationDetails.TariffCategory);
            parameters.Add<bool>("@IsPrePaid", installationDetails.IsPrePaid);
            parameters.Add<Decimal>("@RechgAmt", installationDetails.RechargeAmount);
            parameters.Add<Decimal>("@Latitude", installationDetails.Latitude);
            parameters.Add<Decimal>("@Longitude", installationDetails.Longitude);
            parameters.Add("@NwDvcCode", installationDetails.NetworkDeviceCode);
            parameters.Add("@Pole", installationDetails.Pole);
            parameters.Add<int>("@OfclHrchy", officeHierarchyId);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            //---change in NOP
            parameters.Add("@nop", installationDetails.NatureOfPremises);
            parameters.Add("@mf", installationDetails.MF);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            if (identity > 0)
            {
                PostInstallationOpration(installationDetails, installationStatus, replacementStatus, tenantID, userID);
            }

            return identity.ToString();
        }

        public void PostInstallationOpration(MeterInstallation installationDetails, string installationStatus, string replacementStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) Values (@MtrNo, @MtrStatus, @MtrStatus, @CreatedDate, @CreatedBy);
                                UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @MtrStatus WHERE mtrno = @mtrno;
                                UPDATE AllocatedMeters SET CmpnyName = (SELECT CmpnyName FROM Vendor Where CmpnyName = 'Utility') , 
                                WrkType = (SELECT WrkType FROM Vendor Where CmpnyName = 'Utility'), 
                                AllocateDate = @CreatedDate WHERE MtrNo = @MtrNo;";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", installationDetails.MeterNumber);
            parameters.Add("@MtrStatus", installationStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            if (installationDetails.IsOldMeterDetails)
            {
                AddOldMeterDetails(installationDetails, replacementStatus, tenantID, userID);
            }

            AddMeterSeals(installationDetails.MeterNumber, installationDetails.MeterSealNumbers, "Installation", installationDetails.InstallationDate);
            AddMeterImages(installationDetails.MeterNumber, installationDetails.MeterImages, "Installation", installationDetails.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", installationDetails.MeterVideo);
            AddMeterImages(installationDetails.MeterNumber, video, "Installation", installationDetails.InstallationDate);
            AddMeterReadings(installationDetails.MeterNumber, installationDetails.MeterInitialReadings, "Installation", installationDetails.InstallationDate);
        }

        private void AddOldMeterDetails(MeterInstallation meterInstallation, string replacementStatus, int tenantID, int userID)
        {
            if (meterInstallation.IsOldMeterDetails && !string.IsNullOrEmpty(meterInstallation.OldMeterNumber))
            {
                int identity = -1;

                string query = @"INSERT INTO OldMeterDetails (ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, 
                                 trffctgry, IsPrePaid, RechgAmt, ReplcDate, LastRdngDate, RFC, Remark, NewMtrNo, NewMtrInstlDate, CreatedDate, CreatedBy,nop)
                                 SELECT ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, trffctgry, IsPrePaid, RechgAmt, 
                                 @ReplcDate, @LastRdngDate, @RFC, @Remark, @NewMtrNo, @NewMtrInstlDate, @CreatedDate, @CreatedBy, nop 
                                 FROM MeterInstallation WHERE MtrNo = @MtrNo;
                                 DELETE FROM MeterInstallation WHERE mtrno = @mtrno";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
                parameters.Add("@ReplcDate", meterInstallation.InstallationDate);
                parameters.Add("@LastRdngDate", meterInstallation.LastReadingDate);
                parameters.Add("@Rfc", meterInstallation.ReasonForChange);
                parameters.Add("@Remark", meterInstallation.OldMeterRemarks);
                parameters.Add("@NewMtrNo", meterInstallation.MeterNumber);
                parameters.Add<DateTime>("@NewMtrInstlDate", meterInstallation.InstallationDate);
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(query, parameters, true));
                }

                if (identity > 0)
                {
                    PostOldMeterOpration(meterInstallation, replacementStatus, tenantID, userID);
                }
            }
        }

        public void PostOldMeterOpration(MeterInstallation meterInstallation, string replacementStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) Values (@MtrNo, @MtrStatus, @MtrStatus, @CreatedDate, @CreatedBy);
                                UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @MtrStatus WHERE mtrno = @mtrno;";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterInstallation.OldMeterNumber);
            parameters.Add("@MtrStatus", replacementStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            AddMeterSeals(meterInstallation.OldMeterNumber, meterInstallation.OldMeterSealNumbers, "Replacement", meterInstallation.InstallationDate);
            AddMeterImages(meterInstallation.OldMeterNumber, meterInstallation.OldMeterImages, "Replacement", meterInstallation.InstallationDate);
            AddMeterReadings(meterInstallation.OldMeterNumber, meterInstallation.OldMeterReadings, "Replacement", meterInstallation.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", meterInstallation.OldMeterVideo);
            AddMeterImages(meterInstallation.OldMeterNumber, video, "Replacement", meterInstallation.InstallationDate);
        }

        private void AddMeterReadings(string meterNumber, List<MeterReading> meterReadings, string eventType, DateTime? eventDate)
        {
            if (meterReadings != null)
            {
                string sqlQuery = @"INSERT INTO MeterReading (MtrNo, ReadingType, ReadingValue, Event, EventDate, CreatedDate) 
                                    VALUES(@MtrNo, @ReadingType, @ReadingValue, @Event, @EventDate, @CreatedDate)";

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var reading in meterReadings)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@ReadingType", reading.ReadingType);
                        parameters.Add<Decimal>("@ReadingValue", reading.ReadingValue);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }

        private void AddMeterSeals(string meterNumber, List<MeterSealDetails> meterSeals, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO MeterSealDetails (MtrNo, Sealtype, SealName, SealValue, Event, EventDate, CreatedDate) 
                                VALUES(@MtrNo, @Sealtype, @SealName, @SealValue, @Event, @EventDate, @CreatedDate)";

            if (meterSeals != null)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var meterseals in meterSeals)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@SealType", meterseals.SealType);
                        parameters.Add("@SealName", meterseals.SealName);
                        parameters.Add("@SealValue", meterseals.SealValue);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }

        private void AddMeterImages(string meterNumber, Dictionary<string, UploadedFile> uploadedImages, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO MeterImage(MtrNo, MtrImg, ImgType, Event, EventDate, CreatedDate) VALUES(@MtrNo, @MtrImg, @ImgType, @Event, @EventDate, @CreatedDate)";

            if (uploadedImages != null && uploadedImages.Count > 0)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var images in uploadedImages)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@MtrImg", images.Value?.FileName);
                        parameters.Add("@ImgType", images.Key);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }

        private DataTable GetMeterSealsDetail(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealType, SealName, SealValue FROM MeterSealDetails WHERE SealValue is not null and MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add<DateTime>("@EventDate", eventDate);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["SealType"].ColumnName = "SealType";
                dataTable.Columns["SealName"].ColumnName = "SealName";
                dataTable.Columns["SealValue"].ColumnName = "SealValue";
            }

            return dataTable;
        }

        private DataTable GetMeterReading(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT ReadingType, ReadingValue FROM MeterReading WHERE ReadingValue is not null and MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add<DateTime>("@EventDate", eventDate);

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["ReadingType"].ColumnName = "ReadingType";
                dataTable.Columns["ReadingValue"].ColumnName = "ReadingValue";
            }

            return dataTable;
        }

        private DataTable GetMeterImagesAndVideo(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT MtrImg, ImgType, FilePath FROM MeterImage INNER JOIN File ON File.FileName = MtrImg  WHERE MtrImg is not null AND 
                             MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE) AND (File.FileType = @Image OR File.FileType = @Video)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add<DateTime>("@EventDate", eventDate);

            if (eventType == "Installation")
            {
                parameters.Add("@Image", "installationmeterimage");
                parameters.Add("@Video", "installationmetervideo");
            }
            else if (eventType == "MoveOut")
            {
                parameters.Add("@Image", "oldmeterimage");
                parameters.Add("@Video", "oldmetervideo");
            }
            else
            {
                parameters.Add("@Image", "oldmeterimage");
                parameters.Add("@Video", "oldmetervideo");
            }

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.TableName = table;
                dataTable.Columns["MtrImg"].ColumnName = "FileName";
                dataTable.Columns["ImgType"].ColumnName = "FileType";
                dataTable.Columns["FilePath"].ColumnName = "FilePath";
            }

            return dataTable;
        }

        public DataTable GetMeterReplacementHistory(string consumerNumber,DateTime? fromDate,DateTime? toDate,string feeder,string dtr,int tenantID,int userID,bool isDebuggingEnabled = false)
        {
            string query = "SELECT * FROM public.get_meter_replacement_history(@ConsumerNumber, @FromDate, @ToDate, @Feeder, @DTR)";

            ParameterCollection prms = new ParameterCollection();
            prms.Add("@ConsumerNumber", consumerNumber);
            prms.Add("@FromDate", fromDate.HasValue ? fromDate.Value : (object)DBNull.Value);
            prms.Add("@ToDate", toDate.HasValue ? toDate.Value : (object)DBNull.Value);
            prms.Add("@Feeder", string.IsNullOrEmpty(feeder) ? (object)DBNull.Value : feeder);
            prms.Add("@DTR", string.IsNullOrEmpty(dtr) ? (object)DBNull.Value : dtr);

            using (DataLibraryHelper db = GetDataLibraryInstanceReadOnly())
            {
                return db.SQLGetDataTable(query, prms);
            }
        }
    }
}



