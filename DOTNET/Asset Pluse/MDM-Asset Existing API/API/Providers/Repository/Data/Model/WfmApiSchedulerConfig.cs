using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model;

public class WfmApiSchedulerConfig
{
    public string JobName { get; set; }
    public string ApiUrl { get; set; }
    public int IntervalHours { get; set; }

    public string GaaHierarchyType { get; set; }
    public string HierarchyCode { get; set; }
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public string GetData { get; set; }
}

