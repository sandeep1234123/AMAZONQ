namespace Genus.IoT.Essentials.IdentityManagement
{
    public interface IUserLoginManager
    {
        string GenerateNonce(string userID);
        AuthenticationResult TryAuthentication(AuthenticationRequest loggingInUserDetails);
        ApplicationUser GetUserDetails(string userID);
    }
}
