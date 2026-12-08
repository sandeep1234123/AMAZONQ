using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Genus.IoT.Essentials.ConfigurationManagement;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Providers.Repository.Data.DTOs.Request
{

    public class InitialMasterSyncSM
    {
        public DateTime ChangeDate { get; set; } 
        public string ChangeReason { get; set; } 
        public string AccountId { get; set; }
        public string MeteringMode { get; set; }

        //public string NewMtrKVA { get; set; } 
        //public string NewMtrKvahExp { get; set; }
        //public string NewMtrKvahImp { get; set; }
        //public string NewMtrKw { get; set; } 
        //public string NewMtrKwhExp { get; set; } 
        //public string NewMtrKwhImp { get; set; } 
        public float? NewMtrKVA { get; set; } // New Meter Initial Read KVA
        public float? NewMtrKvahExp { get; set; } // New Meter Initial Read KVAh Export
        public float? NewMtrKvahImp { get; set; } // New Meter Initial Read KVAh Import
        public float? NewMtrKw { get; set; } // New Meter Initial Read KW
        public float? NewMtrKwhExp { get; set; } // New Meter Initial Read KWh Export
        public float? NewMtrKwhImp { get; set; } // New Meter Initial Read KWh Import

        public string NewMtrCEKWhT0511 { get; set; } = "0"; 
        public string NewMtrCEKWhT1117 { get; set; } = "0"; 
        public string NewMtrCEKWhT1723 { get; set; } = "0"; 
        public string NewMtrCEKWhT2305 { get; set; } = "0"; 

        public string NewMtrCEKVAhT0511 { get; set; } = "0";
        public string NewMtrCEKVAh1117 { get; set; } = "0"; 
        public string NewMtrCEKVAhT1723 { get; set; } = "0";
        public string NewMtrCEKVAhT2305 { get; set; } = "0";
        public string NewMtrCEKVAhT0618 { get; set; } = "0";
        public string NewMtrCEKVAhT1806 { get; set; } = "0";


        public string RatingOfNewMeter { get; set; } 
        public string NewMeterManufacturer { get; set; } 
        public string NewMeterType { get; set; }
        public string NewMeterBadgeNumber { get; set; }


        public float NewMtrMF { get; set; } 


        public string NewMtrNumber { get; set; } 
        public DateTime NewMtrReadingDate { get; set; }

        public float? OldMtrEstKvahUnits { get; set; } 
        public float? OldMtrEstKwhUnits { get; set; } 
        public float? OldMtrKva { get; set; } 
        public float? OldMtrKvahExp { get; set; } 
        public float? OldMtrKvahImp { get; set; } 
        public float? OldMtrKw { get; set; } 
        public float? OldMtrKwhExp { get; set; }
        public float? OldMtrKwhImp { get; set; } 

        //public string OldMtrEstKvahUnits { get; set; } = "0";
        //public string OldMtrEstKwhUnits { get; set; } = "0";
        //public string OldMtrKva { get; set; } = "0";
        //public string OldMtrKvahExp { get; set; } = "0";
        //public string OldMtrKvahImp { get; set; } = "0";
        //public string OldMtrKw { get; set; } = "0";
        //public string OldMtrKwhExp { get; set; } = "0";
        //public string OldMtrKwhImp { get; set; } = "0";

        public string OldMtrNumber { get; set; }
        public string OldMtrCEKWhT0511 { get; set; } = "0";
        public string OldMtrCEKWhT1117 { get; set; } = "0";
        public string OldMtrCEKWhT1723 { get; set; } = "0";
        public string OldMtrCEKWhT2305 { get; set; } = "0";
        public string OldMtrCEKVAhT0511 { get; set; } = "0";
        public string OldMtrCEKVAh1117 { get; set; } = "0";
        public string OldMtrCEKVAhT1723 { get; set; } = "0";
        public string OldMtrCEKVAhT2305 { get; set; } = "0";
        public string OldMtrCEKVAhT0617 { get; set; } = "0";
        public string OldMtrCEKVAhT1722 { get; set; } = "0";
        public string OldMtrCEKVAhT2206 { get; set; } = "0";
        public string OldMtrCEKVAhT0618 { get; set; } = "0";
        public string OldMtrCEKVAhT1806 { get; set; } = "0";

        public DateTime OldMtrRdgDate { get; set; }
        public string Param1 { get; set; }
        public string Param2 { get; set; }
        public string Param3 { get; set; }
        public string Param4 { get; set; }
        public string Param5 { get; set; }
        public string Param6 { get; set; }
    }
}
