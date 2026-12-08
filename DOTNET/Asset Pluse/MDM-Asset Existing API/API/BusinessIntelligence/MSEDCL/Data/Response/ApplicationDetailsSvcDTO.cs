using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MSEDCL.Data.Response
{
    public class ApplicationDetailsSvcDTO
    {
        public string ApplicationId { get; set; }
        public string AssignedConsumerNumber { get; set; }
        public string BillingUnit { get; set; }
        public string SectionId { get; set; }
        public string SectionName { get; set; }
        public string ApplicationDate { get; set; }
        public string ServiceTypeId { get; set; }
        public string ServiceTypeName { get; set; }
        public string ConsumerCategoryId { get; set; }
        public string ConsumerCategoryName { get; set; }
        public string SupplyTypeId { get; set; }
        public string SupplyTypeName { get; set; }
        public string SubCategoryId { get; set; }
        public string SubCategoryName { get; set; }
        public string RequestedLoad { get; set; }
        public string RequestedLoadUnit { get; set; }
        public string ContractDemand { get; set; }
        public string ContractDemandUnit { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string FlatSurveyHouseBldg { get; set; }
        public string Landmark { get; set; }
        public string AddressLine1 { get; set; }
        public string VillageCity { get; set; }
        public string Pincode { get; set; }
        public string Mobile { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string ExistingNearestConsumerNo { get; set; }
        public string CurrentWorkflowStatus { get; set; }
        public string CurrentWorkflowStatusId { get; set; }
        public string CityVillageCode { get; set; }
        public string FirstBillDate { get; set; }
        public string Taluka { get; set; }
        public string CircleCode { get; set; }
        public string BillingDay { get; set; }
        public string Pc { get; set; }
    }

}
