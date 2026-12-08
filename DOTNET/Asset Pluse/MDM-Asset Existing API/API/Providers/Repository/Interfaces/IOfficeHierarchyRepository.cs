using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Data;

namespace Providers.Repository.Interfaces
{
    public interface IOfficeHierarchyRepository
    {
        int? GetOfficeHierarchy(string officeHierarchy, string separator);
        int? GetNetworkHierarchy(string netHierarchy, string separator, int? ofclhrchy);
        bool? GetndwcodeHierarchy(string[] ndwcode, out string errorMessage);
    }
}