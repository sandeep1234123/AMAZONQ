using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class MeterSwapRequestModel
    {
        [Required(ErrorMessage = "Transaction Id is required.")]
        public string transactionId { get; set; }

        [Required(ErrorMessage = "Operation Type is required.")]
        [RegularExpression("CONSUMERSWAPPING|METERCHANGE|SINGLECONSUMER",
            ErrorMessage = "Operation Type must be CONSUMERSWAPPING, METERCHANGE, or SINGLECONSUMER.")]
        public string operationType { get; set; }

        public SourceTargetModel source { get; set; }
        public SourceTargetModel target { get; set; }

        //[Required(ErrorMessage = "Changes is required.")]
        //[MinLength(1, ErrorMessage = "At least one change must be provided.")]
        //public List<GenericHierarchyChangeModel> Changes { get; set; }
    }
    public class SourceTargetModel
    {
        public ConsumerSwapModel consumer { get; set; }
        public MeterSwapModel meter { get; set; }
    }
    public class ConsumerSwapModel
    {
        public string isConsumerAvailableInMaster { get; set; }
        public string consumerConnectionType { get; set; }
        public string discomName { get; set; }
        public string OfficeHierarchy { get; set; }
        public string NetworkHierarchy { get; set; }
        public string OfficeHierarchyName { get; set; }
        public string NetworkHierarchyName { get; set; }
        //public string geographicalAreaType { get; set; }
        //public string consumerIdentification { get; set; }
        //public string applicationId { get; set; }
        //public DateTime applicationDate { get; set; }
        public string consumerNumber { get; set; }
        //public string accountNumber { get; set; }
        public string consumerName { get; set; }
        public string consumerAddress { get; set; }
        public string consumerMobileNumber { get; set; }
        //public string connectionType { get; set; }
        //public string consumerStatus { get; set; }
        public string tariffCode { get; set; }
        public string sanctionedLoadUnit { get; set; }
        public string sanctionedLoad { get; set; }
        public string isOldMeterAvailableInMaster { get; set; }
        public string oldMeterSerialNo { get; set; }
        public string oldMeteringMode { get; set; }
        public string oldMeterPhaseType { get; set; }
        public string oldMeterMF { get; set; }
    }
    public class MeterSwapModel
    {
        public string meterNumber { get; set; }
    }
}
