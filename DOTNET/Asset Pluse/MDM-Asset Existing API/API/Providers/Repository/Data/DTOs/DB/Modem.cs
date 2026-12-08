using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;

namespace Providers.Repository.Data.DTOs.DB
{
    public class Modem
    {

        public int Id { get; set; }
        public string ModemNumber { get; set; }
        public string Type { get; set; }
        public string PrjctName { get; set; }
        public string MfrName { get; set; }
        public int CommsMode { get; set; }
        public string ModemFwVer { get; set; }
        public string Modulefwver { get; set; }
        #nullable enable
        public string? Sim1 { get; set; }
        public string? Sim2 { get; set; }
        public string? Seal1 { get; set; }
        public string? Seal2 { get; set; }
        public string? Seal3 { get; set; }
        #nullable restore
        public int PrdctnYr { get; set; }
        public int PrdctnMnth { get; set; }
        public string Modemstatus { get; set; }
        public int Bulkuploadid { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
        public string Rmks { get; set; }
        public bool IsActive { get; set; }
        public DateTime SyncDate { get; set; }

    }
}
