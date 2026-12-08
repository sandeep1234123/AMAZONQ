using Genus.IoT.DataPersistence;
using Providers.Repository.Data.DTOs.DB;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;

namespace Providers.Repository
{
    public class NetworkModemRepository : BaseApplicationRepository, INetworkModemRepository
    {
        public NetworkModemRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }

        public void PostInstallationConditionalOpration(ModemInstallation installationDetails, int tenantID, int userID)
        {
            string sqlQuery = @"INSERT INTO NetworkMeters(NwDeviceCode, MeterID, MF, DateofAssociation, Initial_kWh, Initial_kVAh)  
            SELECT @NwDeviceCode, mi.MtrNo, CASE WHEN Meter.MltplctnFctr ~ '^[0-9]+(\\.[0-9]+)?$' THEN COALESCE(NULLIF(MltplctnFctr::decimal, 'NaN'), null) ELSE null END AS MltplctnFctr, 
            mi.InstlDate,  (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkWh' LIMIT 1 ) AS InitialRdngKWH, 
            (SELECT ReadingValue FROM MeterReading WHERE MtrNo = mi.MtrNo AND Event = 'Installation' AND Cast(EventDate as DATE) = Cast(mi.InstlDate as DATE) AND ReadingType = 'readingkVAh' LIMIT 1 ) AS InitialRdngKVAH 
            FROM MeterInstallation mi INNER JOIN Meter ON Meter.MtrNo = mi.MtrNo 
            Where mi.MtrNo = @MeterID AND Cast(mi.InstlDate as DATE) = Cast(@DateOfAssociation as DATE) AND Meter.IsActive = true";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@NwDeviceCode", installationDetails.NetworkDeviceCode);
            parameters.Add("@MeterID", installationDetails.OldMeterNumber);
            parameters.Add<DateTime>("@DateOfAssociation", installationDetails.InstallationDate);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }

        public void PostMoveOutModemConditionalOpration(MoveOut moveOut, int tenantID, int userID)
        {
            string sqlQuery = @"UPDATE NetworkMeters SET DateofDisassociation = MMO.MoveOutDate,
                                Final_kWh = (SELECT ReadingValue FROM MeterReading WHERE MtrNo = MMO.MtrNo AND Event = 'MoveOut' AND Cast(EventDate as DATE) = Cast(MMO.MoveOutDate as DATE) AND ReadingType = 'readingkWh') AS LastRdngKWH,
                                Final_kVAh = (SELECT ReadingValue FROM MeterReading WHERE MtrNo = MMO.MtrNo AND Event = 'MoveOut' AND Cast(EventDate as DATE) = Cast(MMO.MoveOutDate as DATE) AND ReadingType = 'readingkVAh') AS LastRdngKVAH, 
                                ReasonForRemoval = MMO.RFM
                                FROM MeterMoveOut AS MMO Where NetworkMeters.MeterId = MMO.MtrNo AND MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", moveOut.MtrNo);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }

        public void PostReplaceModemConditionalOpration(ModemInstallation moveOut, int tenantID, int userID)
        {
            string sqlQuery = @"UPDATE NetworkMeters SET DateofDisassociation = OM.ReplcDate,
                                Final_kWh = (SELECT ReadingValue FROM MeterReading WHERE MtrNo = OM.MtrNo AND Event = 'Replacement' AND Cast(EventDate as DATE) = Cast(OM.ReplcDate as DATE) AND ReadingType = 'readingkWh') AS LastRdngKWH,
                                Final_kVAh = (SELECT ReadingValue FROM MeterReading WHERE MtrNo = OM.MtrNo AND Event = 'Replacement' AND Cast(EventDate as DATE) = Cast(OM.ReplcDate as DATE) AND ReadingType = 'readingkVAh') AS LastRdngKVAH, 
                                ReasonForRemoval = OM.RFC
                                FROM OldMeterDetails AS OM Where NetworkMeters.MeterId = OM.MtrNo AND MtrNo = @MtrNo";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@MtrNo", moveOut.OldMeterNumber);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
            }
        }
    }
}