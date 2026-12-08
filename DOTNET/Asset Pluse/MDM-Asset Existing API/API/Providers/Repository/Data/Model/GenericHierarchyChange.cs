using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class GenericHierarchyChange
    {
        public string ChangeType { get; set; } // OfficeHierarchy, NetworkHierarchy, MEterinstallation.
        public Dictionary<string, string> ChangeTypeValue { get; set; }
    }

    public class GenericHierarchyChangeModel
    {
        [Required(ErrorMessage = "ChangeType is required.")]
        [RegularExpression($"OfficeHierarchy|NetworkHierarchy|MeterInstallation",
            ErrorMessage = "ChangeType must be OfficeHierarchy or NetworkHierarchy or MeterInstallation.")]
        public string ChangeType { get; set; }

        [Required(ErrorMessage = "ChangeTypeValue is required.")]
        public ChangeTypeValue ChangeTypeValue { get; set; }
    }


    public class ChangeTypeValue
    {
        //[RequiredIfUpdate("Operation")]
        public string? Old_Code { get; set; }

        [Required(ErrorMessage = "new_code is required.")]
        public string New_Code { get; set; }

        [Required(ErrorMessage = "new_name is required.")]
        public string New_Name { get; set; }
        public string? Meter_Number { get; set; }

        // Needed so RequiredIfUpdate can access operation
        //public string Operation { get; set; }
    }

    public class HierarchyUpdateResult
    {
        public string NewHash { get; set; }
        public string OldHash { get; set; }
    }


    public class ChangeTypeConstants
    {
        public const string OfficeHierarchy = "OfficeHierarchy";
        public const string NetworkHierarchy = "NetworkHierarchy";
        public const string MeterInstallation = "MeterInstallation"; //  NEW

        public static readonly HashSet<string> AllowedChangeTypes = new(StringComparer.OrdinalIgnoreCase)
            {
                OfficeHierarchy,
                NetworkHierarchy,
                 MeterInstallation //  Added here
            };
    }
    public class HierarchyMessageConstants
    {
        public const string InvalidHierarchyLength = "Invalid hierarchy length.";
        public const string InvalidOfficeHierarchyLength = "Invalid office hierarchy length.";
        public const string InvalidNetworkHierarchyLength = "Invalid network hierarchy length.";
        public const string NetworkHierarchy = "Invalid network hierarchy length.";
        public const string MeterInstallation = "MeterInstallation"; //  NEW 
    }
    public class OperationConstants
    {
        public const string New = "New";
        public const string Update = "Update";

        public static readonly HashSet<string> AllowedOperations = new(StringComparer.OrdinalIgnoreCase)
            {
                New,
                Update
            };
    }
}
