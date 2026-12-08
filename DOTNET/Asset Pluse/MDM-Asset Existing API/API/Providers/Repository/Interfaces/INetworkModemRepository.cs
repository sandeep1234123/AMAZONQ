using Providers.Repository.Data.DTOs.DB;
using Providers.Repository.Data.DTOs.Request;

namespace Providers.Repository.Interfaces
{
    public interface INetworkModemRepository
    {
        void PostInstallationConditionalOpration(ModemInstallation installationDetails, int tenantID, int userID);
        void PostMoveOutModemConditionalOpration(MoveOut moveOut, int tenantID, int userID);
        void PostReplaceModemConditionalOpration(ModemInstallation moveOut, int tenantID, int userID);
    }
}