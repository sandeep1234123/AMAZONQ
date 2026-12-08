using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.Request
{
    public class Modem
    {
        public Modem()
        {
            ModemSeals = new List<ModemSeal>();
        }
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
        public int ProductionYear { get; set; }
        public int ProductionMonth { get; set; }
        public string ModemStatus { get; set; }
        public string Remarks { get; set; }

        public List<ModemSeal> ModemSeals { get; set; }
    }

    public class ModemSeal
    {
        public string SealNumber { get; set; }
        public string SealType { get; set; }
    }

    public class UpdateModem : Modem
    {
        public string SealNumber { get; set; }
        public string SealType { get; set; }
    }
}
