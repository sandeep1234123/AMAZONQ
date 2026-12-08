namespace Genus.IoT.Essentials.IdentityManagement
{
    public interface ICredentialManager
    {
        void CreateUser(string userID, string password);
        AuthenticationResult ValidateCredentials(AuthenticationRequest userDetails);
        int UpdatePassword(string userID, string password);
    }
}
