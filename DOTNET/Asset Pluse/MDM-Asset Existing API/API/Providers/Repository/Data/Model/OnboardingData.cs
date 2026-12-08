using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model;

public class OnboardingData
{
    public string AccountNo { get; set; }
    public string MeterNumber { get; set; }
    public string Status { get; set; }
    public string Source { get; set; }
}