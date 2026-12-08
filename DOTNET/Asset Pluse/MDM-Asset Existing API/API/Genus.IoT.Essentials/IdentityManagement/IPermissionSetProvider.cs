namespace Genus.IoT.Essentials.IdentityManagement
{
    public interface IPermissionSetProvider
    {
        PermissionSet GetPermissionSet(string permissionSetID);
        object GetResourcePermission(string permissionSetID, ProtectedApi resource);
    }
}
