namespace Genus.IoT.Essentials.IdentityManagement
{
    public interface IUserDataRepository
    {
        ApplicationUser GetUserDetails(string userID);
    }
}
