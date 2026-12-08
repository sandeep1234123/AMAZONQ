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
    public class ModemReplacementRepository : BaseApplicationRepository, IModemReplacementRepository
    {
        public ModemReplacementRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT OMD.ConsumNo, OMD.MtrNo, OMD.InstlDate, OMD.ReplcDate, OMD.LastRdngDate, 
                                         (SELECT ReadingValue FROM MeterReading WHERE MtrNo = OMD.MtrNo AND Event = 'Replacement' AND Cast(EventDate as DATE) = Cast(OMD.ReplcDate as DATE) AND ReadingType = 'readingkWh') AS LastRdngKWH,
                                         (SELECT ReadingValue FROM MeterReading WHERE MtrNo = OMD.MtrNo AND Event = 'Replacement' AND Cast(EventDate as DATE) = Cast(OMD.ReplcDate as DATE) AND ReadingType = 'readingkVAh') AS LastRdngKVAH,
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
	                         SELECT a.ConsumNo, a.MtrNo, a.InstlType, a.InstlDate, a.InstledBy, a.InstlAdds, a.InstlRmk, a.SnctndLoad, a.TrffCtgry, a.IsPrePaid, a.RechgAmt, a.Latitude, a.Longitude, a.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy,                                                      
                             'Installation' as Event FROM Meterinstallation a 
                             INNER JOIN OldMeterDetails om ON om.NewMtrNo = a.MtrNo AND om.NewMtrInstlDate = a.InstlDate AND om.ConsumNo = a.ConsumNo
                             LEFT JOIN Hierarchy ON Hierarchy.Id = a.OfclHrchy
                             WHERE om.MtrNo = @meterNumber 
	                         UNION  
	                         SELECT b.ConsumNo, b.MtrNo, b.InstlType, b.InstlDate, b.InstledBy, b.InstlAdds, b.InstlRmk, b.SnctndLoad, b.TrffCtgry, b.IsPrePaid, b.RechgAmt, b.Latitude, b.Longitude, b.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy, 'MoveOut' as Event  
	                         FROM metermoveout b INNER JOIN OldMeterDetails om ON om.NewMtrNo = b.MtrNo AND om.NewMtrInstlDate = b.InstlDate AND om.ConsumNo = b.ConsumNo 
	                         LEFT JOIN Hierarchy ON Hierarchy.Id = b.OfclHrchy
                             WHERE om.MtrNo = @meterNumber
	                         UNION 
	                         SELECT c.ConsumNo, c.MtrNo, c.InstlType, c.InstlDate, c.InstledBy, c.InstlAdds, c.InstlRmk, c.SnctndLoad, c.TrffCtgry, c.IsPrePaid, c.RechgAmt, c.Latitude, c.Longitude, c.NwDvcCode, 
                             LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy, 'Replacement' as Event 
	                         FROM OldMeterDetails c INNER JOIN OldMeterDetails om ON om.NewMtrNo = c.MtrNo AND om.NewMtrInstlDate = c.InstlDate AND om.ConsumNo = c.ConsumNo
                             LEFT JOIN Hierarchy ON Hierarchy.Id = c.OfclHrchy
	                         WHERE om.MtrNo = @meterNumber)

                             SELECT cte.ConsumNo, cte.MtrNo, Meter.Phase, Meter.CTWC, cte.InstlType, cte.InstlDate, cte.InstledBy, cte.InstlAdds, cte.InstlRmk, cte.SnctndLoad, cte.TrffCtgry, 
                             cte.IsPrePaid, cte.RechgAmt, omd.MtrNo as OldMtrNo, omd.ReplcDate, omd.LastRdngDate, omd.RFC, omd.Remark, cte.Latitude, cte.Longitude, cte.NwDvcCode, cte.OfficeHierarchy, cte.Event 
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
                dtReplacement.Columns["TrffCtgry"].ColumnName = "TariffCategory";
                dtReplacement.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtReplacement.Columns["RechgAmt"].ColumnName = "RechargeAmount";
                dtReplacement.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dtReplacement.Columns["ReplcDate"].ColumnName = "ReplacementDate";
                dtReplacement.Columns["LastRdngDate"].ColumnName = "LastReadingDate";
                dtReplacement.Columns["RFC"].ColumnName = "ReasonForchange";
                dtReplacement.Columns["Remark"].ColumnName = "OldMeterRemark";
                dtReplacement.Columns["Event"].ColumnName = "Event";
                dtReplacement.Columns["Latitude"].ColumnName = "Latitude";
                dtReplacement.Columns["Longitude"].ColumnName = "Longitude";
                dtReplacement.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtReplacement.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";

                dataset.Tables.Add(dtReplacement);
                dataset.Tables.Add(GetModemSealsDetail(dtReplacement.Rows[0].ReadString("ModemNumber"), dtReplacement.Rows[0].ReadDateTime("InstallationDate"), dtReplacement.Rows[0].ReadString("Event"), "InitialMeterSeals"));
                dataset.Tables.Add(GetModemReading(dtReplacement.Rows[0].ReadString("ModemNumber"), dtReplacement.Rows[0].ReadDateTime("InstallationDate"), dtReplacement.Rows[0].ReadString("Event"), "InitialMeterReadings"));
                dataset.Tables.Add(GetModemImagesAndVideo(dtReplacement.Rows[0].ReadString("ModemNumber"), dtReplacement.Rows[0].ReadDateTime("InstallationDate"), dtReplacement.Rows[0].ReadString("Event"), "InitialMeterImagesAndVideo"));

                dataset.Tables.Add(GetModemSealsDetail(meterNumber, dtReplacement.Rows[0].ReadDateTime("ReplacementDate"), "Replacement", "OldMeterSealsDetail"));
                dataset.Tables.Add(GetModemReading(meterNumber, dtReplacement.Rows[0].ReadDateTime("ReplacementDate"), "Replacement", "OldMeterReadings"));
                dataset.Tables.Add(GetModemImagesAndVideo(meterNumber, dtReplacement.Rows[0].ReadDateTime("ReplacementDate"), "Replacement", "OldMeterImagesAndVideo"));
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

        public string Add(ModemReplacement installationDetails, string installationStatus, string replacementStatus, int? officeHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO ModemInstallation(ConsumNo, ModemNumber, Type, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, 
                                ModemSerialNo, ModemMake, ModemCondition, ModemCableType, Latitude, Longitude, NwDvcCode, OfclHrchy, 
                                CreatedDate, CreatedBy) 
                                VALUES(@ConsumNo, @ModemNumber, @Type, @InstlType, @InstlDate, @InstledBy, @InstlAdds, @InstlRmk, 
                                @ModemSerialNo, @ModemMake, @ModemCondition, @ModemCableType, @Latitude, @Longitude, @NwDvcCode, @OfclHrchy, 
                                @CreatedDate, @CreatedBy) ";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", installationDetails.ConsumerNumber);
            parameters.Add("@ModemNumber", installationDetails.ModemNumber);
            parameters.Add("@Type", installationDetails.InstallationType);
            parameters.Add("@InstlType", installationDetails.InstallationType);
            parameters.Add<DateTime>("@InstlDate", installationDetails.InstallationDate);
            parameters.Add("@InstledBy", installationDetails.InstalledBy);
            parameters.Add("@InstlAdds", installationDetails.InstallationAddress);
            parameters.Add("@InstlRmk", installationDetails.InstallationRemark);
            parameters.Add("@ModemSerialNo", installationDetails.ModemSerialNumber);
            parameters.Add("@ModemMake", installationDetails.ModemMake);
            parameters.Add("@ModemCondition", installationDetails.ModemCondition);
            parameters.Add("@ModemCableType", installationDetails.ModemCableType);
            parameters.Add<Decimal>("@Latitude", installationDetails.Latitude);
            parameters.Add<Decimal>("@Longitude", installationDetails.Longitude);
            parameters.Add("@NwDvcCode", installationDetails.NetworkDeviceCode);
            parameters.Add<int>("@OfclHrchy", officeHierarchyId);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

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

        public void PostInstallationOpration(ModemReplacement installationDetails, string installationStatus, string replacementStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO modemstatus (ModemNumber, ModemStatus, Rmks, CreatedDate, CreatedBy, Type) 
                        VALUES (@ModemNumber, @ModemStatus, @ModemStatus, @CreatedDate, @CreatedBy, @Type);
                        UPDATE Modem SET ModemStatus = @ModemStatus, Rmks = @ModemStatus WHERE ModemNumber = @ModemNumber;
                        UPDATE AllocatedModems Set CmpnyName = 'Utility', WrkType = (SELECT WrkType FROM Vendor Where CmpnyName = 'Utility'),
                        AllocateDate = @CreatedDate WHERE ModemNumber = @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", installationDetails.ModemNumber);
            parameters.Add("@ModemStatus", installationStatus);
            parameters.Add("@Type", installationDetails.Type);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            if (installationDetails.IsOldModemDetails)
            {
                AddOldModemDetails(installationDetails, replacementStatus, tenantID, userID);
            }

            AddModemSeals(installationDetails.ModemNumber, installationDetails.ModemSealNumbers, "Installation", installationDetails.InstallationDate);
            AddModemImages(installationDetails.ModemNumber, installationDetails.ModemImages, "Installation", installationDetails.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", installationDetails.ModemVideo);
            AddModemImages(installationDetails.ModemNumber, video, "Installation", installationDetails.InstallationDate);
            AddMeterReadings(installationDetails.ModemNumber, installationDetails.OldMeterReadings, "Installation", installationDetails.InstallationDate);
        }

        private void AddOldModemDetails(ModemReplacement modemInstallation, string replacementStatus, int tenantID, int userID)
        {
            if (modemInstallation.IsOldMeterDetails && !string.IsNullOrEmpty(modemInstallation.OldMeterNumber))
            {
                int identity = -1;

                string query = @"INSERT INTO OldModemDetails (Consumno, OldMtrNo, Type, InstlType, Latitude, Longitude, NwDvcCode, OfclHrchy, InstlDate, InstledBy, InstlAdds, InstlRmk, 
                                 NewModemNumber, ModemSerialNo, ModemMake, ModemCondition, ModemCableType, NewModemInstlDate, RFC, 
                                 OldModemNumber, OldModemMake, OldModemCondition, OldModemCableType, ReplcDate, Remark, CreatedDate, CreatedBy)
                                 SELECT Consumno, OldMtrNo, Type, InstlType, Latitude, Longitude, NwDvcCode, OfclHrchy, InstlDate, InstledBy, InstlAdds, InstlRmk, 
                                 @NewModemNumber, @ModemSerialNo, @ModemMake, @ModemCondition, @ModemCableType, @NewModemInstlDate, @RFC,
                                 NewModemNumber, ModemSerialNo, ModemCondition, ModemCableType, @ReplcDate, Remark, @CreatedDate, @CreatedBy 
                                 FROM OldModemDetails WHERE newModemNUmber = @OldModemNUmber;
                                 DELETE FROM ModemInstallation WHERE modemnumber = @OldModemNumber ";

                ParameterCollection parameters = new ParameterCollection();
                parameters.Add("@OldModemNumber", modemInstallation.OldModemNumber);
                parameters.Add("@NewModemNumber", modemInstallation.ModemNumber);
                parameters.Add("@ModemSerialNo", modemInstallation.ModemSerialNumber);
                parameters.Add("@ModemMake", modemInstallation.ModemMake);
                parameters.Add("@ModemCondition", modemInstallation.ModemCondition);
                parameters.Add("@ModemCableType", modemInstallation.ModemCableType);
                parameters.Add<DateTime>("@NewModemInstlDate", modemInstallation.InstallationDate);
                parameters.Add("@RFC", modemInstallation.ReasonForChange);
                parameters.Add("@ReplcDate", modemInstallation.InstallationDate);                
                parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
                parameters.Add<int>("@CreatedBy", userID);

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(query, parameters, true));
                }

                if (identity > 0)
                {
                    PostOldModemOpration(modemInstallation, replacementStatus, tenantID, userID);
                }
            }
        }

        public void PostOldModemOpration(ModemReplacement modemInstallation, string replacementStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO ModemStatus(ModemNumber, ModemStatus, Rmks, CreatedDate, CreatedBy, Type) 
                                Values (@ModemNumber, @ModemStatus, @ModemStatus, @CreatedDate, @CreatedBy, @type);
                                UPDATE Modem SET ModemStatus = @ModemStatus, rmks = @ModemStatus WHERE ModemNumber = @modemnumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@modemnumber", modemInstallation.OldModemNumber);
            parameters.Add("@MtrNo", modemInstallation.OldMeterNumber);
            parameters.Add("@ModemStatus", replacementStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);
            parameters.Add("@Type", modemInstallation.Type);

            

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            AddModemSeals(modemInstallation.ModemNumber, modemInstallation.OldModemSealNumbers, "Replacement", modemInstallation.InstallationDate);
            AddModemImages(modemInstallation.OldMeterNumber, modemInstallation.OldMeterImages, "Replacement", modemInstallation.InstallationDate);
            AddMeterReadings(modemInstallation.OldMeterNumber, modemInstallation.OldMeterReadings, "Replacement", modemInstallation.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", modemInstallation.OldMeterVideo);
            AddModemImages(modemInstallation.OldMeterNumber, video, "Replacement", modemInstallation.InstallationDate);
        }

        private void AddMeterReadings(string meterNumber, List<OldMeterReading> meterReadings, string eventType, DateTime? eventDate)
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

        private void AddModemSeals(string modemnumber, List<ModemSealDetails> modemSeals, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO modemsealdetails (modemnumber, type, Sealtype, SealName, SealValue, Event, EventDate, CreatedDate) 
                                VALUES(@modemnumber,'MODEM', @Sealtype, @SealName, @SealValue, @Event, @EventDate, @CreatedDate)";

            if (modemSeals != null)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var modemseals in modemSeals)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@modemnumber", modemnumber);
                      
                        parameters.Add("@SealType", modemseals.SealType);
                        parameters.Add("@SealName", modemseals.SealName);
                        parameters.Add("@SealValue", modemseals.SealValue);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }

        private void AddModemImages(string meterNumber, Dictionary<string, UploadedFile> uploadedImages, string eventType, DateTime? eventDate)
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

        private DataTable GetModemSealsDetail(string meterNumber, DateTime eventDate, string eventType, string table)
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

        private DataTable GetModemReading(string meterNumber, DateTime eventDate, string eventType, string table)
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

        private DataTable GetModemImagesAndVideo(string meterNumber, DateTime eventDate, string eventType, string table)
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
    }
}



