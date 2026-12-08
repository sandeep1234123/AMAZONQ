using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class HierarchyChangeRequest
    {
        public string Timestamp { get; set; }
        //public object Id { get; set; }         // Can hold either int or string
        public string Id { get; set; }         // Can be string (GUID or int)
        public string Operation { get; set; }  // New, Update, Delete
        public List<GenericHierarchyChange> Changes { get; set; }
    }

    /// <summary>
    /// Hierarchy Change Request Model
    /// </summary>
    public class HierarchyChangeRequestModel
    {
        [Required(ErrorMessage = "Timestamp is required.")]
        [DataType(DataType.DateTime, ErrorMessage = "Timestamp must be a valid datetime.")]
        public string Timestamp { get; set; }

        [Required(ErrorMessage = "Id is required.")]
        //[RegularExpression(@"^\s*[0-9a-fA-F]{8}\-[0-9a-fA-F]{4}\-[0-9a-fA-F]{4}\-[0-9a-fA-F]{4}\-[0-9a-fA-F]{12}\s*$",
        //    ErrorMessage = "Id must be a valid GUID.")]
        public string Id { get; set; }

        [Required(ErrorMessage = "Operation is required.")]
        [RegularExpression("New|Update|Delete",
            ErrorMessage = "Operation must be New, Update, or Delete.")]
        public string Operation { get; set; }

        [Required(ErrorMessage = "Changes is required.")]
        [MinLength(1, ErrorMessage = "At least one change must be provided.")]
        public List<GenericHierarchyChangeModel> Changes { get; set; }
    }
     

    public class HierarchyChangeResponse
    {
        public DateTime StartTimestamp { get; set; } = System.DateTime.UtcNow;
        public DateTime EndTimestamp { get; set; }
        public string RequestId { get; set; }
        public string Message { get; set; }
        public List<HierarchyChangeRequestModel> HierarchyChanges { get; set; } 
       
    } 
}
