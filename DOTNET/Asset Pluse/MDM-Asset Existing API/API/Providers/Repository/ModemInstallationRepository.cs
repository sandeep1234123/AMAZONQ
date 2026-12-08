using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;


namespace Providers.Repository
{
    public class ModemInstallationRepository : BaseApplicationRepository, IModemInstallationRepository
    {
        public ModemInstallationRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }
        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT mi.ConsumNo, mi.ModemNumber, mi.Type, mi.InstlDate, mi.ModemCondition,mi.ModemMake,mi.ModemCableType,omd.OldMtrNo as OldMtrNo,omd.rfc ,mi.InstlRmk";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM ModemInstallation mi INNER JOIN Modem ON Modem.ModemNumber = mi.ModemNumber LEFT JOIN OldModemDetails omd ON mi.ModemNumber = omd.NewModemNumber AND Cast(mi.InstlDate as DATE) = Cast(omd.NewModemInstlDate as date)";

            string whereClause = " Modem.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" mi.InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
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

                    whereClause += $" mi.ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("modemNumber", out string modemNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" mi.modemNumber {DataLibraryHelper.CaseInsensitiveLike()} @modemNumber";
                    parameters.Add("@modemNumber", $"%{modemNumber}%");
                }
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "mi.InstlDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dataTable.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dataTable.Columns["Type"].ColumnName = "Type";
                dataTable.Columns["InstlDate"].ColumnName = "InstallationDate";
                dataTable.Columns["ModemCondition"].ColumnName = "ModemCondition";
                dataTable.Columns["ModemMake"].ColumnName = "ModemMake";
                dataTable.Columns["ModemCableType"].ColumnName = "ModemCableType";
                dataTable.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dataTable.Columns["RFC"].ColumnName = "ReasonForchange";
                dataTable.Columns["InstlRmk"].ColumnName = "InstallationRemark";
            }

            return dataTable;
        }
        public DataSet Get(string ModemNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            string query = @"SELECT mi.Consumno, mi.ModemNumber,mi.InstlType, mi.InstlDate, mi.InstledBy, mi.InstlAdds, mi.InstlRmk,mi.CreatedDate, mi.modemserialno,
                     omd.OldMtrNo,omd.RFC,omd.Remark, mi.Latitude, mi.Longitude, mi.NwDvcCode,mi.ModemMake,mi.ModemCondition,mi.ModemCableType,mi.Type,
                     LEFT(COALESCE(NULLIF(l1_Name, '') || '/', '') || COALESCE(NULLIF(l2_Name, '') || '/', '') || COALESCE(NULLIF(l3_Name, '') || '/', '') ||COALESCE(NULLIF(l4_Name, '') || '/', '') || COALESCE(NULLIF(l5_Name, '') || '/', '') || COALESCE(NULLIF(l6_Name, '') || '/', '') || COALESCE(NULLIF(l7_Name, '') || '/', '') ||COALESCE(NULLIF(l8_Name, ''), ''),-1 )  AS OfficeHierarchy                            
                     FROM Modeminstallation AS mi Inner Join Modem ON Modem.ModemNumber = mi.ModemNumber 
                     LEFT JOIN OldModemDetails AS omd ON omd.NewModemNumber = mi.ModemNumber AND Cast(mi.InstlDate as DATE) = Cast(omd.NewModemInstlDate as DATE)
                     LEFT JOIN Hierarchy ON Hierarchy.Id = mi.OfclHrchy 
                     WHERE mi.ModemNumber = @ModemNumber";


            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", ModemNumber);

            DataTable dtInstallation = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtInstallation?.Rows.Count > 0)
            {

                dtInstallation.TableName = "ModemInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dtInstallation.Columns["Type"].ColumnName = "Type";
                dtInstallation.Columns["ModemMake"].ColumnName = "ModemMake";
                dtInstallation.Columns["ModemCondition"].ColumnName = "ModemCondition";
                dtInstallation.Columns["ModemCableType"].ColumnName = "ModemCableType";
                dtInstallation.Columns["InstlType"].ColumnName = "InstallationType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstledBy"].ColumnName = "InstalledBy";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["InstlRmk"].ColumnName = "InstallationRemark";
                dtInstallation.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dtInstallation.Columns["OldMtrNo"].ColumnName = "OldMeterNumber";
                dtInstallation.Columns["Remark"].ColumnName = "OldMeterRemark";
                dtInstallation.Columns["RFC"].ColumnName = "ReasonForChange";
                dtInstallation.Columns["Latitude"].ColumnName = "Latitude";
                dtInstallation.Columns["Longitude"].ColumnName = "Longitude";
                dtInstallation.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtInstallation.Columns["modemserialno"].ColumnName = "ModemSerialNumber";

                //dtInstallation.Columns["Pole"].ColumnName = "Pole";
                dtInstallation.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";
                dataset.Tables.Add(dtInstallation);
                dataset.Tables.Add(GetModemSealsDetail(ModemNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(ModemNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                dataset.Tables.Add(GetModemImagesAndVideo(ModemNumber, dtInstallation.Rows[0].ReadString("Type"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));

                if (!string.IsNullOrEmpty(dtInstallation.Rows[0].ReadString("OldMeterNumber")))
                {
                    dataset.Tables.Add(GetModemSealsDetail(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterSealsDetail"));
                    dataset.Tables.Add(GetMeterReading(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterReadings"));
                    dataset.Tables.Add(GetModemImagesAndVideo(dtInstallation.Rows[0].ReadString("OldMeterNumber"), dtInstallation.Rows[0].ReadString("Type"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Replacement", "OldMeterImagesAndVideo"));
                }
            }

            return dataset;
        }
        public DataSet GetInstallatedModemDetails(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();
            //---change in NOP
            string query = @"SELECT mi.ConsumNo, mi.ModemNumber, mi.Type, mi.ModemCondition, mi.ModemMake, mi.ModemCableType, mi.InstlType, mi.InstlDate, mi.InstledBy, mi.InstlAdds, mi.InstlRmk, mi.CreatedDate, mi.Latitude, mi.Longitude, mi.NwDvcCode, 
                      LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') 
                      || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') 
                      || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') 
                      || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy  
                      FROM Modeminstallation AS mi Inner Join Modem ON Modem.ModemNumber = mi.ModemNumber 
                      LEFT JOIN Hierarchy ON Hierarchy.Id = mi.OfclHrchy WHERE mi.ModemNumber = @modemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@modemNumber", modemNumber);

            DataTable dtInstallation = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtInstallation?.Rows.Count > 0)
            {

                dtInstallation.TableName = "ModemInstallation";


                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dtInstallation.Columns["Type"].ColumnName = "Type";
                dtInstallation.Columns["ModemCondition"].ColumnName = "ModemCondition";
                dtInstallation.Columns["ModemMake"].ColumnName = "ModemMake";
                dtInstallation.Columns["ModemCableType"].ColumnName = "ModemCableType";
                dtInstallation.Columns["InstlType"].ColumnName = "InstallationType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstledBy"].ColumnName = "InstalledBy";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["InstlRmk"].ColumnName = "InstallationRemark";
                dtInstallation.Columns["CreatedDate"].ColumnName = "CreatedDate";
                dtInstallation.Columns["Latitude"].ColumnName = "Latitude";
                dtInstallation.Columns["Longitude"].ColumnName = "Longitude";
                dtInstallation.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dtInstallation.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";
                dataset.Tables.Add(dtInstallation);
                dataset.Tables.Add(GetModemSealsDetail(modemNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(modemNumber, dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                dataset.Tables.Add(GetModemImagesAndVideo(modemNumber, dtInstallation.Rows[0].ReadString("Type"), dtInstallation.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));
            }

            return dataset;
        }
        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            ParameterCollection parameters = new ParameterCollection();

            string query = $@"SELECT DISTINCT ConsumNo, MI.ModemNumber FROM Modeminstallation MI INNER JOIN Modem ON Modem.ModemNumber = MI.ModemNumber ";

            string whereClause = " Modem.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("installationDateFrom"))
                {
                    DateTime installationDateFrom = Convert.ToDateTime(rangeRequest.Filters["installationDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" InstlDate >= @StartDate";
                    parameters.Add("@StartDate", installationDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("installationDateTo"))
                {
                    DateTime installationDateTo = Convert.ToDateTime(rangeRequest.Filters["installationDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" InstlDate <= @EndDate";
                    parameters.Add("@EndDate", installationDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0)
            {
                if (rangeRequest.Search.TryGetValue("ConsumerNumber", out string consumerNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("ModemNumber", out string ModemNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" MI.ModemNumber {DataLibraryHelper.CaseInsensitiveLike()} @ModemNumber";
                    parameters.Add("@ModemNumber", $"%{ModemNumber}%");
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
                dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dataTable.Columns["ModemNumber"].ColumnName = "ModemNumber";
            }

            return dataTable;
        }
        public DataTable SelectConsumer(string consumerNumber)
        {
            string query = $@"SELECT KNo FROM Consumer WHERE KNo {DataLibraryHelper.CaseInsensitiveLike()} @KNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@KNo", $"%{consumerNumber}%");

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["KNo"].ColumnName = "consumerNumber";
            }

            return dataTable;
        }
        public DataTable GetInstallatedModemByConsumerNumber(string consumerNumber)
        {
            DataTable dtInstallation = null;
            string query = @"SELECT mi.ConsumNo, mi.MtrNo, mi.InstlType,mi.nop as NatureOfPremises,Meter.Phase, Meter.CTWC, mi.InstlDate, mi.InstlAdds, mi.SnctndLoad,
                            (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = 
                            Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1 ) AS InitialReadingkWh,
                            'kWh' as ReadingType, mi.IsPrePaid, mi.RechgAmt FROM Meterinstallation 
                            AS mi Inner Join Meter ON Meter.MtrNo = mi.MtrNo WHERE mi.ConsumNo = @ConsumNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", consumerNumber);


            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dtInstallation?.Rows.Count > 0)
            {//---change in NOP --default
                dtInstallation.TableName = "MeterInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["MtrNo"].ColumnName = "MeterNumber";
                dtInstallation.Columns["Phase"].ColumnName = "Phase";
                dtInstallation.Columns["CTWC"].ColumnName = "CTWC";
                dtInstallation.Columns["InstlType"].ColumnName = "ConnectionType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
                dtInstallation.Columns["SnctndLoad"].ColumnName = "SanctionLoad";
                dtInstallation.Columns["InitialReadingkWh"].ColumnName = "InitialReadingkWh";
                dtInstallation.Columns["ReadingType"].ColumnName = "ReadingType";
                dtInstallation.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dtInstallation.Columns["RechgAmt"].ColumnName = "Recharges";
                //---change in NOP
                dtInstallation.Columns["NatureOfPremises"].ColumnName = "NatureOfPremises";
            }

            return dtInstallation;
        }
        public DataTable GetInstallatedModem(List<string> modemNumbers)
        {
            DataTable dtInstallation = null;
            string query = @$"SELECT mi.ConsumNo, mi.ModemNumber, mi.Type, mi.InstlType, 
                              Modem.CommsMode, mi.InstlDate, mi.InstlAdds, 
                              mi.ModemMake, mi.ModemCondition, mi.ModemCableType FROM Modeminstallation 
                              AS mi Inner Join Modem ON Modem.ModemNumber = mi.ModemNumber 
                              WHERE mi.ModemNumber in  ({string.Join(",", modemNumbers.Select(x => $"'{x}'"))})";

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dtInstallation = dataLibrary.SQLGetDataTable(query, null);
            }

            if (dtInstallation?.Rows.Count > 0)
            {//---change in NOP--default
                dtInstallation.TableName = "ModemInstallation";
                dtInstallation.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dtInstallation.Columns["ModemNumber"].ColumnName = "ModemNumber";
                dtInstallation.Columns["Type"].ColumnName = "Type";
                dtInstallation.Columns["InstlType"].ColumnName = "InstlType";
                dtInstallation.Columns["ModemMake"].ColumnName = "ModemMake";
                dtInstallation.Columns["ModemCondition"].ColumnName = "ModemCondition";
                dtInstallation.Columns["ModemCableType"].ColumnName = "ModemCableType";
                dtInstallation.Columns["InstlDate"].ColumnName = "InstallationDate";
                dtInstallation.Columns["InstlAdds"].ColumnName = "InstallationAddress";
            }

            return dtInstallation;
        }
        public string Add(ModemInstallation installationDetails, string updateStatus, int? officeHierarchyId, int tenantID, int userID)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO ModemInstallation(ConsumNo, ModemNumber, Type, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, 
                                ModemSerialNo, ModemMake, ModemCondition, ModemCableType, Latitude, Longitude, NwDvcCode, OfclHrchy, 
                                CreatedDate, CreatedBy) 
                                VALUES(@ConsumNo, @ModemNumber, @Type, @InstlType, @InstlDate, @InstledBy, @InstlAdds, @InstlRmk, 
                                @ModemSerialNo, @ModemMake, @ModemCondition, @ModemCableType, @Latitude, @Longitude, @NwDvcCode, @OfclHrchy, 
                                @CreatedDate, @CreatedBy)";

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
                PostInstallationOpration(installationDetails, updateStatus, tenantID, userID);
            }

            return identity.ToString();
        }
        

        public bool Update(ModemInstallation installationDetails, int tenantID, int userID)
        {
            bool result = true;

            string sqlQuery = @"UPDATE ModemInstallation SET InstledBy = @InstledBy, InstlAdds = @InstlAdds, InstlRmk = @InstlRmk,ModemMake = @ModemMake, ModemCondition = @ModemCondition,
                                ModemCableType = @ModemCableType, Type=@Type, Latitude = @Latitude, Longitude = @Longitude, NwDvcCode = @NwDvcCode, OfclHrchy = @OfclHrchy
                                WHERE ConsumNo = @ConsumNo AND ModemNumber = @ModemNumber AND Cast(InstlDate as DATE) = Cast(@InstlDate as DATE);  
                                                                
                                DELETE FROM MeterReading WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@InstlDate as DATE);
                                DELETE FROM ModemSealDetails WHERE ModemNumber = @ModemNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@InstlDate as DATE);
                                DELETE FROM MeterImage WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@InstlDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@ConsumNo", installationDetails.ConsumerNumber);
            parameters.Add("@ModemNumber", installationDetails.ModemNumber);
            parameters.Add("@InstledBy", installationDetails.InstalledBy);
            parameters.Add("@InstlAdds", installationDetails.InstallationAddress);
            parameters.Add("@InstlRmk", installationDetails.InstallationRemark);
            parameters.Add("@ModemMake", installationDetails.ModemMake);
            parameters.Add("@ModemCondition", installationDetails.ModemCondition);
            parameters.Add("@ModemCableType", installationDetails.ModemCableType);
            parameters.Add<Decimal>("@Latitude", installationDetails.Latitude);
            parameters.Add<Decimal>("@Longitude", installationDetails.Longitude);
            parameters.Add("@NwDvcCode", installationDetails.NetworkDeviceCode);
            parameters.Add<int>("@OfclHrchy", 1);
            parameters.Add<DateTime>("@InstlDate", installationDetails.InstallationDate);
            parameters.Add("@Event", "Installation");


            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                result = Convert.ToBoolean(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            if (result)
            {
                AddModemSeals(installationDetails.ModemNumber, installationDetails.ModemSealNumbers, installationDetails.Type, "Installation", installationDetails.InstallationDate);
                AddModemImages(installationDetails.ModemNumber, installationDetails.Type, installationDetails.ModemImages, "Installation", installationDetails.InstallationDate);
                Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                video.Add("Video", installationDetails.ModemVideo);
                AddModemImages(installationDetails.ModemNumber, installationDetails.Type, video, "Installation", installationDetails.InstallationDate);
                AddMeterReadings(installationDetails.ModemNumber, installationDetails.OldMeterReadings, "Installation", installationDetails.InstallationDate);

                if (installationDetails.IsOldMeterDetails && !string.IsNullOrEmpty(installationDetails.OldMeterNumber))
                {
                    UpdateOldModemDetails(installationDetails, userID);
                }
            }

            return result;
        }

        public void PostInstallationOpration(ModemInstallation installationDetails, string updateStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO modemstatus (ModemNumber, ModemStatus, Rmks, CreatedDate, CreatedBy, Type) 
                        VALUES (@ModemNumber, @ModemStatus, @ModemStatus, @CreatedDate, @CreatedBy, @Type);
                        UPDATE Modem SET ModemStatus = @ModemStatus, Rmks = @ModemStatus WHERE ModemNumber = @ModemNumber;
                        UPDATE AllocatedModems Set CmpnyName = 'Utility', WrkType = (SELECT WrkType FROM Vendor Where CmpnyName = 'Utility'),
                        AllocateDate = @CreatedDate WHERE ModemNumber = @ModemNumber";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", installationDetails.ModemNumber);
            parameters.Add("@ModemStatus", updateStatus);
            parameters.Add("@Type", installationDetails.Type);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            AddModemSeals(installationDetails.ModemNumber, installationDetails.ModemSealNumbers, installationDetails.Type, "Installation", installationDetails.InstallationDate);
            AddModemImages(installationDetails.ModemNumber, installationDetails.Type, installationDetails.ModemImages, "Installation", installationDetails.InstallationDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", installationDetails.ModemVideo);
            AddModemImages(installationDetails.ModemNumber, installationDetails.Type, video, "Installation", installationDetails.InstallationDate);
            AddMeterReadings(installationDetails.ModemNumber, installationDetails.OldMeterReadings, "Installation", installationDetails.InstallationDate);

            if (installationDetails.IsOldMeterDetails && !string.IsNullOrEmpty(installationDetails.OldMeterNumber))
            {
                AddOldMeterDetails(installationDetails, userID);
            }
        }

        private void AddOldMeterDetails(ModemInstallation modemInstallation, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO OldModemDetails (ConsumNo, OldMtrNo, Type, ModemMake, ModemCondition, ModemCableType, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, ReplcDate, RFC, Remark,oldMeterPF, NewModemNumber, NewModemInstlDate, CreatedDate, CreatedBy)
                         VALUES(@ConsumNo, @OldMtrNo, @Type, @ModemMake, @ModemCondition, @ModemCableType, @InstlType, @NewModemInstlDate, @InstledBy, @InstlAdds, @InstlRmk, @NewModemInstlDate, @RFC, @Remark,@oldMeterPF, @NewModemNumber, @NewModemInstlDate, @CreatedDate, @CreatedBy)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", modemInstallation.ConsumerNumber);
            parameters.Add("@OldMtrNo", modemInstallation.OldMeterNumber);
            parameters.Add("@Type", modemInstallation.Type);
            parameters.Add("@ModemMake", modemInstallation.ModemMake);
            parameters.Add("@ModemCondition", modemInstallation.ModemCondition);
            parameters.Add("@InstlType", modemInstallation.InstallationType);
            parameters.Add("@ModemCableType", modemInstallation.ModemCableType);
            parameters.Add("@InstledBy", modemInstallation.InstalledBy);
            parameters.Add("@InstlAdds", modemInstallation.InstallationAddress);
            parameters.Add("@InstlRmk", modemInstallation.InstallationRemark);
            parameters.Add("@NewModemNumber", modemInstallation.ModemNumber);
            parameters.Add("@RFC", modemInstallation.ReasonForChange);
            parameters.Add<Decimal>("@oldMeterPF", modemInstallation.OldMeterPF);
            parameters.Add("@Remark", modemInstallation.OldMeterRemarks);
            parameters.Add<DateTime>("@NewModemInstlDate", modemInstallation.InstallationDate);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            if (identity > 0)
            {
                AddModemSeals(modemInstallation.OldMeterNumber, modemInstallation.ModemSealNumbers, modemInstallation.Type, "Replacement", modemInstallation.InstallationDate);
                AddModemImages(modemInstallation.OldMeterNumber, modemInstallation.Type, modemInstallation.OldMeterImages, "Replacement", modemInstallation.InstallationDate);
                AddMeterReadings(modemInstallation.OldMeterNumber, modemInstallation.OldMeterReadings, "Replacement", modemInstallation.InstallationDate);
                Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                video.Add("Video", modemInstallation.OldMeterVideo);
                AddModemImages(modemInstallation.OldMeterNumber, modemInstallation.Type, video, "Replacement", modemInstallation.InstallationDate);
            }
        }

        private void UpdateOldModemDetails(ModemInstallation modemInstallation, int userID)
        {
            int identity = -1;

            string sqlQuery = @"UPDATE OldModemDetails SET ModemMake = @ModemMake, ModemCondition = @ModemCondition,
                                ModemCableType=@ModemCableType,RFC = @RFC, Remark = @Remark 
                                WHERE OldMtrNo = @OldMtrNo AND ConsumNo = @ConsumNo AND NewModemNumber = 
                                @NewModemNumber AND NewModemInstlDate = @NewModemInstlDate;

                                DELETE FROM MeterReading WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@NewMtrInstlDate as DATE);
                                DELETE FROM ModemSealDetails WHERE ModemNumber = @ModemNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@NewModemInstlDate as DATE);
                                DELETE FROM MeterImage WHERE MtrNo = @MtrNo AND Event = @Event AND Cast(EventDate as DATE) = Cast(@NewModemInstlDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ConsumNo", modemInstallation.ConsumerNumber);
            parameters.Add("@OldMtrNo", modemInstallation.OldMeterNumber);
            parameters.Add("@Type", "MODEM");
            parameters.Add("@ModemMake", modemInstallation.ModemMake);
            parameters.Add("@ModemCondition", modemInstallation.ModemCondition);
            parameters.Add("@ModemCableType", modemInstallation.ModemCableType);
            parameters.Add("@NewModemNumber", modemInstallation.ModemNumber);
            parameters.Add("@RFC", modemInstallation.ReasonForChange);
            parameters.Add("@Remark", modemInstallation.OldMeterRemarks);
            parameters.Add<DateTime>("@NewModemInstlDate", modemInstallation.InstallationDate);
            parameters.Add("@Event", "Replacement");

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false));
            }

            if (identity > 0)
            {
                AddModemSeals(modemInstallation.OldMeterNumber, modemInstallation.ModemSealNumbers, modemInstallation.Type, "Replacement", modemInstallation.InstallationDate);
                AddModemImages(modemInstallation.OldMeterNumber, modemInstallation.Type, modemInstallation.OldMeterImages, "Replacement", modemInstallation.InstallationDate);
                AddMeterReadings(modemInstallation.OldMeterNumber, modemInstallation.OldMeterReadings, "Replacement", modemInstallation.InstallationDate);
                Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
                video.Add("Video", modemInstallation.OldMeterVideo);
                AddModemImages(modemInstallation.OldMeterNumber, modemInstallation.Type, video, "Replacement", modemInstallation.InstallationDate);
            }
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

        private void AddModemSeals(string modemNumber ,List<ModemSealDetails> modemSeals, string type, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO ModemSealDetails (ModemNumber, Type, Sealtype, SealName, SealValue, Event, EventDate, CreatedDate) 
                                VALUES(@ModemNumber, @Type, @Sealtype, @SealName, @SealValue, @Event, @EventDate, @CreatedDate)";

            if (modemSeals != null)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var modemseals in modemSeals)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@ModemNumber", modemNumber);
                        parameters.Add("@Type", type);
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

        private void AddModemImages(string meterNumber, string type, Dictionary<string, UploadedFile> uploadedImages, string eventType, DateTime? eventDate)
        {
            string sqlQuery = @"INSERT INTO MeterImage(MtrNo, Type, MtrImg, ImgType, Event, EventDate, CreatedDate) VALUES(@MtrNo, @Type, @MtrImg, @ImgType, @Event, @EventDate, @CreatedDate)";

            if (uploadedImages != null && uploadedImages.Count > 0)
            {
                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var images in uploadedImages)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@Type", type);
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

        private DataTable GetModemSealsDetail(string modemNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealType, SealName, SealValue FROM ModemSealDetails WHERE SealValue is not null AND ModemNumber = @ModemNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@ModemNumber", modemNumber);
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

            string query = @"SELECT ReadingType, ReadingValue FROM MeterReading WHERE ReadingValue is not null AND MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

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

        private DataTable GetModemImagesAndVideo(string meterNumber,string type, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT MtrImg, ImgType, FilePath FROM MeterImage INNER JOIN File ON File.FileName = MtrImg  WHERE MtrImg is not null AND Type=@Type AND 
                             MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE) AND (File.FileType = @Image OR File.FileType = @Video)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MeterNumber", meterNumber);
            parameters.Add("@Event", eventType);
            parameters.Add("@Type", type);
            parameters.Add<DateTime>("@EventDate", eventDate);

            if (eventType == "Installation")
            {
                parameters.Add("@Image", "installationmeterimage");
                parameters.Add("@Video", "installationmetervideo");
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



