using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model;

public class SOMLoadExtensionRequest
{
    public string kno { get; set; }
    public string amisp { get; set; }
    public string meterno { get; set; }
    public string requestid { get; set; }
    public string netmeterflag { get; set; }
    public string newmetertype { get; set; }
    public string applicationid { get; set; }
    public string newmeterphase { get; set; }
    public decimal newsanctionload { get; set; }
    public string smrtmtrconsumer { get; set; }
    public string existingmeterphase { get; set; }
    public decimal existingsanctionload { get; set; }
    public string loadextentionreduction { get; set; }
}
