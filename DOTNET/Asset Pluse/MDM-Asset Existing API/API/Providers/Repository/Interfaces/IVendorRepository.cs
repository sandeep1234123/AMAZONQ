using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Data;

namespace Providers.Repository.Interfaces
{
    public interface IVendorRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable Get(string companyname, string workType, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(Vendor vendorDetails, int tenantID, int userID);
        bool Update(UpdateVendor updateVendor, int tenantID, int userID);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        //(bool, string) Delete(string companyName, string workType);

        public (bool, string) DeleteAssociation(string companyname, string worktype);
        public (bool, string) DeleteVendor(string companyname, string worktype);
    }
}