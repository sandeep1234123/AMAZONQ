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
    public class MoveOutRepository : BaseApplicationRepository, IMoveOutRepository
    {
        private readonly ICommonRepository _commonRepository;

        public MoveOutRepository(AssetStoreContext assetStoreContext, ICommonRepository commonRepository) : base(assetStoreContext)
        {
            _commonRepository=commonRepository;
        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            var result = _commonRepository.GetOffAndNetworkHierarchyOfUser();

            List<int> officeHierarchyIds = result.hierarchyIds;
            string networkHierarchy = result.networkHierarchy;

            string selectQueryForList = @"SELECT MMO.ConsumNo, MMO.MtrNo, MMO.MoveOutDate, MMO.IsPrePaid,
                                         (SELECT ReadingValue FROM MeterReading WHERE MtrNo = MMO.MtrNo AND Event = 'MoveOut' AND Cast(EventDate as DATE) = Cast(MMO.MoveOutDate as DATE) AND ReadingType = 'readingkWh') AS LastRdngKWH,
                                         (SELECT ReadingValue FROM MeterReading WHERE MtrNo = MMO.MtrNo AND Event = 'MoveOut' AND Cast(EventDate as DATE) = Cast(MMO.MoveOutDate as DATE) AND ReadingType = 'readingkVAh') AS LastRdngKVAH, 
                                         SnctndLoad, RFM, MoveOutRmk";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM MeterMoveOut AS MMO INNER JOIN Meter ON Meter.MtrNo = MMO.MtrNo ";

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("moveOutDateFrom"))
                {
                    DateTime moveOutDateFrom = Convert.ToDateTime(rangeRequest.Filters["moveOutDateFrom"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" MMO.MoveOutDate >= @StartDate";
                    parameters.Add("@StartDate", moveOutDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("moveOutDateTo"))
                {
                    DateTime moveOutDateTo = Convert.ToDateTime(rangeRequest.Filters["moveOutDateTo"]);

                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += @$" MMO.MoveOutDate <= @EndDate";
                    parameters.Add("@EndDate", moveOutDateTo);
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

                    whereClause += $" MMO.ConsumNo {DataLibraryHelper.CaseInsensitiveLike()} @ConsumNo";
                    parameters.Add("@ConsumNo", $"%{consumerNumber}%");
                }

                if (rangeRequest.Search.TryGetValue("meterNumber", out string meterNumber))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    whereClause += $" MMO.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
                    parameters.Add("@MtrNo", $"%{meterNumber}%");
                }
            }

            if (officeHierarchyIds != null && officeHierarchyIds.Count > 0)
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += " mi.ofclhrchy = ANY (@officeHierarchyIds)";
                parameters.Add("@officeHierarchyIds", officeHierarchyIds);
            }

            if (!string.IsNullOrEmpty(networkHierarchy))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                    whereClause += " AND ";

                whereClause += $" mi.nwdvccode {DataLibraryHelper.CaseInsensitiveLike()} @networkHierarchy";
                parameters.Add("@networkHierarchy", $"%{networkHierarchy}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                query = PaginationQuery(query, "MMO.CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.Columns["ConsumNo"].ColumnName = "ConsumerNumber";
                dataTable.Columns["MtrNo"].ColumnName = "MeterNumber";
                dataTable.Columns["MoveOutDate"].ColumnName = "MoveOutDate";
                dataTable.Columns["IsPrePaid"].ColumnName = "IsPrePaid";
                dataTable.Columns["LastRdngKWH"].ColumnName = "LastRdngKWH";
                dataTable.Columns["LastRdngKVAH"].ColumnName = "LastRdngKVAH";
                dataTable.Columns["SnctndLoad"].ColumnName = "SanctionedLoad";
                dataTable.Columns["RFM"]!.ColumnName = "ReasonForMoveOut";
                dataTable.Columns["MoveOutRmk"].ColumnName = "MoveOutRmk";
            }

            return dataTable;
        }

        public DataSet Get(string meterNumber, string consumerNumber, DateTime? moveOutDate, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            DataSet dataset = new DataSet();

            string moveOutQuery = @"SELECT ConsumNo, MeterMoveOut.MtrNo, Meter.Phase, Meter.CTWC, InstlType, nop as NatureOfPremises, InstlDate, InstledBy, InstlAdds, InstlRmk, 
                                    SnctndLoad, trffctgry, IsPrePaid, RechgAmt, LastRdngDate, RFM, MoveOutBy, MoveOutRmk, MoveOutDate, MeterMoveOut.CreatedDate, MeterMoveOut.Latitude, MeterMoveOut.Longitude, MeterMoveOut.NwDvcCode, 
                                    LEFT(COALESCE(NULLIF(l1, '') || '/', '') || COALESCE(NULLIF(l2, '') || '/', '') || COALESCE(NULLIF(l3, '') || '/', '') || COALESCE(NULLIF(l4, '') || '/', '') || COALESCE(NULLIF(l5, '') || '/', '') || COALESCE(NULLIF(l6, '') || '/', '') || COALESCE(NULLIF(l7, '') || '/', '') || COALESCE(NULLIF(l8, ''), ''),-1 )  AS OfficeHierarchy                                                       
                                    FROM MeterMoveOut Inner Join Meter ON Meter.MtrNo = MeterMoveOut.MtrNo 
                                    LEFT JOIN Hierarchy ON Hierarchy.Id = MeterMoveOut.OfclHrchy WHERE MeterMoveOut.Mtrno = @Mtrno";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@Mtrno", meterNumber);

            if (!string.IsNullOrEmpty(consumerNumber))
            {
                moveOutQuery += " AND MeterMoveOut.ConsumNo = @ConsumNo ";
                parameters.Add("@ConsumNo", consumerNumber);
            }

            if (moveOutDate != null)
            {
                moveOutQuery += " AND Cast(MeterMoveOut.moveOutDate as Date) = Cast(@moveOutDate as Date) ";
                parameters.Add("@MoveOutDate", moveOutDate);
            }


            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(moveOutQuery, parameters);
            }

            if (dataTable?.Rows.Count > 0)
            {
                dataTable.Columns["ConsumNo"]!.ColumnName = "ConsumerNumber";
                dataTable.Columns["MtrNo"]!.ColumnName = "MeterNumber";
                dataTable.Columns["Phase"]!.ColumnName = "Phase";
                dataTable.Columns["CTWC"]!.ColumnName = "CTWC";
                dataTable.Columns["InstlType"]!.ColumnName = "InstallationType";
                dataTable.Columns["NatureOfPremises"]!.ColumnName = "NatureOfPremises";
                dataTable.Columns["InstlDate"]!.ColumnName = "InstallationDate";
                dataTable.Columns["InstledBy"]!.ColumnName = "InstalledBy";
                dataTable.Columns["InstlAdds"]!.ColumnName = "InstallationAddress";
                dataTable.Columns["InstlRmk"]!.ColumnName = "InstallationRemark";
                dataTable.Columns["SnctndLoad"]!.ColumnName = "SanctionedLoad";
                dataTable.Columns["trffctgry"]!.ColumnName = "TariffCategory";
                dataTable.Columns["IsPrePaid"]!.ColumnName = "IsPrePaid";
                dataTable.Columns["RechgAmt"]!.ColumnName = "RechargeAmount";
                dataTable.Columns["LastRdngDate"]!.ColumnName = "MoveOutLastReadingDate";
                dataTable.Columns["RFM"]!.ColumnName = "ReasonToMoveOut";
                dataTable.Columns["MoveOutBy"]!.ColumnName = "MoveOutBy";
                dataTable.Columns["MoveOutRmk"]!.ColumnName = "MoveOutRmk";
                dataTable.Columns["MoveOutDate"]!.ColumnName = "MoveOutDate";
                dataTable.Columns["CreatedDate"]!.ColumnName = "CreatedDate";
                dataTable.Columns["Latitude"].ColumnName = "Latitude";
                dataTable.Columns["Longitude"].ColumnName = "Longitude";
                dataTable.Columns["NwDvcCode"].ColumnName = "NetworkDeviceCode";
                dataTable.Columns["OfficeHierarchy"].ColumnName = "OfficeHierarchy";

                dataset.Tables.Add(dataTable);
                dataset.Tables.Add(GetMeterSealsDetail(meterNumber, dataTable.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterSeals"));
                dataset.Tables.Add(GetMeterReading(meterNumber, dataTable.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, dataTable.Rows[0].ReadDateTime("InstallationDate"), "Installation", "InitialMeterImagesAndVideo"));


                dataset.Tables.Add(GetMeterSealsDetail(meterNumber, dataTable.Rows[0].ReadDateTime("MoveOutDate"), "MoveOut", "MoveOutMeterSealsDetail"));
                dataset.Tables.Add(GetMeterReading(meterNumber, dataTable.Rows[0].ReadDateTime("MoveOutDate"), "MoveOut", "MoveOutMeterReadings"));
                dataset.Tables.Add(GetMeterImagesAndVideo(meterNumber, dataTable.Rows[0].ReadDateTime("MoveOutDate"), "MoveOut", "MoveOutMeterImagesAndVideo"));
            }

            return dataset;
        }

        public string GetMoveOutMeterDetails(string meterNumber, DateTime? moveOutDate, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string InstallationType = string.Empty;

            string query = $"SELECT InstlType FROM MeterMoveOut WHERE MeterMoveOut.Mtrno = @Mtrno";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", meterNumber); 
            
            if (moveOutDate != null)
            {
                query += " AND Cast(MeterMoveOut.moveOutDate as Date) = Cast(@moveOutDate as Date) ";
                parameters.Add("@MoveOutDate", moveOutDate);
            }

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                InstallationType = Convert.ToString(dataLibrary.ExecuteScalar(query, parameters));
            }

            return InstallationType;
        }

        public DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = $@"SELECT DISTINCT ConsumNo, MMO.MtrNo FROM MeterMoveOut MMO INNER JOIN Meter ON Meter.MtrNo = MMO.MtrNo ";

            ParameterCollection parameters = new ParameterCollection();

            string whereClause = " Meter.IsActive = true";

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("moveOutDateFrom"))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    DateTime moveOutDateFrom = Convert.ToDateTime(rangeRequest.Filters["moveOutDateFrom"]);
                    whereClause += @$" MoveOutDate >= @StartDate";
                    parameters.Add("@StartDate", moveOutDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("moveOutDateTo"))
                {
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }

                    DateTime moveOutDateTo = Convert.ToDateTime(rangeRequest.Filters["moveOutDateTo"]);
                    whereClause += @$" MoveOutDate <= @EndDate";
                    parameters.Add("@EndDate", moveOutDateTo);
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

                    whereClause += $" MMO.MtrNo {DataLibraryHelper.CaseInsensitiveLike()} @MtrNo";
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

        public string Add(MeterMoveOut moveOutDetails, string updateStatus, int tenantID, int userID)
        {
            int identity = -1;

            string sqlQuery = @"INSERT INTO MeterMoveOut (ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, trffctgry, IsPrePaid, RechgAmt, 
                                Latitude, Longitude, NwDvcCode, OfclHrchy, LastRdngDate, RFM, MoveOutBy, MoveOutRmk, MoveOutDate, CreatedDate, CreatedBy,nop)
                                SELECT ConsumNo, MtrNo, InstlType, InstlDate, InstledBy, InstlAdds, InstlRmk, SnctndLoad, trffctgry, IsPrePaid, RechgAmt, Latitude, Longitude, NwDvcCode, OfclHrchy, 
                                @LastRdngDate, @RFM, @MoveOutBy, @MoveOutRmk, @MoveOutDate, @CreatedDate, @CreatedBy,nop FROM MeterInstallation WHERE MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", moveOutDetails.MeterNumber);
            parameters.Add("@LastRdngDate", moveOutDetails.MoveOutLastReadingDate);
            parameters.Add("@RFM", moveOutDetails.ReasonToMoveOut);
            parameters.Add("@MoveOutBy", moveOutDetails.MoveOutBy);
            parameters.Add("@MoveOutRmk", moveOutDetails.MoveOutRmk);
            parameters.Add<DateTime>("@MoveOutDate", moveOutDetails.MoveOutDate);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            if (identity > 0)
            {
                PostMeterMoveOutOpration(moveOutDetails, updateStatus, tenantID, userID);
            }

            return identity.ToString();
        }

        public void PostMeterMoveOutOpration(MeterMoveOut moveOutDetails, string updateStatus, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO MeterStatus(MtrNo, MtrStatus, Rmks, CreatedDate, CreatedBy) Values(@MtrNo, @MtrStatus, @MtrStatus, @CreatedDate, @CreatedBy);
                                UPDATE Meter SET MtrStatus = @MtrStatus, Rmks = @MtrStatus WHERE mtrno = @mtrno;
                                DELETE FROM MeterInstallation WHERE mtrno = @mtrno";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", moveOutDetails.MeterNumber);
            parameters.Add("@MtrStatus", updateStatus);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);
            parameters.Add<int>("@CreatedBy", userID);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }

            AddMoveOutMeterSeales(moveOutDetails.MeterNumber, moveOutDetails.MoveOutMeterSeales, "MoveOut", moveOutDetails.MoveOutDate);
            AddMoveOutImages(moveOutDetails.MeterNumber, moveOutDetails.MoveOutMeterImages, "MoveOut", moveOutDetails.MoveOutDate);
            Dictionary<string, UploadedFile> video = new Dictionary<string, UploadedFile>();
            video.Add("Video", moveOutDetails.MoveOutMeterVideo);
            AddMoveOutImages(moveOutDetails.MeterNumber, video, "MoveOut", moveOutDetails.MoveOutDate);
            AddMoveOutLastReadingValues(moveOutDetails.MeterNumber, moveOutDetails.MoveOutLastReadings, "MoveOut", moveOutDetails.MoveOutDate);
        }

        private void AddMoveOutMeterSeales(string meterNumber, List<MeterSealDetails> meterSeals, string eventType, DateTime eventDate)
        {
            if (meterSeals != null)
            {
                string sqlQuery = @"INSERT INTO MeterSealDetails (MtrNo, Sealtype, Sealvalue, SealName, Event, EventDate, CreatedDate) 
                                    VALUES(@MtrNo, @Sealtype, @SealValue, @SealName, @Event, @EventDate, @CreatedDate)";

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

        private void AddMoveOutImages(string meterNumber, Dictionary<string, UploadedFile> uploadImages, string eventType, DateTime eventDate)
        {
            if (uploadImages != null && uploadImages.Count > 0)
            {
                string sqlQuery = @"INSERT INTO MeterImage(MtrNo, MtrImg, ImgType, Event, EventDate, CreatedDate) VALUES(@MtrNo, @MtrImg, @ImgType, @Event, @EventDate, @CreatedDate)";

                using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
                {
                    foreach (var images in uploadImages)
                    {
                        ParameterCollection parameters = new ParameterCollection();
                        parameters.Add("@MtrNo", meterNumber);
                        parameters.Add("@ImgType", images.Key);
                        parameters.Add("@MtrImg", images.Value?.FileName);
                        parameters.Add("@Event", eventType);
                        parameters.Add<DateTime>("@EventDate", eventDate);
                        parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                        dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                    }
                }
            }
        }

        private void AddMoveOutLastReadingValues(string meterNumber, List<MeterReading> meterReadings, string eventType, DateTime eventDate)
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

        private DataTable GetMeterSealsDetail(string meterNumber, DateTime eventDate, string eventType, string table)
        {
            DataTable dataTable = null;

            string query = @"SELECT SealType, SealName, SealValue FROM MeterSealDetails WHERE SealValue is not null AND MtrNo = @MeterNumber AND Event = @Event AND Cast(EventDate as DATE) = Cast(@EventDate as DATE)";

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
            else
            {
                parameters.Add("@Image", "moveoutmeterimage");
                parameters.Add("@Video", "moveoutmetervideo");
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
