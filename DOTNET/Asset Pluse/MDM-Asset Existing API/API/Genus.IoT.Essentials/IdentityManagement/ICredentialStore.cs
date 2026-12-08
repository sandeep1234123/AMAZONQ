using System.Data;
using System;
using System.Security.Principal;

namespace Genus.IoT.Essentials.IdentityManagement
{
    public interface ICredentialStore
    {
        bool CreateUserCredential(string userID, string password);
        string GetStoredPassword(string userID);
        int UpdatePassword(string userID, string password);
        void SaveNonce(string userID, string nonce, DateTime nonceGenerationTimeInUTC, string nonceFate);
        DataTable GetLastNonce(string userID);
        void UpdateNonceFate(int id, string nonceFate);
        DateTime? GetLastUpdatedPasswordDateTime(string userID);
    }
}
