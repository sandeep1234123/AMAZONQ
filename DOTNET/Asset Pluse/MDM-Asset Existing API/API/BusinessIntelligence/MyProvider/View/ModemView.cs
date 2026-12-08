using Genus.IoT.Essentials.Web.Views;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.MyProvider.Data
{
    public class ModemView : View
    {
        public string ModemNumber { get; set; }
        public string Type { get; set; }
        public string ProjectName { get; set; }
        public string ManufactureName { get; set; }
        public string CommunicationMode { get; set; }
        public string ModemFirmwareVersion { get; set; }
        public string ModuleFirmwareVersion { get; set; }
        #nullable enable
        public string? Sim1 { get; set; }
        public string? Sim2 { get; set; }
        public string? Seal1 { get; set; }
        public string? Seal2 { get; set; }
        public string? Seal3 { get; set; }
        #nullable restore
        public int? ProductionYear { get; set; }
        public int? ProductionMonth { get; set; }
        public string ModemStatus { get; set; }
        public DateTime CreatedDate { get; set; }
        public int Createdby { get; set; }

        public DataTable ModemSeals { get; set; }

    }

}
