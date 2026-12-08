using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Enum
{
    public class AssetEnum
    {
        public enum Category
        {
            Success,
            Duplicate,
            Error,
        }

        public enum Details
        {
            Message,
        }

        public enum AssetAdditionalColumn
        {
            Category,
            Detail,
        }

        public enum MeterRole : short
        {
            [EnumMember(Value = "MAIN METER")]
            ConsumerMeter = 1,

            [EnumMember(Value = "CHECK METER")]
            CheckMeter = 2,

            [EnumMember(Value = "FEEDER METER")]
            FeederMeter = 3,

            [EnumMember(Value = "DT METER")]
            DTMeter = 4,

            [EnumMember(Value = "SOLAR METER")]
            SolarMeter = 5,

            [EnumMember(Value = "POLEMONITORING METER")]
            PoleMonitoringMeter = 6,

            [EnumMember(Value = "BOUNDARY METER")]
            BoundaryMeter = 7,

            [EnumMember(Value = "POLE METER")]
            PoleMeter = 8,//as of now in uppcl

            [EnumMember(Value = "SUB METER")]
            SubMeter = 9, //as of now in msedcl

            [EnumMember(Value = "SYSTEM METER")]
            SystemMeter = 10, //as of now in msedcl

            [EnumMember(Value = "GENERATION METER")]
            GenerationMeter = 11,
        }

        public enum MeterCondition : short
        {
            New = 1,              // Brand new, never used
            Active = 2,           // Installed and in use
            Removed = 3,          // Removed from consumer
            UnderInspection = 4,  // Under testing/validation
            Reusable = 5,         // Approved for reuse
            Faulty = 6,           // Not usable
            Reserved = 7,         // Reserved for installation
            Scrapped = 8          // Permanently discarded
        }
    }
}

