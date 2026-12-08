using Providers.Repository.Data.DTOs.DB;
using Providers.Repository.Data.DTOs.Request;

namespace Providers.Repository.Interfaces
{
    public interface INetworkMeterRepository
    {
        void PostInstallationConditionalOpration(MeterInstallation installationDetails, int tenantID, int userID);
        void PostInstallationConditionalOprationMI(MI installationDetails, int tenantID, int userID);
        void PostMoveOutMeterConditionalOpration(MoveOut moveOut, int tenantID, int userID);
        void PostReplaceMeterConditionalOpration(MeterInstallation moveOut, int tenantID, int userID);
    }
   
}