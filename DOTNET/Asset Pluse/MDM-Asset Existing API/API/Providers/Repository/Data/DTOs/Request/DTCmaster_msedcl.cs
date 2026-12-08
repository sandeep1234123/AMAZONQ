using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class DTCmaster_msedcl
    {
    #nullable enable
    public string? REQUEST_ID { get; set; }
    public string? BU { get; set;}
    public string? SUBSTATION_CODE { get; set;}
    public string? FEEDER_CODE { get; set;}
    public string? DTC_CODE { get; set;}
    public string? DTC_NAME { get; set;}
    public string? DTC_COMMISSIONING_DATE {  get; set;}
    public string? DTC_CAPACITY {  get; set;}
    public string? DTC_PHASE {  get; set;}
    public string? DTC_TYPE {  get; set;}
    public string? DTC_CENSUS_VILLLAGE_CODE {  get; set;}
    public double? DTC_LAT {  get; set;}
    public double? DTC_LONG {  get; set;}
    public string? STATUS_FLAG {  get; set;}

    }

}
