using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class CommonParameterRequest  
    {
        //  Common / Unified Fields
        public string kNo { get; set; } = string.Empty;
        public string ConsumerNo { get; set; } = string.Empty;   // from Kno / ConsumerNo
        public string? ConsumerName { get; set; }
        public string? phasetype { get; set; }

        //  Consumer Details
        public DateTime? Dob { get; set; }
        public string? Gender { get; set; }
        public string? Email { get; set; }
        public string? Mobile { get; set; }

        public string? Address { get; set; }
        public string? City { get; set; }
        public string? District { get; set; }
        public string? State { get; set; }
        public string? Pincode { get; set; }

        // 🔹 Meter Details
        public string? MeterNo { get; set; }
        public string? InstallType { get; set; }
        public DateTime? InstallDate { get; set; }
        public string? InstallAddress { get; set; }
        public string? InstallRemark { get; set; }

        public decimal? SanctionedLoad { get; set; }
        public string? TariffCategory { get; set; }
        public string? pymtmode { get; set; }

        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }

        public decimal? ExternalCtRatio { get; set; }
        public decimal? ExternalPtRatio { get; set; }
        public decimal? CtRatio { get; set; }
        public decimal? PtRatio { get; set; }
        public decimal? Mf { get; set; }

        //  System Field
        public string? Source { get; set; }

        // meter fields 
        public string? ManufacturerName { get; set; }    // mfrname



        // WFM parameters

        public string? applicationID { get; set; }
        public string? LoadUnit { get; set; }

    }
}
